using UnityEngine;
using EchoesOfTheForgotten.Player;

namespace EchoesOfTheForgotten.Gameplay
{
    public sealed class BellTownHarbor : MonoBehaviour
    {
        public static BellTownHarbor Instance { get; private set; }
        public GameObject ice;
        public SpriteRenderer iceArt, echo;
        public LineRenderer thread;
        public Transform knot;
        AudioSource water, music, bell, voice;
        AudioLowPassFilter muffler;
        AudioClip highBell, lowBell;
        float musicGain;
        float clock, nextBell=3, voiceAt=-1, iceLeft, echoTime;
        bool started, musicStarted, suspended, keeperAnnounced, echoComplete, hinted, iceHint, arrived;
        bool decisionKnown, decisionAfterTalk;
        const float IceLife=9;
        public void ResetHints(){hinted=false;iceHint=false;}
        void Awake()
        {
            Instance=this;
            water=Source("Nước vỗ mạn","NuocBen",true,.36f);
            music=Source("Về bến cũ","VeBenCu",true,0);
            bell=Source("Chuông xa","ChuongXa",false,.52f);
            voice=Source("Tiếng ngân trong chuông","VongNguoi",false,.32f);
            muffler=bell.gameObject.AddComponent<AudioLowPassFilter>();
            highBell=bell.clip;lowBell=Resources.Load<AudioClip>("BellTown/ChuongGac");
            ice.SetActive(false);echo.enabled=false;thread.enabled=false;
        }
        AudioSource Source(string title,string clip,bool loop,float volume)
        {
            var go=new GameObject(title);go.transform.SetParent(transform,false);
            var audio=go.AddComponent<AudioSource>();audio.playOnAwake=false;audio.loop=loop;
            audio.clip=Resources.Load<AudioClip>("BellTown/"+clip);
            audio.volume=volume;audio.spatialBlend=0;
            return audio;
        }
        void Suspend(bool pause)
        {
            if(pause==suspended)return;
            suspended=pause;
            if(pause){water.Pause();music.Pause();bell.Pause();voice.Pause();}
            else {water.UnPause();music.UnPause();bell.UnPause();voice.UnPause();}
        }
        void Update()
        {
            var s=GameSession.Instance;
            if(s==null||!s.Ready)return;
            // Allow the soundscape underneath conversation, but stop at menus and during respawn.
            bool talking=DialogueRunner.Instance!=null && DialogueRunner.Instance.Active;
            if(!s.Playing&&!talking){if(started)Suspend(true);return;}
            Suspend(false);
            float gain=ChapterBeats.Volume();water.volume=.36f*gain;bell.volume=.52f*gain;voice.volume=.32f*gain;
            if(!started){water.Play();started=true;decisionKnown=s.Data.CustomData.Get("dialogue:nhi_p0")=="1";}
            float dt=Time.unscaledDeltaTime;
            clock+=dt;
            Vector3 player=s.player.transform.position;
            bool wax=StoryState.Get("wax")=="1";
            if(!decisionKnown && s.Data.CustomData.Get("dialogue:nhi_p0")=="1")
            { decisionKnown=true;decisionAfterTalk=true; }
            if(decisionAfterTalk && s.Playing)
            { nextBell=clock+.8f;decisionAfterTalk=false; }
            muffler.cutoffFrequency=wax?510f:13000f;
            if(wax){voiceAt=-1;if(voice.isPlaying)voice.Stop();}
            bool guardian=s.BossAwake&&!s.Defeated(2)&&Mathf.Abs(player.x-s.foes[2].transform.position.x)<9;
            if(guardian&&!keeperAnnounced)
            {
                keeperAnnounced=true;nextBell=clock+24;voiceAt=-1;voice.Stop();
                bell.clip=lowBell;bell.Play();
            }
            if(clock>=nextBell)
            {
                bell.clip=guardian?lowBell:highBell;bell.Play();
                if(!wax&&!guardian&&clock>8)voiceAt=clock+1.15f;
                nextBell=clock+(guardian?24:20);
            }
            if(voiceAt>=0&&clock>=voiceAt){voice.Play();voiceAt=-1;}
            if(clock>=6.5f&&!musicStarted){music.Play();musicStarted=true;}
            if(musicStarted)musicGain=Mathf.MoveTowards(musicGain,guardian?.18f:talking?.32f:.59f,dt*.20f);
            music.volume=musicGain*ChapterBeats.Volume(true);
            if(!s.Playing)return;
            UpdateHarbor(s,player,Time.deltaTime);
        }
        void UpdateHarbor(GameSession s,Vector3 player,float dt)
        {
            var shore=ChapterLayouts.HarborShore;var boat=ChapterLayouts.HarborBoat;
            bool nearby=player.x>shore.Left-3.2f && player.x<boat.Right;
            if(player.x>shore.Right && player.x<boat.Left && player.y<shore.Top-1.1f && s.Health.IsAlive){
                ((EchoesOfTheForgotten.Interfaces.IDamageable)s.Health).Die();return;
            }
            if(!nearby){echoComplete=false;echoTime=0;}
            bool memory=nearby && s.Lantern.IsActive && s.Lantern.CurrentMode==LanternMode.MemoryVision;
            if(nearby&&!hinted && player.x<shore.Center){GameUI.Instance.Toast("Đèn khẽ rung bên mái chèo · F bật đèn, Q chọn Ký ức");hinted=true;}
            if(memory&&!echoComplete)
            {
                echoTime+=dt;
                float opacity=Mathf.Clamp01(Mathf.Min(echoTime/.75f,(5.2f-echoTime)/1.2f));
                echo.enabled=true;
                echo.color=new Color(.78f,.91f,1,.68f*opacity);
                float reach=Mathf.Clamp01(echoTime/2f);
                echo.transform.position=new Vector3(knot.position.x-.9f+.55f*reach,knot.position.y-.70f+.04f*Mathf.Sin(echoTime*3),0);
                thread.enabled=echoTime>.5f && opacity>.08f;
                Vector3 hand=echo.transform.position+new Vector3(.15f,.68f,0);
                thread.SetPosition(0,hand);thread.SetPosition(1,(hand+knot.position)*.5f-Vector3.up*.12f);
                thread.SetPosition(2,Vector3.Lerp(hand,knot.position,reach));
                if(echoTime>=5.2f)echoComplete=true;
            }
            else {echo.enabled=false;thread.enabled=false;if(!memory)echoTime=0;}
            if(!iceHint && player.x>shore.Left-.2f && player.x<shore.Right+.2f && player.y<shore.Top+2)
            {GameUI.Instance.Toast("Mặt nước lặng dưới mái nhà · hướng ra bến và nhấn L");iceHint=true;}
            if(iceLeft>0)
            {
                iceLeft=Mathf.Max(0,iceLeft-dt);
                iceArt.color=new Color(.85f,1,1,iceLeft>2?1:.52f+.28f*Mathf.Sin(iceLeft*12));
                if(iceLeft<=0)ice.SetActive(false);
            }
            if(!arrived && player.x>boat.Left && player.x<boat.Right && player.y<boat.Top+2 && player.y>boat.Top-.1f)
            {
                arrived=true;
                GameUI.Instance.Toast("Hai chỗ ngồi đã mòn trên thuyền. Sợi chỉ đỏ vẫn còn ở đó.");
            }
        }
        public void Freeze(Vector3 caster,float facing)
        {
            var shore=ChapterLayouts.HarborShore;var boat=ChapterLayouts.HarborBoat;
            bool fromShore=caster.x>=shore.Left-.2f && caster.x<=shore.Right+.2f && facing>0;
            bool fromBoat=caster.x>=boat.Left-.2f && caster.x<=boat.Right+.2f && facing<0;
            if(caster.y<shore.Top-.35f||caster.y>shore.Top+2.45f||(!fromShore&&!fromBoat))return;
            iceLeft=IceLife;iceArt.color=Color.white;ice.SetActive(true);
        }
        void OnDestroy(){if(Instance==this)Instance=null;}
    }
}
