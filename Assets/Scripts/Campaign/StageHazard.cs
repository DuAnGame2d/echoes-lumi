using UnityEngine;
using EchoesOfTheForgotten.Core;

namespace EchoesOfTheForgotten.Gameplay
{
    public sealed class StageHazard : MonoBehaviour
    {
        public float phase;
        public float hitHalfWidth=.55f;
        public SpriteRenderer artwork;
        public Sprite[] frames;
        public AudioClip warnClip, burstClip;
        const float HearingDistance=14f;
        float lastCycle=-1f;
        AudioSource trapSound;
        const float WarningEnds=1f, BurstEnds=1.8f, Period=3.8f;
        float elapsed;

        float coolLeft;
        public void Cool(float seconds)
        {
            coolLeft=seconds;
            lastCycle=-1f;
            artwork.enabled=false;
            if(trapSound!=null)trapSound.Stop();
        }
        void FixedUpdate()
        {
            var session=GameSession.Instance;
            if(session==null || !session.Playing || artwork==null || frames==null || frames.Length!=16)return;
            if(coolLeft>0){coolLeft-=Time.fixedDeltaTime;if(coolLeft<=0){artwork.enabled=true;elapsed=Period-phase;}return;}
            elapsed+=Time.fixedDeltaTime;
            float cycle=(elapsed+phase)%Period;
            bool active=cycle>=WarningEnds && cycle<BurstEnds;
            var point=transform.position;
            var player=session.player.transform.position;
            if(cycle<WarningEnds && (lastCycle<0f || cycle<lastCycle))
                PlayNear(warnClip,.35f,player,point);
            else if(active && lastCycle>=0f && lastCycle<WarningEnds)
                PlayNear(burstClip,.45f,player,point);
            lastCycle=cycle;

            int frame;
            if(cycle<WarningEnds)frame=(int)(cycle/WarningEnds*4);
            else if(active)frame=4+Mathf.Clamp((int)((cycle-WarningEnds)/(BurstEnds-WarningEnds)*8),0,7);
            else frame=12+Mathf.Clamp((int)((cycle-BurstEnds)*6),0,3);
            artwork.sprite=frames[frame];
            if(!active)return;
            if(session.stage==3 && Mathf.Abs(player.x-point.x)<2.4f){
                if(session.Combat.GuardLeft>0)return;
                var rb=session.player.GetComponent<Rigidbody2D>();
                rb.AddForce(Vector2.left*22f,ForceMode2D.Force);
            }
            if(Mathf.Abs(player.x-point.x)<hitHalfWidth && player.y>point.y-.8f && player.y<point.y+1.65f)
            {
                int hp=session.Health.CurrentHP;
                session.Combat.Receive(1,point);
                if(session.Health.CurrentHP<hp)GameUI.Instance.Toast("Bẫy nổ · nhảy qua lúc bẫy tắt.");
            }
        }

        void PlayNear(AudioClip clip,float volume,Vector3 player,Vector3 trap)
        {
            if(clip==null)return;
            float distance=Vector2.Distance(player,trap);
            if(distance>=HearingDistance)return;

            float mixVolume=ChapterBeats.Volume(step:true);
            if(AudioManager.Instance.Muted || mixVolume<=0f)return;

            if(trapSound==null)
            {
                trapSound=gameObject.AddComponent<AudioSource>();
                trapSound.playOnAwake=false;
                trapSound.spatialBlend=0f;
            }
            float attenuation=1f-distance/HearingDistance;
            trapSound.volume=mixVolume;
            trapSound.PlayOneShot(clip,volume*attenuation*attenuation);
        }
    }
}
