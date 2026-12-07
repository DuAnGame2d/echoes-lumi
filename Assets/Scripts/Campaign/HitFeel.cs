using UnityEngine;

namespace EchoesOfTheForgotten.Gameplay
{
    public static class HitFeel
    {
        static FollowCamera camera;
        static bool holding;
        static float savedScale, resumeAt, latestResume;

        public static void Attach(FollowCamera next) { camera=next; }
        public static void Detach(FollowCamera previous)
        {
            if(camera!=previous)return;
            Release();
            camera=null;
        }
        public static void Pulse(float strength,float shakeSeconds,float freezeSeconds=0)
        {
            var session=GameSession.Instance;
            if(camera==null || session==null || !session.Playing)return;
            camera.Shake(strength,shakeSeconds);
            if(freezeSeconds<=0)return;
            float now=Time.unscaledTime;
            if(!holding)
            {
                if(Time.timeScale<=0)return;
                savedScale=Time.timeScale;
                holding=true;
                latestResume=now+.10f;
                resumeAt=now;
                Time.timeScale=0;
            }
            resumeAt=Mathf.Min(latestResume,Mathf.Max(resumeAt,now+freezeSeconds));
        }
        // The state manager sets the new state's scale before announcing a transition.
        public static void StateChanged() { holding=false; }
        public static void Tick()
        {
            if(holding && Time.unscaledTime>=resumeAt)Release();
        }
        static void Release()
        {
            if(holding && Time.timeScale==0 && GameSession.Instance!=null && GameSession.Instance.Playing)
                Time.timeScale=savedScale;
            holding=false;
        }
    }
}
