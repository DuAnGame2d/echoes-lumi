using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using EchoesOfTheForgotten.Core;
using EchoesOfTheForgotten.Player;
using EchoesOfTheForgotten.Environment;
using EchoesOfTheForgotten.Data;


namespace EchoesOfTheForgotten.Gameplay
{
    // Scene-owned coordinator. Persistent progress is kept in SaveData, not object names.
    [DefaultExecutionOrder(100)]
    public sealed class GameSession : MonoBehaviour
    {
        public static GameSession Instance { get; private set; }
        public PlayerController player;
        public Transform entry;
        public int stage;
        public CampaignFoe[] foes;
        public MemoryFragment[] memoryCatalog;
        public LumiCombat Combat { get; private set; }
        public Chapter Story => Chapters.All[stage];
        public int Mastery
        {
            get
            {
                int n=0;
                while(n<Chapters.All.Length && Data!=null && Data.CustomData.Get(Chapters.Kill(n,2))=="1") n++;
                return n;
            }
        }
        public bool BossAwake => Chapters.BossAwake(manager.CollectedMemories,stage);
        public int Shards
        {
            get { int n=0; foreach(var m in memoryCatalog) if(manager.HasMemory(m.MemoryId)) n++; return n; }
        }
        public bool Defeated(int slot) => Data!=null && Data.CustomData.Get(Chapters.Kill(stage,slot))=="1";
        public bool Ready { get; private set; }
        public bool Busy { get; private set; }
        public SaveData Data { get; private set; }
        public PlayerHealth Health { get; private set; }
        public PlayerLantern Lantern { get; private set; }
        public bool Playing => Ready && !Busy && manager.CurrentState == GameState.Playing;
        public Vector3 RespawnPosition => Data == null ? entry.position : Data.GetPlayerPosition();
        private GameManager manager;
        private PlayerInteraction interaction;
        private Rigidbody2D body;
        private static SaveData pending;
        private static bool startNew;
        public ChapterPlace place;
        public ChapterRoomTrial[] roomTrials;
        private bool harborPreview;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Instance = null; pending = null; startNew = false; }

