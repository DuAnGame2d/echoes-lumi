using UnityEngine;
using EchoesOfTheForgotten.Core;
namespace EchoesOfTheForgotten.Gameplay
{
    public sealed partial class CampaignFoe : MonoBehaviour
    {
        public const int RegularFrameCount=18;
        float defeatTime;
        bool HasRegularFrames => !Boss && poses!=null && poses.Length==RegularFrameCount;
        public int slot,chapter;
        public MemoryPickup drop;
        public SpriteRenderer body;
        public Material ink;
        public float left,right;
        public bool Boss=>slot==2;
        static readonly string[] SpeciesNames={"Sói Rêu","Đom Đóm Ma","Nhện Con Tím","Sâu Pha Lê","Lính Gác Đồng","Chuông Nhỏ Biết Đi","Sói Tuyết","Cú Con Băng","Golem Than Cháy","Thằn Lằn Dung Nham","Sách Cắn","Bóng Chữ","Lính Bóng Tối","Dơi Máu"};
        public static bool IsShooter(int slot)=>slot==1||(slot>=3&&slot%2==0);
        public static string Species(int stage,int slot)=>SpeciesNames[stage*2+(IsShooter(slot)?1:0)];
        public int MaxHP=>Boss?18+chapter*13:6+chapter*3+(IsShooter(slot)?2:0);
        public int HP{get;private set;}
        public float HitRadius=>Boss?.8f:.48f;
        public Vector2 Center=>(Vector2)transform.position+Vector2.up*(Boss?1.05f:.55f);
        public bool Fightable=>gameObject.activeInHierarchy&&HP>0&&(!Boss||(GameSession.Instance.BossAwake && (practice || introSeen || GameSession.Instance.Playing)));
        public bool Warning=>windup>0;
        public string Flag=>Chapters.Kill(chapter,slot);
        bool introSeen;
        EchoesOfTheForgotten.Data.DialogueData greeting;
        string GreetingId => "boss_greeting_" + chapter;
        static readonly string[] Greetings = {
            "Ngươi mang đèn của Aren. Vậy hãy soi xuống rễ cây, xem còn nhớ dấu chân ai.",
            "Bước khẽ thôi. Trong từng sợi tơ có một tiếng nói ta chưa nghe hết.",
            "Chuyến đò cuối đã rời bến lâu rồi. Sao đêm nào ta cũng nghe có người gọi đò?",
            "Ta nhặt được một lá thư trong tuyết. Mùa xuân nào người nhận mới về?",
            "Đưa tay lại gần lửa đi. Tro còn ấm ở chỗ người thợ cuối cùng từng ngồi.",
            "Ta chừa một trang trắng cho người trở về. Ngươi định viết tên ai?",
            "Ta đã quên tên mình. Nhưng khi ngươi gọi Liên, bàn tay cầm kiếm này vẫn run."
        };

