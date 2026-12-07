using UnityEngine;
using EchoesOfTheForgotten.Core;
using EchoesOfTheForgotten.Player;

namespace EchoesOfTheForgotten.Gameplay
{
    public sealed class ChapterPlace : MonoBehaviour
    {
        public int stage;
        public SpriteRenderer[] echoes, markers;
        public SpriteRenderer fixture;
        public SpriteRenderer[] windows;
        public GameObject path,cooled,nameplate;
        GameObject Ice => stage==4?cooled:path;
        public SpriteRenderer lantern;

        AudioSource ambience,sounds,score;
        // Phố Chuông starts its own score after the harbour introduction.
        static readonly string[] scoreNames={"m_rung","m_hang",null,"m_deo","m_lo","m_thuvien","m_thanh"};
        AudioClip[] footstepClips, iceFootstepClips;
        AudioClip cue,answer,landingClip,iceLandingClip,lastFootstep,echoStep;
        bool footPositionReady, wasGrounded;
        float strideDistance, airborneTime, echoPitch;
        const float StrideLength=1.8f;
        ChapterBeat beat;
        float clock, lastX, echoAt, echoAgain, memoryTime, nextSound, frozenUntil;
        bool active, ending, named;
        string choice="";
        public StageHazard forgeVent;
        public SpriteRenderer mineLetter;
        Rigidbody2D lift;
        LayoutSurface firstBridge, secondBridge;
        float liftTime;
        Vector2 liftStart;
        string HintFlag => "place_hint_"+stage;
        string GateFlag => "spell_gate_"+stage;