        void Awake()
        {
            Instance = this;
            manager = GameManager.Instance;
            Health = player.GetComponent<PlayerHealth>();
            Combat = player.GetComponent<LumiCombat>();
            Lantern = player.GetComponent<PlayerLantern>();
            interaction = player.GetComponent<PlayerInteraction>();
            body = player.GetComponent<Rigidbody2D>();
            manager.OnGameStateChanged += StateChanged;
            manager.ResetProgress();
            manager.SetGameState(GameState.MainMenu);
            LockPlayer(true);
            Time.timeScale = 0;
        }
        IEnumerator Start()
        {
            yield return null; // Allow PlayerHealth, lantern, switches and hidden-object Start first.
            Data = pending ?? FreshData();
            bool autoStart = pending != null || startNew;
            pending = null; startNew = false;
#if UNITY_EDITOR
            harborPreview=stage==UnityEditor.SessionState.GetInt("EchoesPreviewStage",-1);
            UnityEditor.SessionState.SetInt("EchoesPreviewStage",-1);
            if(harborPreview)
            {
                Data=FreshData();
                for(int chapter=0;chapter<stage;chapter++)Data.CustomData.Set(Chapters.Kill(chapter,2),"1");
                autoStart=true;
            }
#endif
            ApplyData();
            Health.OnDeath += Die;

            Ready = true;
            if (autoStart)
            {
                BeginPlay(); SaveProgress();
                if (Data.CustomData.Get("intro:"+stage)!="1")
                {
                    Data.CustomData.Set("intro:"+stage,"1");
                    SaveProgress();
                    manager.SetGameState(GameState.Paused);
                    GameUI.Instance.ShowChapterCard();
                }
            }
            else GameUI.Instance.ShowMainMenu();
        }
        SaveData FreshData()
        {
            var d = new SaveData { CurrentScene = SceneManager.GetActiveScene().name };
            d.SetPlayerPosition(entry.position);
            return d;
        }
        void ApplyData()
        {
            // Saved coordinates belong to the old geometry. Resolve the checkpoint ID
            // against this scene before spawning; keep all kills, fragments and skills.
            var checkpoints=FindObjectsByType<Checkpoint>();
            var savedCheckpoint=Array.Find(checkpoints,cp=>cp.CheckpointId==Data.CustomData.Get("checkpoint"));
            Data.SetPlayerPosition(savedCheckpoint!=null?savedCheckpoint.RespawnPosition:entry.position);
            if(savedCheckpoint==null)Data.CustomData.Set("checkpoint","");
            Data.CustomData.Set("layout",ChapterLayouts.Revision);
            if (Data.SavedHP>0) Health.RestoreSavedHP(Data.SavedHP);
            Combat.RestoreHealingCooldown(Data.HealingCooldown);
            manager.LoadProgress(Data.CollectedMemories, Data.UnlockedAreas);
            player.transform.position = Data.GetPlayerPosition();
            player.ResetMotion();
            foreach (var pickup in FindObjectsByType<MemoryPickup>(FindObjectsInactive.Include))
                pickup.Restore();
            foreach (var cp in checkpoints)
                cp.RestoreActivated(cp.CheckpointId == Data.CustomData.Get("checkpoint"));
            foreach(var foe in foes) foe.Restore(this);
            var camera = FindAnyObjectByType<FollowCamera>();
            if (camera != null) camera.Snap();
        }
        void Update()
        {
            if (!Ready) return;
            var k = Keyboard.current;
            if (k != null && k.escapeKey.wasPressedThisFrame && !Busy)
            {
                if (DialogueRunner.Instance != null && DialogueRunner.Instance.Active)
                    DialogueRunner.Instance.TryClose();
                else if (manager.CurrentState == GameState.Playing || manager.CurrentState == GameState.Paused)
                    manager.TogglePause();
            }
            if (!Playing) return;
            Data.PlayTime += Time.deltaTime;
            if (k != null && k.bKey.wasPressedThisFrame) GameUI.Instance.ShowJournal();
            if (k != null && k.f5Key.wasPressedThisFrame) SaveProgress();
            if (player.transform.position.y < ChapterLayouts.All[stage].MinY-6f && Health.IsAlive)
                ((EchoesOfTheForgotten.Interfaces.IDamageable)Health).Die();
        }
        void StateChanged(GameState oldState, GameState newState)
        {
            HitFeel.StateChanged();
            LockPlayer(newState != GameState.Playing || Busy);
            if (newState == GameState.Dialogue || newState == GameState.MainMenu) Time.timeScale = 0;
            if (GameUI.Instance != null) GameUI.Instance.StateChanged(newState);
        }
        void LockPlayer(bool locked)
        {
            player.CanMove = !locked;
            interaction.CanInteract = !locked;
            if (locked) { body.linearVelocity = Vector2.zero; player.ResetMotion(); }
        }
        public void BeginPlay()
        {
            manager.SetGameState(GameState.Playing);
            Time.timeScale = 1;
            LockPlayer(false);
            if (!Lantern.IsActive) Lantern.ActivateLantern();
            GameUI.Instance.HidePanels();
        }
        public void NewGame()
        {
            if(harborPreview){GameUI.Instance.Toast("Dừng Play để thoát bản thử.");return;}
            // Only called after confirmation when a save already exists.
            startNew = true; pending = null;
            LoadChapter(Chapters.All[0].Scene);
        }
        public void ContinueGame()
        {
            if(harborPreview){BeginPlay();return;}
            var loaded = SaveSystem.Load(Chapters.Slot);
            if (loaded == null || Chapters.IndexOf(loaded.CurrentScene)<0 ||
                !ProgressRules.IsValidPosition(loaded.PlayerPosX, loaded.PlayerPosY, loaded.PlayerPosZ))
            { GameUI.Instance.Toast("Không đọc được bản lưu của màn này. Bạn có thể chọn Chơi mới."); return; }
            pending = loaded; startNew = false; LoadChapter(loaded.CurrentScene);
        }
        void LoadChapter(string scene)
        {
            if(Busy)return;
            Busy=true;
            Time.timeScale=1;
            SceneManager.LoadScene(scene);
        }
        public void ReachCheckpoint(Checkpoint cp)
        {
            if (!Playing || Data == null) return;
            Data.CustomData.Set("checkpoint", cp.CheckpointId);
            Data.SetPlayerPosition(cp.RespawnPosition);
            if (SaveProgress()) GameUI.Instance.Toast("Đã ghi điểm hồi sinh");
        }
        public bool SaveProgress()
        {
            if (Data == null) return false;
            if (Health.IsAlive) Data.SavedHP=Health.CurrentHP;
            Data.HealingCooldown=Combat.HealingCooldown;
            Data.CurrentScene = SceneManager.GetActiveScene().name;
            Data.CollectedMemories = new List<string>(manager.CollectedMemories);
            Data.UnlockedAreas = new List<string>(manager.UnlockedAreas);
            if(harborPreview)return true;
            bool ok = SaveSystem.Save(Data,Chapters.Slot);
            if (GameUI.Instance != null) GameUI.Instance.Toast(ok ? "Đã lưu tiến độ" : "Lưu thất bại. Kiểm tra quyền ghi thư mục Saves.");
            return ok;
        }
        public void MemoryCollected(MemoryFragment memory)
        {
            if (!Playing || memory == null || !manager.CollectMemory(memory.MemoryId)) return;
            SaveProgress();
            Combat.Sound("Ruby");
            GameUI.Instance.Toast("Ký ức mới: " + memory.Title + " · B để đọc");
        }
        public void RecordKill(CampaignFoe foe)
        {
            if(Defeated(foe.slot))return;
            Data.CustomData.Set(foe.Flag,"1");
            SaveProgress();
            if(foe.Boss)
            {
                GameUI.Instance.Toast("Đã học "+Chapters.SkillNames[stage+1]+" ["+Chapters.Keys[stage+1]+"] · E nhặt mảnh cuối!");
            }
            else if(foe.drop!=null)GameUI.Instance.Toast("Quái đã rơi mảnh đỏ. Đến gần và nhấn E.");
        }
        void Die() { if (!Busy) StartCoroutine(Respawn()); }
        IEnumerator Respawn()
        {
            Busy = true;
            manager.SetGameState(GameState.Cutscene);
            LockPlayer(true);
            body.simulated = false;
            GameUI.Instance.Toast("Ánh đèn dẫn Lumi trở về...");
            yield return new WaitForSecondsRealtime(1.1f);
            player.transform.position = RespawnPosition;
            Health.Revive(RespawnPosition);
            Data.CustomData.Set("place_hint_"+stage,"");
            BellTownHarbor.Instance?.ResetHints();
            player.ResetMotion();
            Lantern.FullRecharge(); Lantern.ActivateLantern();
            body.simulated = true;
            Combat.ResetBattle();
            foreach(var foe in foes)
                if(!Defeated(foe.slot))foe.ResetEncounter();
            var camera = FindAnyObjectByType<FollowCamera>();
            if (camera != null) camera.Snap();
            Busy = false;
            BeginPlay();
            SaveProgress();
        }
        public void Finish()
        {
            if (!Playing) return;
            if (!Chapters.GateOpen(manager.CollectedMemories,stage,Defeated(2)))
            {
                GameUI.Instance.Toast("Cổng cần đủ 3 mảnh đỏ của hai quái giữ ấn và boss.");
                return;
            }
            if(place!=null && place.PlaceLamp(this))return;
            manager.UnlockArea("cleared:"+Story.Scene);
            if(!SaveProgress())return;
            manager.SetGameState(GameState.Paused);
            GameUI.Instance.ShowEnding();
        }
        public void PracticeFinalBoss()
        {
            if(stage!=6||!Defeated(2))return;
            player.transform.position=new Vector3(foes[2].left-2f,foes[2].transform.position.y+.9f,0);
            player.ResetMotion();Combat.ResetBattle();
            foes[2].BeginPractice();
            BeginPlay();
            GameUI.Instance.Toast("Đấu tập · nhấn H để dùng Bình minh.");
        }
        public void NextChapter()
        {
            if(Busy || !Chapters.GateOpen(manager.CollectedMemories,stage,Defeated(2)))return;
            if(harborPreview){GameUI.Instance.Toast("Hết bản thử chương. Dừng Play để quay lại dự án.");return;}
            var next=Chapters.Next(stage);
            if(next==null)return;
            // Commit the new scene and its spawn together. Retain the old checkpoint on write failure.
            var transfer=JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(Data));
            transfer.SavedHP=Health.CurrentHP;
            transfer.HealingCooldown=Combat.HealingCooldown;
            transfer.CurrentScene=next;
            transfer.CustomData.Set("checkpoint","");
            transfer.SetPlayerPosition(new Vector3(-6,.9f,0));
            if(!SaveSystem.Save(transfer,Chapters.Slot))
            {GameUI.Instance.Toast("Chưa lưu được màn mới. Nhấn qua cổng để thử lại.");return;}
            pending=transfer;
            startNew=false;
            LoadChapter(next);
        }
        public void ReturnToMenu()
        {
            SaveProgress();
            if (DialogueRunner.Instance != null && DialogueRunner.Instance.Active) DialogueRunner.Instance.Close();
            manager.SetGameState(GameState.MainMenu);
            Time.timeScale = 0;
            GameUI.Instance.ShowMainMenu();
        }
        void OnDestroy()
        {
            if (Health != null) Health.OnDeath -= Die;
            if (manager != null) manager.OnGameStateChanged -= StateChanged;

            if (Instance == this) Instance = null;
            Time.timeScale = 1;
        }
    }
}