        void OnDestroy()
        {
            if (greeting != null) Destroy(greeting);
        }
        Vector3 origin;
        float rest,windup,flash,patrolTime;
        int turn;
        bool practice;
        float dashRemaining, dashLength, dashEnd, dashStart, dashStartY;
        bool dashHit;
        // Keep the danger lines visible under the art. Each boss uses its own tell and impact.
        static readonly string[] ChargeFX={"rune-circle","hex-sigil","rune-circle","snowflake-burst","spirit-flame","hex-sigil","magic-circle-cast"};
        static readonly string[] ReleaseFX={"claw-swipe","ice-shatter","ground-slam","snowflake-burst","flame-pillar","hex-sigil","dark-explosion"};
        static readonly string[] MissileFX={"arcane-orb","ice-crystal","ball-lightning","ice-crystal","spirit-flame","void-orb","void-orb"};
        static readonly float[] WalkSpeed={2.65f,2.85f,.95f,2.15f,1.6f,1.75f,2.3f};
        public void BeginPractice() {practice=true;gameObject.SetActive(true);ResetEncounter();}
        Vector2 aim;
        void Awake(){origin=transform.position;HP=MaxHP;}
        public void ResetEncounter()
        {
            if(!gameObject.activeSelf)return;
            HP=MaxHP;transform.position=origin;windup=0;rest=.6f;turn=0;
            EncounterVersion++;performing=false;strikeUntil=0;flash=0;
            dashRemaining=0;patrolTime=0;defeatTime=0;
            if(body!=null)body.transform.localRotation=Quaternion.identity;
        }
        public void Restore(GameSession session)
        {
            introSeen=session.Data.CustomData.Get("dialogue:"+GreetingId)=="1";
            bool dead=session.Data.CustomData.Get(Flag)=="1";
            gameObject.SetActive(!dead);
            if(!dead)ResetEncounter();
        }
        bool shotGreeting;
        void Update()
        {
            var s=GameSession.Instance;if(s==null||!s.Playing)return;
            if(HP==0 && HasRegularFrames)
            {
                defeatTime+=Time.deltaTime;
                if(defeatTime>=1.12f)gameObject.SetActive(false);
                return;
            }
            if (Boss && !practice && !introSeen && s.BossAwake && HP > 0)
            {
                Vector2 distance = (Vector2)s.player.transform.position - Center;
                if ((shotGreeting || (Mathf.Abs(distance.x) <= 8f && Mathf.Abs(distance.y) <= 4f)) &&
                    DialogueRunner.Instance != null && !DialogueRunner.Instance.Active)
                {
                    introSeen = true;
                    body.flipX = distance.x > 0;
                    body.color = Color.white;
                    rest = 1f;
                    if (greeting == null)
                        greeting = EchoesOfTheForgotten.Data.DialogueData.CreateBossGreeting(
                            GreetingId, s.Story.Boss, Greetings[chapter]);
                    s.Data.CustomData.Set("dialogue:"+GreetingId, "1");
                    DialogueRunner.Instance.Begin(greeting);
                }
                return;
            }
            if(!Fightable){body.color=new Color(.44f,.48f,.62f);return;}
            Vector2 hero=s.player.transform.position,here=Center;
            float dx=hero.x-here.x;
            if(!performing && windup<=0 && dashRemaining<=0 && (Boss || Time.time>=strikeUntil))
                body.flipX=HasRegularFrames?dx<0:dx>0;
            body.color=Time.time<flash?new Color(1,.35f,.3f):windup>0?new Color(1,.58f,.27f):Color.white;
            if(performing){SignatureUpdate(s);return;}
            if(dashRemaining>0){AdvanceDash(s);return;}
            if(windup>0){windup-=Time.deltaTime;if(windup<=0){Strike(s);turn++;rest=Boss?1.25f:1.0f;}return;}
            rest-=Time.deltaTime;patrolTime+=Time.deltaTime;
            int style=Pattern();
            float reach=style==0?1.75f:style==1?4.2f:7.2f;
            if(Boss && rest<-.85f && Mathf.Abs(dx)>reach && Mathf.Abs(dx)<8.5f)
            {style=5;reach=8.5f;}
            if(Mathf.Abs(dx)<=reach && Mathf.Abs(hero.y-here.y)<4 && rest<=0)
            {
                committedPattern=style;aim=hero;windup=style==5?.85f:Boss?.70f:.50f;
                if(Boss)
                {
                    var tell=style==3?new Vector3(aim.x,origin.y+.35f,0):transform.position+Vector3.up*.75f;
                    SpellEffect.Play(ChargeFX[chapter],tell,style==3?2.1f:1.55f,windup);
                }
                if(style==3)BattleStroke.Ring(ink,new Vector3(aim.x,origin.y+.12f,0),1.05f,Color.red,windup);
                return;
            }
            MoveBetweenAttacks(hero,dx,style);
        }

        void MoveBetweenAttacks(Vector2 hero,float dx,int style)
        {
            float target=Mathf.Abs(dx)<8?hero.x:origin.x+Mathf.Sin(patrolTime)*1.1f;
            float y=origin.y, speed=1.8f, tilt=0;
            if(!Boss){
                if(IsShooter(slot) && Mathf.Abs(dx)<8)target=hero.x-Mathf.Sign(dx)*4f;
                bool flying=IsShooter(slot)&&(chapter==0||chapter==3||chapter==5||chapter==6);
                y+=flying?.28f+.13f*Mathf.Sin(patrolTime*4):Mathf.Abs(Mathf.Sin(patrolTime*6))*.055f;
                body.transform.localRotation=Quaternion.Euler(0,0,Mathf.Sin(patrolTime*6)*3);
            }
            if(Boss)
            {
                speed=WalkSpeed[chapter];
                float facing=Mathf.Sign(dx);
                switch(chapter)
                {
                    case 0: // Wolf: short bounding steps into pouncing range.
                        target-=facing*.8f;
                        y+=Mathf.Abs(Mathf.Sin(patrolTime*7f))*.17f;
                        break;
                    case 1: // Spider: skitter away to fire, close in to pounce.
                        target-=facing*(style==2?4.1f:1.4f);
                        speed*=.8f+.5f*Mathf.Abs(Mathf.Sin(patrolTime*8f));
                        tilt=Mathf.Sin(patrolTime*12f)*3;
                        break;
                    case 2: // Bell guardian: deliberate, weighted steps.
                        speed*=.55f+.65f*Mathf.Abs(Mathf.Sin(patrolTime*4));
                        tilt=Mathf.Sin(patrolTime*4)*3;
                        break;
                    case 3: // Owl: maintain distance while weaving above the arena.
                        target-=facing*(style==4?4.2f:2f);
                        y+=.85f+.42f*Mathf.Sin(patrolTime*2.8f);
                        tilt=Mathf.Sin(patrolTime*2.8f)*6;
                        break;
                    case 4: // Salamander: stalk in bursts before its ground attacks.
                        speed*=.7f+.65f*Mathf.Abs(Mathf.Sin(patrolTime*3.5f));
                        tilt=Mathf.Sin(patrolTime*5f)*3;
                        break;
                    case 5: // Queen: glide across the gallery while keeping casting range.
                        target=hero.x-facing*4f+1.4f*Mathf.Sin(patrolTime*1.8f);
                        y+=.36f+.24f*Mathf.Sin(patrolTime*2f);
                        break;
                    case 6: // Knight: draw back after ranged attacks, then close for a charge.
                        target-=facing*(style==0||style==1?1.15f:3.7f);
                        tilt=facing*Mathf.Sin(patrolTime*5)*2.5f;
                        break;
                }
                body.transform.localRotation=Quaternion.Euler(0,0,tilt);
            }
            float x=Mathf.MoveTowards(transform.position.x,Mathf.Clamp(target,left,right),Time.deltaTime*speed);
            transform.position=new Vector3(x,Mathf.MoveTowards(transform.position.y,y,Time.deltaTime*4),0);
        }

