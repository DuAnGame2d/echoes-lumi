using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
namespace EchoesOfTheForgotten.Gameplay
{
    public sealed class LumiCombat : MonoBehaviour
    {
        public Material ink;
        public int CastSerial { get; private set; }
        public string CastAnimation { get; private set; } = "CastBolt";
        float priorityPoseUntil;
        void BeginCast(string clip, float duration, bool basic=false)
        {
            if(basic && Time.time<priorityPoseUntil)return;
            if(!basic)priorityPoseUntil=Time.time+duration;
            CastAnimation=clip;
            CastSerial++;
            poseUntil=Time.time+duration;
        }
        public bool Attacking => Time.time < poseUntil;
        public float GuardLeft => Mathf.Max(0,guardUntil-Time.time);
        readonly float[] readyAt=new float[8];
        float poseUntil,guardUntil,guardPulse;
        const int HealAmount=2;
        const float HealInterval=12f;
        float healReadyAt;
        public float HealingCooldown => Mathf.Max(0,healReadyAt-Time.time);
        public void RestoreHealingCooldown(float remaining)
        {
            healReadyAt=Time.time+(float.IsNaN(remaining)?0:Mathf.Clamp(remaining,0,HealInterval));
        }
        public bool CastHeal()
        {
            var session=Session;
            if(session==null || !session.Playing || !session.Health.IsAlive || HealingCooldown>0) return false;
            if(session.Health.IsFullHealth)
            {
                GameUI.Instance.Toast("Lumi đang đầy máu.");
                return false;
            }
            int before=session.Health.CurrentHP;
            session.Health.Heal(HealAmount);
            healReadyAt=Time.time+HealInterval;
            BeginCast("CastHeal",.5f);
            SpellEffect.Play("lumi-heal",transform.position,2.8f,2.1f,transform);
            Sound("Skill");
            session.SaveProgress();
            GameUI.Instance.Toast("Sinh hoa · +"+(session.Health.CurrentHP-before)+" HP");
            return true;
        }
        AudioSource sounds;
        readonly System.Collections.Generic.Dictionary<string,AudioClip> clips=new System.Collections.Generic.Dictionary<string,AudioClip>();
        void Awake()
        {
            sounds=gameObject.AddComponent<AudioSource>();sounds.playOnAwake=false;sounds.spatialBlend=0;
            foreach(var name in new[]{"Slash","Skill","Impact","Ruby","Victory"})clips[name]=Resources.Load<AudioClip>("Audio/"+name);
        }
        public void Sound(string id)
        {if(sounds!=null&&clips.TryGetValue(id,out var clip)&&clip!=null)sounds.PlayOneShot(clip,.42f);}
        public float Cooldown(int slot)=>Mathf.Max(0,readyAt[slot]-Time.time);
        GameSession Session=>GameSession.Instance;
        static readonly Color Mint=new Color(.42f,1f,.70f);
        public void ResetBattle(){StopAllCoroutines();iceActive=false;iceHits.Clear();priorityPoseUntil=guardUntil=poseUntil=0;System.Array.Clear(readyAt,0,readyAt.Length);}
        void Update()
        {
            var s=Session;var k=Keyboard.current;
            if(s==null||!s.Playing)return;
            AdvanceIceWave(s);
            if(k==null)return;
            if(k.rKey.wasPressedThisFrame && CastHeal())return;
            if(GuardLeft>0 && Time.time>=guardPulse)
            {
                guardPulse=Time.time+.5f;

                Area(transform.position,1.6f,2+ForgeBonus);
            }
            int slot=k.kKey.wasPressedThisFrame?1:k.lKey.wasPressedThisFrame?2:k.uKey.wasPressedThisFrame?3:
                     k.iKey.wasPressedThisFrame?4:k.oKey.wasPressedThisFrame?5:k.pKey.wasPressedThisFrame?6:
                     k.hKey.wasPressedThisFrame?7:k.jKey.isPressed?0:-1;
            if(slot<0)return;
            if(slot>s.Mastery){GameUI.Instance.Toast("Chiêu này mở sau boss chương "+slot+".");return;}
            if(Cooldown(slot)>0)return;
            readyAt[slot]=Time.time+Chapters.Recovery[slot];
            if(slot==0||slot==1||slot==6) BeginCast("CastBolt",.25f,slot==0);
            else if(slot==2||slot==4||slot==5) BeginCast("CastEarth",.5f);
            else BeginCast("CastRing",.5f);
            Sound("Skill");
            HitFeel.Pulse(slot==0?.012f:.035f,.085f);
            float face=s.player.FacingDirection;
            Vector3 here=transform.position,front=Vector3.right*face;
            Session.place?.Cast(slot,here,face);
            foreach(var trial in FindObjectsByType<ChapterRoomTrial>(FindObjectsSortMode.None))
                trial.Cast(s,slot,here);
            int baseHit=3+s.Mastery+ForgeBonus;   // Ông Tro's reforged lantern
            switch(slot)
            {
                case 0:
                    SpellEffect.Play("lumi-spark",here+front*.48f,.78f,.25f,transform);
                    SpiritBolt.Fire(ink,here+front*.38f,front*10,baseHit,true,Mint,.68f,"lumi-orb",.64f,false);
                    break;
                case 1:
                    SpellEffect.Play("lumi-spark",here+front*.4f,1.35f,.32f);
                    SpiritBolt.Fire(ink,here+front*.38f,front*13,baseHit+3,true,Mint,.84f,"lumi-bolt",1f);
                    break;
                case 2:
                    CastIceWave(here,face,baseHit+5);
                    break;
                case 3:
                    guardUntil=Time.time+2.6f;
                    guardPulse=0;
                    SpellEffect.Play("lumi-shield",here,2.7f,2.6f,transform);
                    break;
                case 4: StartCoroutine(Eruption(here+front*2.4f,front,baseHit+8));break;
                case 5:
                    CastLightning(here+front*.4f+Vector3.up*.12f,front,baseHit);
                    break;
                case 6:
                    for(int n=-1;n<=1;n++)
                        SpiritBolt.Fire(ink,here,(front+Vector3.up*.13f*n).normalized*15,baseHit+2,true,Mint,.8f,"lumi-void",.72f);
                    break;
                case 7:
                    SpellEffect.Play("lumi-sun",here,16f,1.8f);Area(here,8,baseHit+23);break;
            }
        }
        const float IceReach=7.5f, IceDuration=1.65f;
        readonly System.Collections.Generic.HashSet<CampaignFoe> iceHits=new System.Collections.Generic.HashSet<CampaignFoe>();
        Vector3 iceBase;
        float iceFacing,iceStart;
        int iceDamage;
        bool iceActive;