        static string[] cues={"howl","count","creak","whisper","hammer","creak","hum"};
        static string[] replies={"chisel","relief","creak","whisper","hammer","creak","ChuongXa"};
        AudioClip Clip(string id)=>Resources.Load<AudioClip>((id=="ChuongXa"?"BellTown/":"Beats/")+id);
        AudioSource Source(bool loop=false)
        {
            var audio=gameObject.AddComponent<AudioSource>();
            audio.playOnAwake=false;audio.loop=loop;return audio;
        }
        void Start()
        {
            beat=ChapterBeats.All[stage];
            ambience=Source(true);sounds=Source();
            if(scoreNames[stage]!=null)
            {
                ambience.clip=Clip(beat.Loop);
                score=Source(true);
                score.clip=Resources.Load<AudioClip>("ChapterMusic/"+scoreNames[stage]);
            }
            footstepClips=LoadFootsteps(beat.Step);
            landingClip=Resources.Load<AudioClip>("Footsteps/"+beat.Step+"/landing");
            if(stage==2 || stage==3 || stage==4)
            {
                iceFootstepClips=LoadFootsteps("ice");
                iceLandingClip=Resources.Load<AudioClip>("Footsteps/ice/landing");
            }
            cue=Clip(cues[stage]);answer=Clip(replies[stage]);
            if(stage==1 && path!=null){
                firstBridge=ChapterLayouts.All[stage].Surface("echo_a");
                secondBridge=ChapterLayouts.All[stage].Surface("echo_b");
                lift=path.GetComponent<Rigidbody2D>();
                if(lift==null)lift=path.AddComponent<Rigidbody2D>();
                lift.bodyType=RigidbodyType2D.Kinematic;
                lift.interpolation=RigidbodyInterpolation2D.Interpolate;
                liftStart=path.transform.position;
            }
        }
        void Play(AudioClip clip,float volume=1,float pitch=1)
        {if(clip!=null){sounds.pitch=pitch;sounds.PlayOneShot(clip,volume);}}
        void Update()
        {
            var s=GameSession.Instance;
            if(s==null||!s.Ready)return;
            bool live=s.Playing || (DialogueRunner.Instance!=null && DialogueRunner.Instance.Active);
            if(score!=null && score.clip!=null)
            {
                score.volume=.65f*ChapterBeats.Volume(music:true);
                if(live && !score.isPlaying)
                {
                    score.UnPause();
                    if(!score.isPlaying)score.Play();
                }
                else if(!live && score.isPlaying)score.Pause();
            }
            if(!s.Playing)
            {
                footPositionReady=false;
                strideDistance=airborneTime=echoAt=echoAgain=0f;
            }
            if(!live){if(ambience.isPlaying)ambience.Pause();sounds.Stop();return;}
            ambience.volume=.65f*ChapterBeats.Volume();
            sounds.volume=.7f*ChapterBeats.Volume();
            if(ambience.clip!=null&&!ambience.isPlaying){ambience.UnPause();if(!ambience.isPlaying)ambience.Play();}
            if(!s.Playing)return;
            clock+=Time.deltaTime;
            Vector3 p=s.player.transform.position;
            UpdateFootsteps(s.player,p.x);
            if(echoAt>0 && clock>=echoAt){PlayFootstepAudio(echoStep,.17f,echoPitch*.93f);echoAt=0;}
            if(echoAgain>0 && clock>=echoAgain){PlayFootstepAudio(echoStep,.09f,echoPitch*.78f);echoAgain=0;}
            if(stage==2)return;
            float dx=p.x-transform.position.x;
            bool near=Mathf.Abs(dx)<8 && Mathf.Abs(p.y-transform.position.y)<5;
            if(near && s.Data.CustomData.Get(HintFlag)!="1"){
                GameUI.Instance.Toast(beat.Hint);
                s.Data.CustomData.Set(HintFlag,"1");
            }
            if(!active && (stage==4||stage==6) && s.Data.CustomData.Get(GateFlag)=="1"){
                active=true;path.SetActive(false);
            }
            UpdateMemories(s,p,near);
            UpdateSoundCue(s,near);
            ObserveChoice(s,near);
            if(frozenUntil>0 && clock>=frozenUntil){Ice.SetActive(false);frozenUntil=0;}
            UpdateEnding(s);
        }
        void UpdateMemories(GameSession s,Vector3 p,bool near)
        {
            bool atEcho=stage==6?Vector3.Distance(p,echoes[0].transform.position)<7:near;
            bool vision=atEcho && s.Lantern.IsActive && s.Lantern.CurrentMode==beat.Mode;
            if(nameplate!=null)nameplate.SetActive(vision);
            memoryTime=vision?memoryTime+Time.deltaTime:0;
            for(int i=0;i<echoes.Length;i++)
            {
                var e=echoes[i];
                if(stage==1)
                {
                    float t=(memoryTime-i*.40f)%16;
                    e.enabled=vision && t>=0 && t<6.5f;
                    if(e.enabled){
                        float x=transform.position.x-3+t*1.25f;
                        float height=Mathf.Lerp(firstBridge.Top,secondBridge.Top,Mathf.InverseLerp(firstBridge.Right,secondBridge.Left,x));
                        e.transform.position=new Vector3(x,height+.035f*Mathf.Sin(t*9),0);
                    }
                }
                else e.enabled=stage==5 && i==1?named:vision;
            }
            if(stage==3 && vision)
                for(int i=0;i<echoes.Length;i++)
                    if((p-echoes[i].transform.position).sqrMagnitude<2 && echoes[i].color.a>.5f){
                        GameUI.Instance.Toast(new[]{"Anh nhớ ăn cơm đúng giờ nhé.","Em để sợi chỉ ở cửa.","Đừng cởi ra. — Liên"}[i]);
                        echoes[i].color=new Color(.8f,.85f,1,.48f);
                        if(s.Data.CustomData.Get("dialogue:dualthu_p0_c1")=="1")Play(answer);
                    }
            
        }
        void UpdateSoundCue(GameSession s,bool near){
            if(!lampPlaced && clock>=nextSound)
            {
                float interval=stage==0?14-s.Shards*2:stage==5&&s.foes[2].SecondPhase?2:8;
                nextSound=clock+interval;
                if(stage==0||near||stage==6)Play(answeredCount(s)?answer:cue,stage==0?.25f+s.Shards*.14f:.4f);
            }
        }
        void FixedUpdate()
        {
            var s=GameSession.Instance;
            if(lift==null || !active || s==null || !s.Playing)return;
            liftTime+=Time.fixedDeltaTime;
            float height=(1-Mathf.Cos(liftTime*1.5f))*1.15f;
            lift.MovePosition(liftStart+Vector2.up*height);
            if(mineLetter==null)return;
            bool read=s.Data.CustomData.Get("mine_lift_letter")=="1";
            mineLetter.enabled=!read;
            if(!read && height>1.75f && Vector2.Distance(s.player.transform.position,mineLetter.transform.position)<1.55f){
                GameUI.Instance.Toast("Mảnh thư bên ròng rọc · “Con đếm đủ hai mươi người rồi. Bố nhớ đếm cả con nhé.”");
                s.Data.CustomData.Set("mine_lift_letter","1");mineLetter.enabled=false;
            }
        }
        void UpdateEnding(GameSession s){
            if(ending){
                for(int i=0;i<windows.Length;i++)
                    windows[i].color=i<2+2*StoryState.Tier() && clock>=endingAt+i*.4f?Color.yellow:Color.gray;
                if(clock>=endingAt+2.8f){ending=false;s.Finish();}
            }
        }
        float endingAt;
        bool lampPlaced;
        public bool PlaceLamp(GameSession s)
        {
            if(stage!=6||windows==null)return false;
            if(lampPlaced)return ending;
            lampPlaced=ending=true;endingAt=clock;
            var lamp=Instantiate(lantern.gameObject, s.player.transform.position+Vector3.down*.7f,Quaternion.identity);
            lamp.transform.localScale=lantern.transform.lossyScale;
            lantern.enabled=false;Play(answer,1,.9f);
            GameUI.Instance.Toast("Lumi đặt đèn xuống. Từng ô cửa sáng trở lại.");
            return true;
        }
        bool answeredCount(GameSession s)=>stage==1 && s.Data.CustomData.Get("dialogue:thodem_p1_c1")=="1";
        void ObserveChoice(GameSession s,bool near)
        {
            string value="";
            if(stage==4)value=StoryState.Get("forge");
            if(stage==0&&near&&s.Data.CustomData.Get("dialogue:khacbia_p0_c1")=="1")value="Liên";
            if(answeredCount(s))value="21";
            if(stage==5)value=s.Data.CustomData.Get("dialogue:bamuc_p1_c1")=="1"?"miner":StoryState.Get("ghe");
            if(string.IsNullOrEmpty(value)||value==choice)return;
            choice=value;Play(answer);
            if(stage==0){fixture.color=Color.yellow;GameUI.Instance.Toast("Trên bia hiện hai nét chữ cuối cùng · Liên");}
            if(stage==5)named=value=="miner";
        }
        public string GateHint(GameSession session)
        {
            if ((stage != 4 && stage != 6) || path == null || !path.activeSelf)
                return "";
            Vector3 delta = path.transform.position - session.player.transform.position;
            if (Mathf.Abs(delta.x) > 7f || Mathf.Abs(delta.y) > 3f)
                return "";
            if (!session.Defeated(1))
                return "Cổng khóa · Hạ quái giữ ấn đang tuần tra trước cổng.";
            string spell = stage == 4 ? "[I] Địa hỏa" : "[P] Tam tinh";
            float wait = session.Combat.Cooldown(stage);
            if (wait > 0f)
                return spell + " đang hồi · " + Mathf.CeilToInt(wait) + " giây";
            if (Mathf.Abs(delta.x) > 1.2f && delta.x * session.player.FacingDirection < 0)
                return (delta.x > 0 ? "[D] Quay sang phải" : "[A] Quay sang trái") + " rồi nhấn " + spell + " để mở cổng";
            return "Nhấn " + spell + " để mở cổng song sắt";
        }
        static AudioClip[] LoadFootsteps(string material)
        {
            var clips=new AudioClip[3];
            for(int i=0;i<clips.Length;i++)
                clips[i]=Resources.Load<AudioClip>("Footsteps/"+material+"/step_"+(i+1));
            return clips;
        }

