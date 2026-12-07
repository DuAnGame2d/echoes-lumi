using UnityEngine;

namespace EchoesOfTheForgotten.Gameplay
{
    // A marked area has a fixed footprint from the first warning until impact.
    public sealed class BossStrikeZone : MonoBehaviour
    {
        CampaignFoe owner;
        string effect;
        float halfWidth, height, warning, activeTime;
        int damage, encounter;
        bool released, hit;
        GameObject warningRune;
        static void DrawRunePart(Transform root,Material material,Vector3[] points,float width)
        {
            var line=new GameObject("Rune stroke").AddComponent<LineRenderer>();
            line.transform.SetParent(root,false);
            line.useWorldSpace=false;
            line.sharedMaterial=material;
            line.sortingOrder=17;
            line.startColor=line.endColor=new Color(1f,.27f,.22f,.92f);
            line.startWidth=line.endWidth=width;
            line.positionCount=points.Length;
            line.SetPositions(points);
        }
        void DrawWarning(Material material)
        {
            warningRune=new GameObject("Warning rune");
            warningRune.transform.SetParent(transform,false);
            var ring=new Vector3[33];
            for(int i=0;i<ring.Length;i++)
            {
                float a=i*Mathf.PI/16;
                ring[i]=new Vector3(halfWidth*Mathf.Cos(a),.14f+.12f*Mathf.Sin(a),0);
            }
            DrawRunePart(warningRune.transform,material,ring,.055f);
            for(int i=-1;i<=1;i++)
            {
                float x=i*halfWidth*.52f;
                DrawRunePart(warningRune.transform,material,new[]{new Vector3(x-.09f,.13f,0),
                    new Vector3(x,.29f,0), new Vector3(x+.09f,.13f,0)},.045f);
            }
        }

        public static void Mark(CampaignFoe boss, float x, float floor, float width, float height,
                                float delay, float duration, string effect, int damage)
        {
            var point=new Vector3(x,floor,0);
            var zone=new GameObject(effect+" · vùng báo đòn").AddComponent<BossStrikeZone>();
            zone.transform.position=point;
            zone.owner=boss;
            zone.encounter=boss.EncounterVersion;
            zone.effect=effect;
            zone.damage=damage;
            zone.halfWidth=width*.5f;
            zone.height=height;
            zone.warning=delay;
            zone.activeTime=duration;
            if (height>2.6f)
                BattleStroke.Line(boss.ink,new Color(1,.68f,.26f),.045f,delay,point,point+Vector3.up*height);
            zone.DrawWarning(boss.ink);
        }

        void Update()
        {
            var s=GameSession.Instance;
            if(s==null||owner==null||!owner.Fightable||s.Busy||owner.EncounterVersion!=encounter)
            {Destroy(gameObject);return;}
            if(!s.Playing)return;
            if(!released)
            {
                warning-=Time.deltaTime;
                if(warning>0)return;
                released=true;
                if(warningRune!=null)warningRune.SetActive(false);
                if(height>2.6f)
                    BattleStroke.Line(owner.ink,new Color(.85f,.9f,1),.15f,activeTime,transform.position,transform.position+Vector3.up*height);
                SpellEffect.Play(effect,transform.position+Vector3.up*height*.45f,halfWidth*2,Mathf.Max(.35f,activeTime));
                BattleStroke.Line(owner.ink,new Color(1,.22f,.14f),.12f,activeTime,
                    transform.position-Vector3.right*halfWidth,transform.position+Vector3.right*halfWidth);
            }
            Vector2 player=s.player.transform.position;
            float dy=player.y-transform.position.y;
            if(!hit&&Mathf.Abs(player.x-transform.position.x)<=halfWidth&&dy>-.4f&&dy<height+.65f)
            {
                hit=true;
                s.Combat.Receive(damage,transform.position);
            }
            activeTime-=Time.deltaTime;
            if(activeTime<=0)Destroy(gameObject);
        }
    }
}