        void CastIceWave(Vector3 caster,float facing,int damage)
        {
            iceBase=caster+Vector3.right*(facing*.32f)-Vector3.up*.83f;
            if(BellTownHarbor.Instance!=null)BellTownHarbor.Instance.Freeze(caster,facing);
            iceFacing=facing;
            iceStart=Time.time;
            iceDamage=damage;
            iceHits.Clear();
            iceActive=true;
            SpellEffect.Play("emerald-spines",iceBase,IceReach,IceDuration,null,false,facing<0);
        }

        void AdvanceIceWave(GameSession session)
        {
            if(!iceActive)return;
            // The source animation travels from 0.04 to 0.48 s and shatters at 1.42 s.
            float t=(Time.time-iceStart)*3f/IceDuration;
            if(t>=1.42f){iceActive=false;return;}
            if(t<.06f)return;
            float u=Mathf.Clamp01((t-.04f)/.44f);
            float front=IceReach*(1f-(float)System.Math.Pow(1f-u,1.7));
            foreach(var foe in session.foes)
            {
                if(!foe.Fightable||iceHits.Contains(foe))continue;
                float x=(foe.Center.x-iceBase.x)*iceFacing;
                if(x<0 || x>IceReach+foe.HitRadius || x-foe.HitRadius>front)continue;
                float height=IceReach*56f/172f*(.22f+.78f*Mathf.Clamp01(x/IceReach));
                float y=foe.Center.y-iceBase.y;
                if(y < -foe.HitRadius || y>height+foe.HitRadius)continue;
                iceHits.Add(foe);
                foe.Hit(iceDamage);
            }
        }

        static void DrawArc(Vector3 from,Vector3 to)
        {
            Vector2 delta=to-from;
            float distance=Vector2.Distance(from,to);
            if(distance>.05f)
            {
                float angle=(float)(System.Math.Atan2(delta.y,delta.x)*180/System.Math.PI);
                SpellEffect.Play("lumi-arc",from,distance,.38f,null,false,false,angle);
            }
            SpellEffect.Play("lumi-zap",to,1.35f,.65f);
        }

        void CastLightning(Vector3 hand,Vector3 forward,int baseHit)
        {
            var target=Nearest(transform.position,8,null);
            Vector3 impact=target!=null?(Vector3)target.Center:hand+forward*4f;
            DrawArc(hand,impact);
            SpellEffect.Play("lumi-strike",impact,2.5f,1f);
            if(target==null)return;
            target.Hit(baseHit+10);
            var next=Nearest(impact,6,target);
            if(next==null)return;
            DrawArc(impact,next.Center);
            next.Hit(baseHit+7);
        }

        int ForgeBonus => StoryState.Get("forge")=="reforge"?1:0;

        CampaignFoe Nearest(Vector2 point,float radius,CampaignFoe skip)
        {
            CampaignFoe best=null;foreach(var foe in Session.foes)
            {float d=Vector2.Distance(point,foe.Center);if(foe!=skip&&foe.Fightable&&d<radius){radius=d;best=foe;}}
            return best;
        }
        void Area(Vector2 origin,float radius,int damage)
        {foreach(var foe in Session.foes)if(foe.Fightable&&Vector2.Distance(origin,foe.Center)<=radius+foe.HitRadius)foe.Hit(damage);}
        IEnumerator Eruption(Vector3 start,Vector3 forward,int damage)
        {
            for(int i=0;i<3;i++)
            {
                yield return new WaitForSeconds(.14f);
                if(Session==null||!Session.Playing)yield break;
                Vector3 point=start+forward*i*1.4f;
                SpellEffect.Play("lumi-pillar",point-Vector3.up*.83f,2.5f,1.30f);
                Area(point,1.45f,damage);
            }
        }
        public void Receive(int damage,Vector2 source)
        {
            if(!Session.Playing||GuardLeft>0)return;
            int before=Session.Health.CurrentHP;
            Session.Health.TakeDamage(damage,source);
            if(Session.Health.CurrentHP<before)HitFeel.Pulse(.10f,.16f,.05f);
        }
    }
}
