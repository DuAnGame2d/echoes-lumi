using System.Collections.Generic;
using UnityEngine;
namespace EchoesOfTheForgotten.Gameplay
{
    public sealed class SpiritBolt : MonoBehaviour
    {
        Vector2 velocity;
        int damage;
        float life;
        CampaignFoe caster;
        bool owned;
        int encounter;
        bool friendly, piercing;
        readonly HashSet<CampaignFoe> struck=new HashSet<CampaignFoe>();
        LineRenderer trail;
        public static void Fire(Material ink,Vector2 from,Vector2 velocity,int damage,bool friendly,Color color,float life,string effect="arcane-orb",float width=.65f,bool piercing=true,CampaignFoe caster=null)
        {
            var go=new GameObject(friendly?"Lumi • projectile":"Boss • projectile");
            go.transform.position=from;
            var shot=go.AddComponent<SpiritBolt>();
            shot.caster=caster;shot.owned=caster!=null;shot.encounter=caster!=null?caster.EncounterVersion:0;
            shot.piercing=piercing;
            SpellEffect.Play(effect,from,width,life,go.transform,true);
            shot.velocity=velocity;shot.damage=damage;shot.life=life;shot.friendly=friendly;
            var line=go.AddComponent<LineRenderer>();
            line.sharedMaterial=ink;line.sortingOrder=20;line.positionCount=2;
            line.startWidth=.055f;line.endWidth=.17f;line.startColor=line.endColor=color;
            line.SetPosition(0,from);line.SetPosition(1,from);shot.trail=line;
        }
        static float DistanceToSegment(Vector2 point,Vector2 a,Vector2 b)
        {
            Vector2 ab=b-a;
            float t=Mathf.Clamp01(Vector2.Dot(point-a,ab)/Mathf.Max(.00001f,ab.sqrMagnitude));
            return Vector2.Distance(point,a+t*ab);
        }
        void Update()
        {
            var s=GameSession.Instance;
            if(s==null||s.Busy||(owned&&(caster==null||!caster.Fightable||caster.EncounterVersion!=encounter))){Destroy(gameObject);return;}
            if(!s.Playing)return;
            Vector2 a=transform.position,b=a+velocity*Time.deltaTime;
            if(friendly)
            {
                foreach(var foe in s.foes)
                    if(foe.Fightable&&!struck.Contains(foe)&&DistanceToSegment(foe.Center,a,b)<foe.HitRadius+.18f)
                    {
                        struck.Add(foe);
                        SpellEffect.Play("lumi-spark",foe.Center,.85f,.36f);
                        foe.Hit(damage);
                        if (!piercing) {Destroy(gameObject);return;}
                    }
            }
            else if(DistanceToSegment(s.player.transform.position,a,b)<.58f)
            {s.Combat.Receive(damage,a);Destroy(gameObject);return;}
            transform.position=b;
            trail.SetPosition(0,b-.65f*velocity.normalized);trail.SetPosition(1,b);
            life-=Time.deltaTime;if(life<=0)Destroy(gameObject);
        }
    }
}
