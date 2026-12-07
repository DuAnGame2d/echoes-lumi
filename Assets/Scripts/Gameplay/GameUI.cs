using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using EchoesOfTheForgotten.Core;
using EchoesOfTheForgotten.Data;
using EchoesOfTheForgotten.Player;
namespace EchoesOfTheForgotten.Gameplay
{
    public sealed class GameUI : MonoBehaviour
    {
        public static GameUI Instance { get; private set; }
        Font font;
        RectTransform root, hud, modal, dialogue, toastPanel;
        Text stats, objective, prompt, toast, speaker, speech, skillStrip, bossCaption;
        RectTransform bossPanel;
        Button settingsGear;
        Image bossLife;
        Image hpBar, energyBar;
        float toastUntil;
        readonly Color ink = new Color(.025f, .055f, .09f, .96f);
        readonly Color gold = new Color(1f, .83f, .43f);
        readonly Color teal = new Color(.3f, .88f, .85f);
        void Awake()
        {
            Instance = this;
            font = Resources.Load<Font>("UI/DejaVuSans");
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 100;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720); scaler.matchWidthOrHeight = .5f;
            gameObject.AddComponent<GraphicRaycaster>();
            root = GetComponent<RectTransform>();
            if (FindAnyObjectByType<EventSystem>() == null)
            {
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            }
            hud = Box("HUD", root, new Vector2(.025f,.82f), new Vector2(.36f,.97f), ink);
            Label(hud, "LUMI  /  NGƯỜI GIỮ ÁNH SÁNG", .05f,.66f,.95f,.96f, 16, gold);
            Box("HP track",hud,new Vector2(.05f,.44f),new Vector2(.95f,.55f),new Color(.15f,.19f,.23f));
            hpBar=Box("HP",hud,new Vector2(.05f,.44f),new Vector2(.95f,.55f),teal).GetComponent<Image>();
            Box("Energy track",hud,new Vector2(.05f,.23f),new Vector2(.95f,.34f),new Color(.15f,.19f,.23f));
            energyBar=Box("Energy",hud,new Vector2(.05f,.23f),new Vector2(.95f,.34f),gold).GetComponent<Image>();
            stats=Label(hud,"",.05f,.01f,.98f,.21f,12,Color.white);
            objective=Label(root,"",.48f,.86f,.97f,.97f,16,Color.white,TextAnchor.UpperRight);
            objective.rectTransform.offsetMax=new Vector2(-56,0);
            settingsGear=Button(root,"⚙",.97f,.97f,.97f,.97f,OpenSettings);
            settingsGear.name="Cài đặt";
            var gearRect=(RectTransform)settingsGear.transform;
            gearRect.pivot=new Vector2(1,1);
            gearRect.sizeDelta=new Vector2(46,46);
            gearRect.anchoredPosition=Vector2.zero;
            settingsGear.GetComponentInChildren<Text>().fontSize=30;
            settingsGear.gameObject.SetActive(false);
            prompt=Label(root,"",.2f,.11f,.8f,.18f,20,gold,TextAnchor.MiddleCenter);
            var hint=Box("Controls",root,new Vector2(0,0),new Vector2(1,.065f),ink);
            Label(hint,"A/D đi   •   W/Space nhảy   •   J bắn phép   •   R hồi máu   •   E nhặt / cổng   •   B nhật ký   •   F/Q đèn   •   Esc dừng",.01f,0,.99f,1,15,Color.white,TextAnchor.MiddleCenter);
            skillStrip=Label(root,"",.02f,.065f,.98f,.12f,16,gold,TextAnchor.MiddleCenter);
            bossPanel=Box("Boss",root,new Vector2(.30f,.655f),new Vector2(.70f,.728f),ink);
            bossCaption=Label(bossPanel,"",.04f,.26f,.96f,.97f,17,Color.white,TextAnchor.MiddleCenter);
            bossLife=Box("Boss health",bossPanel,new Vector2(.03f,.09f),new Vector2(.97f,.22f),new Color(.94f,.18f,.29f)).GetComponent<Image>();
            bossPanel.gameObject.SetActive(false);
            toastPanel=Box("Toast",root,new Vector2(.25f,.73f),new Vector2(.75f,.81f),ink);
            toast=Label(toastPanel,"",.03f,.05f,.97f,.95f,17,gold,TextAnchor.MiddleCenter);
            toastPanel.gameObject.SetActive(false);
            modal=Box("Modal",root,new Vector2(.26f,.14f),new Vector2(.74f,.86f),ink);
            dialogue=Box("Dialogue",root,new Vector2(.12f,.12f),new Vector2(.88f,.39f),ink);
            speaker=Label(dialogue,"",.035f,.73f,.8f,.96f,21,gold);
            speech=Label(dialogue,"",.035f,.23f,.96f,.72f,19,Color.white,TextAnchor.UpperLeft);
            Button(dialogue,"Tiếp  [E / Space]",.72f,.025f,.97f,.21f,()=>DialogueRunner.Instance.Next());
            dialogue.gameObject.SetActive(false); modal.gameObject.SetActive(false);
        }
        void Update()
        {
            if (toastPanel != null) toastPanel.gameObject.SetActive(Time.unscaledTime < toastUntil);
            var s=GameSession.Instance;
            settingsGear.gameObject.SetActive(s!=null && s.Playing);
            if (s == null || !s.Ready) return;
            float health = s.Health.HealthPercent, energy = s.Lantern.EnergyPercent;
            hpBar.rectTransform.anchorMax = new Vector2(.05f+.90f*health,.55f);
            energyBar.rectTransform.anchorMax = new Vector2(.05f+.90f*energy,.34f);
            string mode=s.Lantern.CurrentMode == LanternMode.Normal ? "Ánh sáng" : s.Lantern.CurrentMode == LanternMode.MemoryVision ? "Ký ức" : "Linh hồn";
            stats.text=$"HP {s.Health.CurrentHP}/{s.Health.MaxHP}   ·   Đèn {Mathf.CeilToInt(s.Lantern.CurrentEnergy)}%   ·   {mode}";
            objective.text=$"{s.stage+1}/7   {s.Story.Title}\nMảnh đỏ {s.Shards}/3 · "+(s.Defeated(2)?"Boss đã hạ":s.BossAwake?"Boss đã thức":"Tìm hai quái giữ ấn");
            var skills=new System.Text.StringBuilder();
            for(int i=0;i<=s.Mastery;i++)
            {
                if(i>0) skills.Append("   ");
                float cd=s.Combat.Cooldown(i);
                skills.Append($"[{Chapters.Keys[i]}] {Chapters.SkillNames[i]}");
                if(i>0 && cd>0)skills.Append($" {Mathf.CeilToInt(cd)}s");
            }
            skills.Append("   [R] Sinh hoa");
            if(s.Combat.HealingCooldown>0)skills.Append($" {Mathf.CeilToInt(s.Combat.HealingCooldown)}s");
            skillStrip.text=skills.ToString();
            CampaignFoe enemy=null;
            float closest=10f;
            foreach(var candidate in s.foes)
            {
                float distance=Mathf.Abs(s.player.transform.position.x-candidate.transform.position.x);
                if(candidate.Fightable && distance<closest && (candidate.Boss || distance<4f))
                {closest=distance;enemy=candidate;}
            }
            bool near=s.Playing && enemy!=null;
            bossPanel.gameObject.SetActive(near);
            if(near)
            {
                bossCaption.text=$"{(enemy.Boss?s.Story.Boss:CampaignFoe.Species(s.stage,enemy.slot))}  {enemy.HP}/{enemy.MaxHP}"+(enemy.SecondPhase?"  ·  Pha 2":"")+(enemy.MoveName.Length>0?"  ·  "+enemy.MoveName:"")+(enemy.Warning?"  •  NÉ!":"");
                bossLife.rectTransform.anchorMax=new Vector2(.03f+.94f*enemy.HP/enemy.MaxHP,.22f);
            }
            var interact=s.player.GetComponent<PlayerInteraction>();
            string gateHint = s.Playing && s.place != null ? s.place.GateHint(s) : "";
            if(s.Playing && s.roomTrials!=null)
            {
                foreach(var room in s.roomTrials)
                {
                    if(room==null)continue;
                    string timer=room.CountdownHint;
                    if(timer.Length==0)continue;
                    gateHint=timer;
                    break;
                }
            }
            prompt.text=gateHint.Length > 0 ? gateHint : s.Playing && interact.HasInteractable ? interact.CurrentInteractable.GetInteractionPrompt() : "";
        }
        RectTransform Rect(string name,Transform parent,Vector2 min,Vector2 max)
        {
            var go=new GameObject(name,typeof(RectTransform));var r=go.GetComponent<RectTransform>();
            r.SetParent(parent,false);r.anchorMin=min;r.anchorMax=max;r.offsetMin=r.offsetMax=Vector2.zero;return r;
        }
        RectTransform Box(string name,Transform parent,Vector2 min,Vector2 max,Color color)
        {var r=Rect(name,parent,min,max);var i=r.gameObject.AddComponent<Image>();i.color=color;return r;}
        Text Label(Transform parent,string value,float x0,float y0,float x1,float y1,int size,Color color,TextAnchor alignment=TextAnchor.MiddleLeft)
        {
            var r=Rect("Text",parent,new Vector2(x0,y0),new Vector2(x1,y1));var t=r.gameObject.AddComponent<Text>();
            t.font=font;t.text=value;t.fontSize=size;t.color=color;t.alignment=alignment;t.raycastTarget=false;
            t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Overflow;return t;
        }
        UnityEngine.UI.Button Button(Transform parent,string title,float x0,float y0,float x1,float y1,Action clicked,bool enabled=true)
        {
            var r=Box(title,parent,new Vector2(x0,y0),new Vector2(x1,y1),new Color(.09f,.24f,.28f));
            var b=r.gameObject.AddComponent<Button>();b.targetGraphic=r.GetComponent<Image>();b.interactable=enabled;
            var c=b.colors;c.highlightedColor=new Color(.6f,1,1);c.disabledColor=new Color(.3f,.3f,.3f);b.colors=c;
            b.onClick.AddListener(()=>clicked());Label(r,title,.04f,0,.96f,1,18,Color.white,TextAnchor.MiddleCenter);
            return b;
        }
        void ClearModal()
        {foreach(Transform child in modal) {child.gameObject.SetActive(false);Destroy(child.gameObject);}modal.gameObject.SetActive(true);}
        public void HidePanels(){modal.gameObject.SetActive(false);dialogue.gameObject.SetActive(false);}
        public void ShowMainMenu()
        {
            ClearModal();
            Label(modal,"ECHOES OF\nTHE FORGOTTEN",.08f,.69f,.92f,.95f,32,gold,TextAnchor.MiddleCenter);
            Label(modal,"Bảy mảnh tên thất lạc\nHành trình tìm lại Liên",.08f,.50f,.92f,.67f,17,Color.white,TextAnchor.MiddleCenter);
            Button(modal,"CHƠI MỚI",.15f,.36f,.85f,.47f,RequestNewGame);
            Button(modal,"TIẾP TỤC",.15f,.22f,.85f,.33f,()=>GameSession.Instance.ContinueGame(),SaveSystem.SlotExists(Chapters.Slot));
            Label(modal,"Bảy chương · Vết chỉ đỏ\nBấm vào Game view để điều khiển bằng phím",.08f,.05f,.92f,.17f,14,teal,TextAnchor.MiddleCenter);
        }
        void RequestNewGame()
        {
            if (!SaveSystem.SlotExists(Chapters.Slot)) {GameSession.Instance.NewGame();return;}
            ClearModal();Label(modal,"BẮT ĐẦU LẠI?",.08f,.65f,.92f,.85f,28,gold,TextAnchor.MiddleCenter);
            Label(modal,"Tiến độ chiến dịch sẽ được thay bằng lượt chơi mới.",.1f,.43f,.9f,.65f,20,Color.white,TextAnchor.MiddleCenter);
            Button(modal,"Chơi mới",.15f,.25f,.85f,.36f,()=>GameSession.Instance.NewGame());
            Button(modal,"Quay lại",.15f,.10f,.85f,.21f,ShowMainMenu);
        }
        public void StateChanged(GameState state)
        {
            if(state==GameState.Paused) ShowPause();
            else if(state==GameState.Playing) HidePanels();
        }
        void OpenSettings()
        {
            if(!GameSession.Instance.Playing)return;
            GameManager.Instance.SetGameState(GameState.Paused);
            ClearModal();
            Label(modal,"CÀI ĐẶT",.08f,.70f,.92f,.90f,30,gold,TextAnchor.MiddleCenter);
            var audio=AudioManager.Instance;
            var toggle=Button(modal,"Âm thanh",.16f,.46f,.84f,.61f,()=>audio.SetMute(!audio.Muted));
            var caption=toggle.GetComponentInChildren<Text>();
            void RefreshCaption() => caption.text=audio.Muted?"Âm thanh: TẮT":"Âm thanh: BẬT";
            RefreshCaption();
            toggle.onClick.AddListener(RefreshCaption);
            Button(modal,"Trở lại game",.16f,.20f,.84f,.34f,()=>GameSession.Instance.BeginPlay());
        }
        void ShowPause()
        {
            ClearModal();Label(modal,"TẠM DỪNG",.08f,.78f,.92f,.9f,30,gold,TextAnchor.MiddleCenter);
            Button(modal,"Chiêu thức và phím",.15f,.665f,.85f,.755f,ShowSkills);
            Button(modal,"Tiếp tục  [Esc]",.15f,.54f,.85f,.64f,()=>GameSession.Instance.BeginPlay());
            Button(modal,"Bộ sưu tập ký ức",.15f,.40f,.85f,.51f,ShowJournal);
            Button(modal,"Lưu tại checkpoint gần nhất",.15f,.26f,.85f,.37f,()=>GameSession.Instance.SaveProgress());
            Button(modal,"Về menu",.15f,.12f,.85f,.23f,()=>GameSession.Instance.ReturnToMenu());
        }
        void ShowSkills()
        {
            ClearModal();
            Label(modal,"CHIÊU THỨC",.08f,.87f,.92f,.97f,23,gold,TextAnchor.MiddleCenter);
            var s=GameSession.Instance;
            string[] effect={"Bắn linh đạn theo hướng nhìn","Lôi cầu xuyên nhiều mục tiêu","Gai băng xanh mọc dần về phía trước","Đỡ sát thương và gây xung quanh","Ba trụ lửa liên tiếp","Sét nhảy sang mục tiêu kế","Ba tia sáng hình quạt","Bùng sáng diện rộng"};
            for(int i=0;i<effect.Length;i++)
            {
                float top=.86f-i*.075f;
                var detail=i<=s.Mastery?effect[i]:"Mở khi hạ boss chương "+i;
                Label(modal,$"[{Chapters.Keys[i]}]  {Chapters.SkillNames[i]} · {detail}",.06f,top-.074f,.94f,top,16,i<=s.Mastery?Color.white:Color.gray);
            }
            Label(modal,"[R]  Sinh hoa · hồi 2 HP, hồi chiêu 12 giây",.06f,.17f,.94f,.24f,16,teal);
            Button(modal,"Quay lại",.18f,.035f,.82f,.135f,ShowPause);
        }
        public void ShowJournal()
        {
            GameManager.Instance.SetGameState(GameState.Paused);ClearModal();
            Label(modal,"KÝ ỨC CHƯƠNG HIỆN TẠI",.06f,.85f,.94f,.97f,23,gold,TextAnchor.MiddleCenter);
            var catalog=GameSession.Instance.memoryCatalog;
            for(int i=0;i<catalog.Length;i++)
            {
                var m=catalog[i];bool owned=GameManager.Instance.HasMemory(m.MemoryId);float y=.76f-i*.2f;
                Label(modal,owned?m.Title:"Ký ức chưa tìm thấy",.07f,y-.03f,.93f,y+.05f,18,owned?teal:Color.gray);
                Label(modal,owned?m.StoryText:"Hạ kẻ giữ ấn và nhặt mảnh đỏ để đọc.",.07f,y-.14f,.93f,y-.025f,14,Color.white,TextAnchor.UpperLeft);
            }
            Label(modal,ChapterBeats.All[GameSession.Instance.stage].Hint,.06f,.13f,.94f,.216f,15,gold,TextAnchor.MiddleCenter);
            Button(modal,"Trở lại hành trình",.18f,.035f,.82f,.13f,()=>GameSession.Instance.BeginPlay());
        }
        public void ShowChapterCard()
        {
            var s=GameSession.Instance;
            ClearModal();
            Label(modal,$"CHƯƠNG {s.stage+1} / 7",.09f,.83f,.91f,.94f,16,teal,TextAnchor.MiddleCenter);
            Label(modal,s.Story.Title,.06f,.65f,.94f,.82f,29,gold,TextAnchor.MiddleCenter);
            Label(modal,s.Story.Opening,.10f,.38f,.90f,.64f,21,Color.white,TextAnchor.MiddleCenter);
            Label(modal,"Hạ hai quái giữ ấn → nhặt hai mảnh đỏ → đánh boss cuối màn.",.07f,.24f,.93f,.38f,16,teal,TextAnchor.MiddleCenter);
            Button(modal,"Bắt đầu khám phá",.17f,.08f,.83f,.20f,s.BeginPlay);
        }
        public void ShowEnding()
        {
            var s=GameSession.Instance;
            ClearModal();
            Label(modal,s.stage==6?"BÌNH MINH TRỞ LẠI":"HỒI ỨC ĐÃ TRỞ VỀ",.06f,.76f,.94f,.93f,27,gold,TextAnchor.MiddleCenter);
            string reveal=s.stage==6?s.Story.Reveal+"\n\n"+StoryScript.EndingNote():s.Story.Reveal;
            var endingText=Label(modal,reveal,.09f,.43f,.91f,.74f,s.stage==6?17:20,Color.white,TextAnchor.MiddleCenter);
            endingText.resizeTextForBestFit=true;endingText.resizeTextMinSize=12;endingText.resizeTextMaxSize=s.stage==6?17:20;
            Label(modal,$"Đã học [{Chapters.Keys[s.stage+1]}] {Chapters.SkillNames[s.stage+1]}",.06f,.31f,.94f,.44f,18,teal,TextAnchor.MiddleCenter);
            if(s.stage<6) Button(modal,"Sang chương "+(s.stage+2)+"  ›",.12f,.17f,.88f,.29f,s.NextChapter);
            else Button(modal,"Đấu lại kỵ sĩ · thử Bình minh [H]",.12f,.17f,.88f,.29f,s.PracticeFinalBoss);
            Button(modal,"Về menu",.12f,.035f,.88f,.145f,s.ReturnToMenu);
        }
        public void Toast(string message){toast.text=message;toastUntil=Time.unscaledTime+4.5f;}
        public void ShowDialogue(string name,string text){modal.gameObject.SetActive(false);dialogue.gameObject.SetActive(true);SetDialogueText(name,text);}
        public void SetDialogueText(string name,string text){speaker.text=name;speech.text=text;}
        public void HideDialogue(){dialogue.gameObject.SetActive(false);modal.gameObject.SetActive(false);}
        public void ShowChoices(IReadOnlyList<DialogueChoice> choices,Action<int> select)
        {
            dialogue.gameObject.SetActive(false);ClearModal();
            Label(modal,"LUMI SẼ HỎI...",.08f,.79f,.92f,.94f,25,gold,TextAnchor.MiddleCenter);
            float height=Mathf.Min(.13f,.65f/Mathf.Max(1,choices.Count));
            for(int i=0;i<choices.Count;i++){int choice=i;float top=.74f-i*height;Button(modal,choices[i].choiceText,.08f,top-height+.018f,.92f,top,()=>select(choice));}
        }
        void OnDestroy(){if(Instance==this)Instance=null;}
    }
}
