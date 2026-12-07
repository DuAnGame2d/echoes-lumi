using UnityEngine;

namespace EchoesOfTheForgotten.Gameplay
{
    public sealed partial class CampaignFoe
    {
        // 0 ready, 1/2 stride or wing beats, 3 anticipation, 4 contact, 5 recoil.
        public Sprite[] poses;
        public int EncounterVersion { get; private set; }
        int committedPattern;
        float strikeUntil, signatureTime;
        bool performing;
        int beat;
        float fromX, toX, fromY, direction;
        bool empowered;

        static readonly int[][] Opening={
            new[]{1,0,5},new[]{2,5,1},new[]{3,5,0},new[]{4,1,5},
            new[]{1,5,3},new[]{4,5,3},new[]{1,5,4,3}
        };
        static readonly int[][] Finale={
            new[]{5,1,0,1},new[]{5,4,1,2},new[]{5,3,0,2},new[]{5,1,4,2},
            new[]{5,1,3,4},new[]{5,4,3,2},new[]{5,1,4,5,3,0}
        };
        static readonly string[] SignatureNames={"Rễ truy dấu","Tơ treo ngược","Dư chấn chuông","Mưa băng","Vệt dung nham","Cổng trang trắng","Tam trảm nhật thực"};
        public string MoveName => Boss && (performing || (windup>0&&committedPattern==5)) ? SignatureNames[chapter] : "";
        public bool SecondPhase => Boss && HP>0 && HP*2<=MaxHP;

        void LateUpdate()
        {
            if(HasRegularFrames && body!=null)
            {
                var session=GameSession.Instance;
                if(session==null || !session.Playing)return;
                int regularFrame;
                if(HP==0)
                {
                    // Recoil, settle on the ground, then erode into drifting pixels.
                    regularFrame=defeatTime<.10f?8:defeatTime<.32f?9:
                        Mathf.Min(17,10+(int)((defeatTime-.32f)*10f));
                }
                else if(Time.time<strikeUntil)regularFrame=7;
                else if(Time.time<flash)regularFrame=8;
                else if(windup>0)regularFrame=6;
                else regularFrame=(int)(patrolTime*8f)%6;
                body.sprite=poses[regularFrame];
                return;
            }
            if(!Boss||poses==null||poses.Length!=6||body==null)return;
            int frame=0;
            if(Fightable && GameSession.Instance.Playing)
            {
                if(performing)frame=SignaturePose();
                else if(windup>0)frame=3;
                else if(dashRemaining>0||Time.time<strikeUntil)frame=4;
                else if(Time.time<flash)frame=5;
                else
                {
                    int step=(int)(patrolTime*(chapter==2?4:7))%4;
                    frame=step==1?1:step==3?2:0;
                }
            }
            else if(GameSession.Instance!=null&&!GameSession.Instance.Playing)return;
            body.sprite=poses[frame];
        }

        int SignaturePose()
        {
            if(chapter==1)return signatureTime<.62f?3:signatureTime<1.03f?4:5;
            if(Time.time<strikeUntil)return 4;
            return beat==0?3:5;
        }

        void StartSignature(GameSession session)
        {
            performing=true;
            beat=0;
            signatureTime=0;
            fromX=transform.position.x;
            fromY=transform.position.y;
            toX=Mathf.Clamp(aim.x,left,right);
            direction=aim.x<fromX?-1f:1f;
            empowered=SecondPhase;
            if(chapter==1)
                Mark(toX,2.2f,1.45f,.96f,.25f,"ice-shatter");
            if(chapter==5)
            {
                toX=Mathf.Clamp(aim.x-direction*3.8f,left,right);
                SpellEffect.Play("blink-out",Center,2f,.32f);
                SpellEffect.Play("blink-in",new Vector3(toX,origin.y+1,0),2f,.56f);
            }
        }

        void Mark(float x,float width,float height,float delay,float active,string fx)
        {
            BossStrikeZone.Mark(this,Mathf.Clamp(x,left,right),origin.y,width,height,delay,active,fx,chapter>=3?2:1);
        }

