using UnityEngine;
using UnityEngine.InputSystem;
using EchoesOfTheForgotten.Player;
namespace EchoesOfTheForgotten.Gameplay
{
    // A room owns its progress. Stable keys survive respawns and scene changes.
    public sealed class ChapterRoomTrial : MonoBehaviour
    {
        public int stage,index;
        public Transform[] stations;
        public SpriteRenderer[] symbols;
        public Transform secret;
        public GameObject gate;
        public Transform snow;
        public SpriteRenderer water;
        public TextMesh caption,gateStatus;
        public AudioSource tideBell;
        public SpriteRenderer[] hammerZones;
        public MeshRenderer[] stationNumbers;
        public const float HammerHalfWidth=1.6f;
        const float ForgeCastRange=3f;
        const float PlayerFeetOffset=.85f;
        float countStartedAt=-1f,frozenTideLevel;
        bool tideWarned;
        const float CountingWindow=16f;
        int CountingSeconds => Mathf.Max(0,Mathf.CeilToInt(CountingWindow-clock+countStartedAt));
        public string CountdownHint => !solved && countStartedAt>=0
            ? $"Cột thứ 21 · {count}/3 · {CountingSeconds} giây" : "";
        float clock,hurtAt,frozenUntil;
        const float SnowStartDistance=5f, SnowInitialDelay=3f, SnowRetryDelay=1.5f;
        float snowStartX,snowDelay,snowEffectAt,snowHintAt;
        int count;
        readonly int[] rotations=new int[3];
        bool entered,solved,letter;
        string Key => "room_v3_"+stage+"_"+index;
        static readonly string[] Instructions={
            "F bật đèn · dừng ở ba đèn để nạp năng lượng",
            "Đạp ba dấu đếm từ trái sang phải · dấu cuối cần F + Q Ký ức",
            "Chuông báo triều · leo cao hoặc L đóng băng nước",
            "Phòng giữa có tuyết đuổi · giữ D, nhảy bằng W hoặc Space · U chắn đòn",
            "L làm nguội nhịp búa · I nhóm lò ở dấu cuối",
            "E xoay ba gương · Q Linh hồn ở phòng 2 · O nạp gương phòng 3",
            "Chọn đường thấp hoặc nhánh trên · dùng phép ở ba dấu để lấy lõi"
        };
        bool Near(Vector3 p,Transform t,float radius=1.7f) => Mathf.Abs(p.x-t.position.x)<radius && Mathf.Abs(p.y-t.position.y)<2.5f;
        bool Remembered(GameSession s,string key) => s.Data.CustomData.Get(key)=="1";
        void Update()
        {
            var s=GameSession.Instance;
            if(s==null||!s.Ready)return;
            if(!entered)
            {
                solved=Remembered(s,Key);
                letter=Remembered(s,Key+"_letter");
                if(solved)gate.SetActive(false);
            }
            if(s.Busy)
            {
                if(stage==1 && index==2 && countStartedAt>=0 && !solved)ResetCounting(s);
                clock=0;entered=false;count=0;
                if(snow!=null)snow.gameObject.SetActive(false);
            }
            if(!s.Playing)return;
            var p=s.player.transform.position;
            bool inside=p.x>=stations[0].position.x-4 && p.x<=gate.transform.position.x+2;
            if(!inside)
            {
                if(water!=null)water.enabled=false;
                if(snow!=null)snow.gameObject.SetActive(false);
                if(p.x<stations[0].position.x-4)
                {
                    if(stage==1 && index==2 && countStartedAt>=0 && !solved)ResetCounting(s);
                    clock=0;entered=false;
                }
                return;
            }
            if(!entered)
            {
                for(int i=0;i<3;i++)
                {
                    int.TryParse(s.Data.CustomData.Get(Key+"_angle_"+i),out rotations[i]);
                    symbols[i].transform.localRotation=Quaternion.Euler(0,0,rotations[i]*45);
                }
                if(stage==1 && index==2 && !solved)ResetCounting(s);
                count=0;
                tideWarned=false;
                while(count<3 && Remembered(s,Key+"_"+count))count++;
                for(int i=0;i<3;i++)if(Remembered(s,Key+"_"+i))symbols[i].color=new Color(.4f,1,.7f);
                snowStartX=p.x-SnowStartDistance;
                snowDelay=SnowInitialDelay;
                clock=0;
                entered=true;
                GameUI.Instance.Toast(caption.text+" · "+RoomInstructions());
            }
            clock+=Time.deltaTime;
            if(water!=null)water.enabled=!solved;
            if(!solved)UpdateTrial(s,p);
            if(!solved)
            {
                string status=GateStatus(s);
                if(gateStatus!=null)gateStatus.text=status;
                bool atGate=Near(p,gate.transform,2f);
                if((atGate || Near(p,stations[2])) && Keyboard.current!=null && Keyboard.current.eKey.wasPressedThisFrame)
                    GameUI.Instance.Toast(status.Replace("\n"," · "));
            }
            if(!letter && Near(p,secret,1.1f))
            {
                letter=true;
                s.Data.CustomData.Set(Key+"_letter","1");
                s.SaveProgress();
                GameUI.Instance.Toast("Mảnh thư · "+Letter(stage));
                secret.GetComponent<SpriteRenderer>().color=new Color(.4f,.7f,.7f,.3f);
            }
            if(solved && Near(p,stations[2]) && Keyboard.current!=null && Keyboard.current.eKey.wasPressedThisFrame)
            {
                // Return to the room's entrance after its trial has been solved.
                s.player.transform.position=stations[0].position+Vector3.up;
                s.player.ResetMotion();
                GameUI.Instance.Toast("Lối tắt đưa Lumi về đầu phòng.");
            }
        }
        void UpdateTrial(GameSession s,Vector3 p)
        {
            bool vision=s.Lantern.IsActive && s.Lantern.CurrentMode==LanternMode.MemoryVision;
            if(stage==0)
            {
                bool atLamp=false;
                for(int i=0;i<3;i++)
                {
                    bool hidden=index==2 && i==2 && !Remembered(s,Key+"_"+i);
                    symbols[i].enabled=!hidden || vision;
                    if(stationNumbers!=null && i<stationNumbers.Length && stationNumbers[i]!=null)
                        stationNumbers[i].enabled=symbols[i].enabled;
                    if(!Near(p,stations[i]) || hidden && !vision)continue;

                    atLamp=true;
                    if(index==0 && s.Lantern.IsActive)s.Lantern.FullRecharge();
                    else if(index>0)s.Lantern.AddEnergy(30f*Time.deltaTime);
                    if(s.Lantern.IsActive)Mark(s,i);
                }
                if(index>0 && !atLamp)s.Lantern.ConsumeEnergy((index==1?8f:10f)*Time.deltaTime);
                if(!s.Lantern.IsActive && !atLamp && Time.time>=hurtAt)
                {ApplyHazard(s,p+Vector3.left,"Bóng tối · bật đèn hoặc tới trạm nạp.");hurtAt=Time.time+1.5f;}
            }
            else if(stage==1)
            {
                if(countStartedAt>=0 && clock-countStartedAt>=CountingWindow)
                {
                    ResetCounting(s);
                    GameUI.Instance.Toast("Hết giờ. Quay lại dấu 1 để đếm lại.");
                }
                if(count<3 && Near(p,stations[count],.8f) && s.player.IsGrounded && (count<2 || vision))
                {
                    if(index==2 && count==0)countStartedAt=clock;
                    Mark(s,count);
                    count++;
                }
            }
            else if(stage==2)
            {
                float period=index==0?12f:index==1?10f:8f;
                float phase=(clock%period)/period;
                float high=index==0?.9f:index==1?1.15f:1.35f;
                float rise=(1f-Mathf.Cos(phase*Mathf.PI*2f))*.5f;
                bool frozen=Time.time<frozenUntil;
                float level=frozen?frozenTideLevel:stations[0].position.y+Mathf.Lerp(-1f,high,rise);
                // Sprite pivot is at its base, two units below the surface.
                water.transform.position=new Vector3(water.transform.position.x,level-2f,0);
                water.color=frozen?new Color(.65f,.95f,1f,.85f):new Color(.3f,.75f,1f,.55f);
                if(phase<.06f)tideWarned=false;
                if(!frozen && !tideWarned && phase>=.06f && phase<.35f)
                {
                    tideWarned=true;
                    if(tideBell!=null && tideBell.clip!=null)
                    {
                        tideBell.volume=.55f*ChapterBeats.Volume(step:true);
                        tideBell.Play();
                    }
                    GameUI.Instance.Toast("Triều sắp dâng · lên bệ cao hoặc dùng L.");
                }
                var bounds=water.bounds;
                if(p.x>=bounds.min.x && p.x<=bounds.max.x && p.y-PlayerFeetOffset<level && Time.time>=hurtAt)
                {ApplyHazard(s,p,"Triều dâng · lên bệ cao hoặc dùng L.");hurtAt=Time.time+1.5f;}
                if(Near(p,stations[2]))Complete(s);
            }
            else if(stage==3)
            {
                // Only the middle room is a chase. Damage follows its visible front.
                if(index!=1)
                {
                    if(Near(p,stations[2]))Complete(s);
                    return;
                }
                snow.gameObject.SetActive(true);
                float chaseTime=Mathf.Max(0,clock-snowDelay);
                const float accelerationTime=6f, startSpeed=3.2f, maxSpeed=5f;
                float acceleratingTime=Mathf.Min(chaseTime,accelerationTime);
                float acceleration=(maxSpeed-startSpeed)/accelerationTime;
                float front=snowStartX+startSpeed*acceleratingTime
                    +.5f*acceleration*acceleratingTime*acceleratingTime
                    +maxSpeed*Mathf.Max(0,chaseTime-accelerationTime);
                snow.position=new Vector3(front,snow.position.y,0);
                if(clock>=snowDelay && Time.time>=snowEffectAt)
                {
                    snowEffectAt=Time.time+.35f;
                    SpellEffect.Play("snowflake-burst",new Vector3(front,p.y+.7f,0),2f,.5f);
                }
                float distance=p.x-front;
                if(distance>=0 && distance<6 && Time.time>=snowHintAt)
                {
                    snowHintAt=Time.time+4;
                    GameUI.Instance.Toast("Tuyết sát phía sau! Chạy và nhảy tiếp · U chắn đòn.");
                }
                if(Mathf.Abs(distance)<.9f && p.y>=snow.position.y-1 &&
                    p.y<=snow.position.y+12 && Time.time>=hurtAt)
                {
                    if(s.Combat.GuardLeft<=0)ApplyHazard(s,snow.position,"Tuyết đuổi · chạy tiếp hoặc dùng U.");
                    hurtAt=Time.time+2;
                    snowStartX=p.x-SnowStartDistance;
                    snowDelay=SnowRetryDelay;
                    clock=0;
                    snow.position=new Vector3(snowStartX,snow.position.y,0);
                }
                if(Near(p,stations[2]))Complete(s);
            }
            else if(stage==4)
            {
                float beat=index==0?.85f:60f/92f;
                bool cooled=Time.time<frozenUntil;
                for(int i=0;i<3;i++)
                {
                    float tick=(clock+i*beat)%(beat*4);
                    bool active=index!=0 || i==2;
                    bool burst=active && tick>=beat*3 && !cooled;
                    bool warn=active && tick>=beat*2 && !cooled;
                    Color color=cooled?Color.cyan:burst?new Color(1,.3f,.1f):new Color(1,.65f,.1f);
                    symbols[i].color=cooled || warn?color:Color.white;
                    if(hammerZones!=null && i<hammerZones.Length)
                    {
                        hammerZones[i].enabled=active && (cooled || warn);
                        hammerZones[i].color=color;
                    }
                    if(burst && Near(p,stations[i],HammerHalfWidth) &&
                        p.y<stations[i].position.y+1.5f && Time.time>=hurtAt)
                    {ApplyHazard(s,stations[i].position,"Nhịp búa · nhảy qua hoặc dùng L.");hurtAt=Time.time+1f;}
                }
            }
            else if(stage==5)
            {
                var k=Keyboard.current;
                for(int i=0;i<3;i++)
                    if(Near(p,stations[i]) && k!=null && k.eKey.wasPressedThisFrame &&
                        (index!=1 || s.Lantern.IsActive && s.Lantern.CurrentMode==LanternMode.SpiritSight))
                    {
                        rotations[i]=(rotations[i]+1)%4;
                        symbols[i].transform.localRotation=Quaternion.Euler(0,0,rotations[i]*45);
                        s.Data.CustomData.Set(Key+"_angle_"+i,rotations[i].ToString());
                        s.Data.CustomData.Set(Key+"_"+i,rotations[i]==i+1?"1":"");
                        symbols[i].color=rotations[i]==i+1?Color.cyan:Color.white;
                        GameUI.Instance.Toast("Gương "+(i+1)+" · "+rotations[i]*45+"° / "+(i+1)*45+"°");
                        SpellEffect.Play("rune-circle",stations[i].position,2,.6f);
                    }
                if(index<2 && AllMarked(s))Complete(s);
            }
            if(stage==0 && AllMarked(s) || stage==1 && count==3)Complete(s);
        }
        string RoomInstructions()
        {
            if(stage==0 && index==1)return "Đèn hao nhanh trong bóng tối · ghé cả ba trạm để nạp";
            if(stage==0 && index==2)return "Ghé ba đèn · F bật đèn và Q chọn Ký ức để thấy đèn cuối";
            if(stage==4 && index==2)return "L làm nguội nhịp búa · đến sát dấu cuối rồi dùng I";
            if(stage==1 && index==2)return "Đạp đủ ba dấu trong 16 giây · dấu cuối cần Ký ức";
            return Instructions[stage];
        }