        void AdvanceDash(GameSession session)
        {
            float previousX=transform.position.x;
            dashRemaining=Mathf.Max(0,dashRemaining-Time.deltaTime);
            float t=1-dashRemaining/dashLength;
            float height=chapter==0?1.05f:chapter==1?.62f:chapter==3?.8f:.15f;
            float x=Mathf.Lerp(dashStart,dashEnd,t);
            float y=Mathf.Lerp(dashStartY,origin.y,t)+4*t*(1-t)*height;
            transform.position=new Vector3(x,y,0);
            Vector2 hero=session.player.transform.position;
            if(!dashHit && hero.x>=Mathf.Min(previousX,x)-.55f && hero.x<=Mathf.Max(previousX,x)+.55f &&
               Mathf.Abs(hero.y-Center.y)<.95f)
            {
                dashHit=true;
                session.Combat.Receive(chapter>=3?2:1,Center);
            }
            if(dashRemaining<=0)
                SpellEffect.Play(ReleaseFX[chapter],transform.position+Vector3.up*.4f,1.6f,.32f);
        }
        // 0 claw, 1 lunge, 2 aimed projectile, 3 marked ground, 4 fan.
        int Pattern()
        {
            if(!Boss)return IsShooter(slot)?2:0;
            var sequence=SecondPhase?Finale[chapter]:Opening[chapter];
            return sequence[turn%sequence.Length];
        }
        void Strike(GameSession s)
        {
            int pattern=committedPattern;
            strikeUntil=Time.time+.30f;
            if(pattern==5){StartSignature(s);return;}
            Vector2 here=Center,hero=s.player.transform.position;
            int damage=Boss&&chapter>=3?2:1;
            if(pattern==0)
            {
                SpellEffect.Play(Boss?ReleaseFX[chapter]:"claw-swipe",here+Vector2.right*Mathf.Sign(aim.x-here.x)*.6f,1.9f,.32f,null,false,aim.x<here.x);
                if(Vector2.Distance(hero,here)<1.8f)s.Combat.Receive(damage,here);
            }
            else if(pattern==1)
            {
                dashStart=transform.position.x;
                dashStartY=transform.position.y;
                dashEnd=Mathf.Clamp(aim.x,left,right);
                dashLength=chapter==6?.24f:.40f;
                dashRemaining=dashLength;
                dashHit=false;
            }
            else if(pattern==3)
            {
                Vector3 p=new Vector3(aim.x,origin.y,0);
                SpellEffect.Play(ReleaseFX[chapter],p+Vector3.up*.85f,2.1f,.5f);
                if(Mathf.Abs(hero.x-aim.x)<1.05f && hero.y<origin.y+1.9f)s.Combat.Receive(damage,p);
            }
            else
            {
                Vector2 direction=(aim-here).normalized;
                if(direction.sqrMagnitude<.01f)direction=Vector2.left;
                int spread=pattern==4?1:0;
                for(int i=-spread;i<=spread;i++)
                {Vector2 d=Quaternion.Euler(0,0,i*17)*direction;SpiritBolt.Fire(ink,here,d*(4.4f+chapter*.18f),damage,false,new Color(1,.34f,.52f),2.0f,MissileFX[chapter],Boss?.9f:.52f,true,this);}
            }
        }
        public void Hit(int amount)
        {
            var s=GameSession.Instance;if(s==null||!s.Playing||!Fightable)return;
            if(Boss && !practice && !introSeen){shotGreeting=true;return;}
            HP=Mathf.Max(0,HP-amount);flash=Time.time+.12f;
            HitFeel.Pulse(HP==0?.12f:.048f,HP==0?.20f:.11f,HP==0?(Boss?.10f:.065f):.03f);
            s.Combat.Sound("Impact");
            if(HP>0)return;
            if(practice)
            {
                gameObject.SetActive(false);
                GameUI.Instance.Toast("Đấu tập hoàn tất. Cánh cổng vẫn mở.");
                return;
            }
            if(Boss)s.Combat.Sound("Victory");
            if(drop!=null)drop.ReleaseAt(new Vector3(transform.position.x,origin.y+.35f,0));
            s.RecordKill(this);
            if(HasRegularFrames)
            {
                defeatTime=0;
                body.color=Color.white;
                body.transform.localRotation=Quaternion.identity;
                body.sprite=poses[8];
            }
            else gameObject.SetActive(false);
        }
    }
}