        void UpdateFootsteps(PlayerController player,float x)
        {
            bool grounded=player.IsGrounded && player.Velocity.y<=.3f;
            float distance=Mathf.Abs(x-lastX);
            lastX=x;
            if(!footPositionReady || distance>1.2f)
            {
                footPositionReady=true;
                wasGrounded=grounded;
                strideDistance=airborneTime=0f;
                return;
            }

            if(!grounded)
            {
                airborneTime+=Time.deltaTime;
                strideDistance=0f;
            }
            else if(!wasGrounded)
            {
                if(airborneTime>=.12f)PlayFootstep(player,true);
                airborneTime=0f;
            }
            else if(player.IsMoving && Mathf.Abs(player.Velocity.x)>.25f)
            {
                strideDistance+=distance;
                if(strideDistance>=StrideLength)
                {
                    strideDistance-=StrideLength;
                    PlayFootstep(player,false);
                }
            }
            wasGrounded=grounded;
        }

        void PlayFootstep(PlayerController player,bool landing)
        {
            var ground=player.GroundCollider.gameObject;
            var harbor=BellTownHarbor.Instance;
            bool ice=ground==Ice || (harbor!=null && ground==harbor.ice);
            var variants=ice && iceFootstepClips!=null ? iceFootstepClips : footstepClips;
            AudioClip clip=ice && iceLandingClip!=null ? iceLandingClip : landingClip;
            if(!landing)
            {
                int variant=Random.Range(0,variants.Length);
                if(variants[variant]==lastFootstep)variant=(variant+1)%variants.Length;
                clip=lastFootstep=variants[variant];
            }
            if(clip==null)return;

            float pitch=Random.Range(.94f,1.06f);
            float volume=landing?.56f:Random.Range(.34f,.44f);
            PlayFootstepAudio(clip,volume,pitch);
            if(stage==1)
            {
                echoStep=clip;
                echoPitch=pitch;
                echoAt=clock+.115f;
                echoAgain=clock+.25f;
            }
        }