        string GateStatus(GameSession s)
        {
            string instruction=RoomInstructions();
            if(stage==4)return "Cổng khóa\n"+(index==2?"L làm nguội · ":"")+"Đến gần dấu cuối rồi dùng I";
            if(stage==6)
            {
                string key=index==0?"K":index==1?"L":"O";
                instruction="Dùng "+key+" tại từng dấu";
            }
            if(stage>=2 && stage<=3)return "Cổng khóa\nTiến đến dấu cuối";
            int marked=0;
            for(int i=0;i<3;i++)if(Remembered(s,Key+"_"+i))marked++;
            if(stage==5 && index==2 && marked==3)instruction="Dùng O để nạp gương";
            string timer=countStartedAt>=0 && stage==1 && index==2
                ? " · "+CountingSeconds+" giây" : "";
            return "Cổng khóa · "+marked+"/3"+timer+"\n"+instruction;
        }

        void ResetCounting(GameSession s)
        {
            countStartedAt=-1;
            count=0;
            for(int i=0;i<3;i++)
            {
                s.Data.CustomData.Set(Key+"_"+i,"0");
                symbols[i].color=Color.white;
            }
        }

        bool AllMarked(GameSession s)
        {
            for(int i=0;i<3;i++)if(!Remembered(s,Key+"_"+i))return false;
            return true;
        }
        void Mark(GameSession s,int i)
        {
            s.Data.CustomData.Set(Key+"_"+i,"1");
            symbols[i].color=new Color(.4f,1,.7f);
        }
        public void Cast(GameSession s,int spell,Vector3 p)
        {
            if(solved || !entered || p.x<stations[0].position.x-4 || p.x>gate.transform.position.x)return;
            if(stage==2 && spell==2)
            {
                if(Time.time>=frozenUntil)
                {
                    float surface=water.transform.position.y+2f;
                    frozenTideLevel=surface-3f;
                    SpellEffect.Play("snowflake-burst",new Vector3(p.x,surface,0),3f,.6f);
                }
                frozenUntil=Time.time+5;
                GameUI.Instance.Toast("Mặt triều đóng băng trong 5 giây.");
            }
            if(stage==4)
            {
                if(spell==2)frozenUntil=Time.time+6;
                if(spell==4 && Near(p,stations[2],ForgeCastRange))Complete(s);
            }
            if(stage==5 && index==2 && spell==5 && AllMarked(s))Complete(s);
            if(stage==6)
            {
                int required=index==0?1:index==1?2:5;
                if(spell!=required)return;
                for(int i=0;i<3;i++)if(Near(p,stations[i],4))Mark(s,i);
                if(AllMarked(s))Complete(s);
            }
        }
        void ApplyHazard(GameSession s,Vector3 source,string hint)
        {
            int hp=s.Health.CurrentHP;
            s.Combat.Receive(1,source);
            if(s.Health.CurrentHP<hp)GameUI.Instance.Toast(hint);
        }

        void Complete(GameSession s)
        {
            solved=true;gate.SetActive(false);
            if(hammerZones!=null)
                foreach(var zone in hammerZones)zone.enabled=false;
            if(snow!=null)snow.gameObject.SetActive(false);
            if(water!=null)water.enabled=false;
            s.Data.CustomData.Set(Key,"1");
            s.SaveProgress();
            caption.text+=" · Đã mở";
            GameUI.Instance.Toast("Đã vượt thử thách · E tại dấu cuối để quay về đầu phòng.");
        }
        static string Letter(int n)
        {
            string[] lines={"Đừng để ngọn đèn cuối cùng ngủ quên.","Họ đã đếm thiếu một người. Em vẫn ở đây.",
                "Chuyến đò này từng chở tiếng cười.","Lá thư chưa đến tay vẫn nhớ đường về.",
                "Có những vết nứt giữ được hơi ấm.","Trang trắng cũng có thể giữ một cái tên.",
                "Anh đã nhớ. Bây giờ hãy mang ánh sáng về nhà."};
            return lines[n];
        }
    }
}