        void SignatureUpdate(GameSession session)
        {
            signatureTime+=Time.deltaTime;
            var hero=session.player.transform.position;
            const float interval=.4f;
            switch(chapter)
            {
                case 0: // Grow new roots at successive, separately warned positions.
                    if(beat<(empowered?3:2)&&signatureTime>=beat*.53f)
                    {
                        Mark(hero.x,1.4f,1.45f,.65f,.26f,"root-snare");
                        strikeUntil=Time.time+.20f;beat++;
                    }
                    break;
                case 1: // Climb a silk strand, cross overhead, then drop onto the locked mark.
                    float rise=Mathf.Clamp01(signatureTime/.38f);
                    float fall=Mathf.Clamp01((signatureTime-.62f)/.36f);
                    float x=Mathf.Lerp(fromX,toX,Mathf.Clamp01(signatureTime/.60f));
                    transform.position=new Vector3(x,Mathf.Lerp(fromY,origin.y,rise)+2.9f*rise*(1-fall),0);
                    if(beat==0&&signatureTime<.62f)
                        BattleStroke.Line(ink,new Color(.8f,.76f,1f),.035f,.04f,Center,Center+Vector2.up*2.7f);
                    if(beat==0&&signatureTime>=.98f)
                    {
                        beat++;
                        if(empowered){Mark(toX-1.9f,1.2f,1.35f,.52f,.25f,"ice-shatter");Mark(toX+1.9f,1.2f,1.35f,.52f,.25f,"ice-shatter");}
                    }
                    break;
                case 2: // Low bell waves actually travel across the floor; jump the crest.
                    if(beat<(empowered?2:1)&&signatureTime>=beat*.85f)
                    {
                        Vector2 point=new Vector2(fromX,origin.y+.48f);
                        SpellEffect.Play("thunderclap",point,2.3f,.42f);
                        foreach(float sign in new[]{-1f,1f})
                            SpiritBolt.Fire(ink,point,Vector2.right*sign*5.5f,1,false,new Color(1,.75f,.24f),1.8f,"ground-slam",1.2f,true,this);
                        strikeUntil=Time.time+.32f;beat++;
                    }
                    break;
                case 3: // Alternate hail lanes; the first pair intentionally leaves a central pocket.
                    if(beat==0)
                    {
                        Mark(toX-1.9f,1.5f,3.8f,.76f,.25f,"icicle-fall");
                        Mark(toX+1.9f,1.5f,3.8f,.76f,.25f,"icicle-fall");beat++;
                    }
                    else if(beat==1&&signatureTime>=.76f)
                    {
                        Mark(toX,1.6f,3.8f,empowered?.50f:.72f,.26f,"icicle-fall");beat++;
                        strikeUntil=Time.time+.28f;
                    }
                    break;
                case 4: // A line of lingering pools forces the player to change ground.
                    if(beat<(empowered?4:3)&&signatureTime>=beat*interval)
                    {
                        Mark(fromX+direction*(1.5f+beat*1.7f),1.6f,.85f,.55f,1.2f,"fire-ring");
                        strikeUntil=Time.time+.24f;beat++;
                    }
                    break;
                case 5: // Visible destination first, then relocate and seal the old position.
                    if(beat==0&&signatureTime>=.36f)
                    {
                        transform.position=new Vector3(toX,origin.y+.45f,0);
                        body.flipX=hero.x>toX;
                        Mark(fromX,1.8f,2f,.55f,.45f,"hex-sigil");beat++;
                    }
                    if(beat==1&&signatureTime>=.84f)
                    {
                        Mark(hero.x,1.55f,2f,.72f,.32f,"hex-sigil");
                        if(empowered)Mark(hero.x+direction*2.4f,1.4f,2f,.72f,.32f,"hex-sigil");
                        strikeUntil=Time.time+.28f;beat++;
                    }
                    break;
                default: // Two stepping cuts, each with its own tell, then a telegraphed finisher.
                    if(beat<3&&signatureTime>=beat*.70f)
                    {
                        var target=Mathf.Clamp(hero.x,left,right);
                        direction=hero.x<transform.position.x?-1:1;
                        body.flipX=direction>0;
                        toX=Mathf.Clamp(transform.position.x+direction*.92f,left,right);
                        Mark(beat==2?target:toX+direction*.65f,beat==2?(empowered?2.7f:2.15f):1.65f,
                            beat==2?2.4f:1.4f,beat==2?.75f:.40f,.24f,beat==2?"eclipse":"heavy-cleave");
                        strikeUntil=Time.time+.30f;beat++;
                    }
                    transform.position=new Vector3(Mathf.MoveTowards(transform.position.x,toX,Time.deltaTime*2.7f),origin.y,0);
                    break;
            }
            float length=chapter==1?1.45f:chapter==6?2.55f:chapter==4?2.35f:1.95f;
            if(signatureTime>=length){performing=false;rest=empowered?.85f:1.2f;}
        }
    }
}