        static void PlayFootstepAudio(AudioClip clip,float volume,float pitch)
        {
            var audio=AudioManager.Instance;
            if(!audio.Muted)audio.PlaySFX(clip,volume,pitch);
        }

        public void Cast(int slot,Vector3 p,float facing)
        {
            if(stage==2 || beat==null)return;
            bool gateSpell=(stage==4||stage==6) && slot==beat.Spell;
            Vector3 delta=(gateSpell?path.transform.position:transform.position)-p;
            if(Mathf.Abs(delta.x)>7 || Mathf.Abs(delta.y)>3 || (Mathf.Abs(delta.x)>1.2f && delta.x*facing<0))return;
            if(slot==2 && (stage==3||stage==4)){Ice.SetActive(true);frozenUntil=clock+9;if(forgeVent!=null)forgeVent.Cool(9f);return;}
            if(slot!=beat.Spell||active)return;
            if(gateSpell && !GameSession.Instance.Defeated(1)){
                GameUI.Instance.Toast("Hạ quái giữ ấn đang tuần tra trước cổng.");return;
            }
            active=true;fixture.color=new Color(.65f,1,.87f);
            if(stage==1||stage==5)path.SetActive(true);
            if(stage==4||stage==6){path.SetActive(false);GameSession.Instance.Data.CustomData.Set(GateFlag,"1");}
            for(int i=0;i<markers.Length;i++){
                markers[i].color=Color.yellow;
                SpellEffect.Play("lumi-spark",markers[i].transform.position,.85f,.55f);
            }
            if(stage==4||stage==6)GameUI.Instance.Toast("Đèn đã sáng · Cổng mở");
        }
    }
}
