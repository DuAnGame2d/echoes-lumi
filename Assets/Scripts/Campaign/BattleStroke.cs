using UnityEngine;

namespace EchoesOfTheForgotten.Gameplay
{
    public sealed class BattleStroke : MonoBehaviour
    {
        float expires;
        public static void Line(Material ink,Color color,float width,float duration,params Vector3[] points)
        {
            var go=new GameObject("Spirit trail");
            var effect=go.AddComponent<BattleStroke>();
            effect.expires=Time.time+duration;
            var line=go.AddComponent<LineRenderer>();
            line.sharedMaterial=ink;
            line.useWorldSpace=true;
            line.startColor=line.endColor=color;
            line.startWidth=width;
            line.endWidth=width*.65f;
            line.sortingOrder=18;
            line.positionCount=points.Length;
            line.SetPositions(points);
        }
        public static void Ring(Material ink,Vector3 center,float radius,Color color,float seconds)
        {
            var points=new Vector3[25];
            for(int i=0;i<points.Length;i++)
            {
                float angle=i*2*Mathf.PI/(points.Length-1);
                points[i]=center+new Vector3(Mathf.Cos(angle),Mathf.Sin(angle),0)*radius;
            }
            Line(ink,color,.07f,seconds,points);
        }
        void Update(){if(Time.time>=expires)Destroy(gameObject);}
    }
}
