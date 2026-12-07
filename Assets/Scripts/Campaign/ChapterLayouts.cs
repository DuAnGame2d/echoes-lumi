using System;

namespace EchoesOfTheForgotten.Gameplay
{
    public enum SurfaceKind { Solid, Memory, Spirit, Drifting }

    // Coordinates describe the TOP of each solid platform, not the sprite centre.
    // Kept independent of Unity so the same authored geometry can be checked offline.
    public sealed class LayoutSurface
    {
        public readonly string Id;
        public readonly float Left, Right, Top;
        public readonly SurfaceKind Kind;
        public float Center => (Left + Right) * .5f;
        public float Width => Right - Left;
        public LayoutSurface(string id, float left, float right, float top, SurfaceKind kind = SurfaceKind.Solid)
        { Id=id; Left=left; Right=right; Top=top; Kind=kind; }
    }
    public sealed class LayoutAnchor
    {
        public readonly string Surface;
        public readonly float X;
        public LayoutAnchor(string surface, float x) { Surface=surface; X=x; }
    }
    public sealed class LayoutCheckpoint
    {
        public readonly string Suffix;
        public readonly LayoutAnchor At;
        public LayoutCheckpoint(string suffix,string surface,float x)
        { Suffix=suffix; At=new LayoutAnchor(surface,x); }
    }
    public sealed class LayoutEncounter
    {
        public readonly LayoutAnchor At;
        public readonly float Left, Right;
        public LayoutEncounter(string surface,float x,float left,float right)
        { At=new LayoutAnchor(surface,x); Left=left; Right=right; }
    }
    public sealed class LayoutHazard
    {
        public const float RoomHitHalfWidth=.7f;
        public readonly LayoutAnchor At;
        public readonly float Phase;
        public LayoutHazard(string surface,float x,float phase)
        { At=new LayoutAnchor(surface,x); Phase=phase; }
    }
    public sealed class ChapterLayout
    {
        public readonly string Name, Hint;
        public readonly LayoutSurface[] Surfaces;
        public readonly LayoutCheckpoint[] Checkpoints;
        public readonly LayoutEncounter[] Encounters;
        public readonly LayoutHazard[] Hazards;
        public readonly LayoutAnchor Exit;
        public readonly float MinX, MaxX, MinY, MaxY;
        public ChapterLayout(string name,string hint,float maxX,float minY,float maxY,
            LayoutSurface[] surfaces,LayoutCheckpoint[] checkpoints,LayoutEncounter[] encounters,
            LayoutAnchor exit,params LayoutHazard[] hazards)
        {
            Name=name;Hint=hint;MinX=-10;MaxX=maxX;MinY=minY;MaxY=maxY;
            Surfaces=surfaces;Checkpoints=checkpoints;Encounters=encounters;Exit=exit;Hazards=hazards;
        }
        public LayoutSurface Surface(string id)
        {
            var found=Array.Find(Surfaces,s=>s.Id==id);
            if(found==null)throw new ArgumentException("Unknown platform: "+id);
            return found;
        }
    }
    public static class ChapterLayouts
    {
        public static LayoutSurface HarborShore => S("harbor_shore",All[2].Surface("roof_a").Left-2.2f,All[2].Surface("roof_a").Left+1.4f,All[2].Surface("roof_a").Top-3.65f);
        public static LayoutSurface HarborBoat => S("harbor_boat",HarborShore.Right+5.35f,HarborShore.Right+8.75f,HarborShore.Top);
        public static LayoutSurface HarborIce => S("harbor_ice",HarborShore.Right-.15f,HarborBoat.Left+.15f,HarborShore.Top);
        public const string Revision="chapter-rooms-5";
        static LayoutSurface S(string id,float a,float b,float y,SurfaceKind kind=SurfaceKind.Solid)
            =>new LayoutSurface(id,a,b,y,kind);
        static LayoutCheckpoint C(string id,string surface,float x)=>new LayoutCheckpoint(id,surface,x);
        static LayoutEncounter F(string surface,float x,float left,float right)=>new LayoutEncounter(surface,x,left,right);
        static LayoutAnchor A(string surface,float x)=>new LayoutAnchor(surface,x);
        static LayoutHazard H(string surface,float x,float phase)=>new LayoutHazard(surface,x,phase);

        public static readonly ChapterLayout[] All = {
            new ChapterLayout("Lối mòn và tán cây",
                "Lối thấp đi qua hai quái giữ ấn. Các bệ trên tán cây là nhánh phụ, có thể quay xuống lối mòn.",
                60,0,5.1f,
                new[]{S("entry",-10,5,0),S("brook",7,10,.25f),S("grove",12,25,0),
                    S("root",26.5f,30,.6f),S("rest",31.5f,37,.2f),S("arena",38.5f,60,.2f),
                    S("branch_step",10.6f,11.8f,1.9f),S("branch_a",14,17,3.5f),
                    S("branch_b",19,22,5.1f),S("branch_c",23,26,4.6f)},
                new[]{C("entry","entry",-5),C("grove","grove",13),C("arena","arena",40)},
                new[]{F("entry",2,-.5f,4),F("grove",21,17,24),F("arena",49,44,54)},A("arena",57)),

            new ChapterLayout("Mỏ sâu và cầu ký ức",
                "Theo các bậc đá xuống đáy mỏ. Trước hai bóng cầu, bật đèn và nhấn Q chọn Ký ức; cầu đã hiện sẽ giữ nguyên.",
                58,-3.4f,2.7f,
                new[]{S("entry",-10,3,0),S("slope_a",4.5f,8,-1.4f),S("mine",9.5f,20,-2.8f),
                    S("rise",21.2f,24,-1.2f),S("rest",25,29,.4f),
                    S("echo_a",30.5f,33,.4f,SurfaceKind.Memory),S("echo_b",34.5f,37,-.9f,SurfaceKind.Memory),
                    S("descent",38.2f,41,-2.2f),S("den",42.2f,58,-3.4f)},
                new[]{C("entry","entry",-5),C("mine","mine",10.7f),C("bridge","rest",26.2f),C("arena","den",43.4f)},
                new[]{F("mine",17,13,19),F("rest",28,27,28.4f),F("den",50,46,53.5f)},A("den",55.8f)),

            new ChapterLayout("Đường mái nhà đứt đoạn",
                "Nhảy qua các mái nhà. Bệ đá trôi có thể giúp lấy đà; các mái cố định vẫn nối được với nhau bằng W.",
                74,0,4.8f,
                new[]{S("entry",-10,2,0),S("step",3.4f,6,1.4f),S("roof_a",7.4f,17,2.8f),
                    S("roof_b",19,23,1.4f),S("roof_c",25,29,3),S("roof_d",31,42,1.5f),
                    S("roof_e",44,48,3.1f),S("roof_f",50,54,1.5f),S("square",56,74,.1f),
                    S("ferry_a",23.4f,24.6f,0,SurfaceKind.Drifting),S("ferry_b",48.4f,49.6f,.1f,SurfaceKind.Drifting)},
                new[]{C("entry","entry",-5),C("roofs","roof_d",32.2f),C("arena","square",57.5f)},
                new[]{F("roof_a",13,10,16),F("roof_d",38,35,41),F("square",65,61,69)},A("square",71.5f),
                H("roof_b",21,.3f),H("roof_e",46,1.6f)),

            new ChapterLayout("Đường lên đỉnh đèo",
                "Leo từng bậc tuyết đến đỉnh. Giữ W hoặc Space để nhảy đủ cao; cột đèn ở sườn núi là điểm nghỉ trước chặng cuối.",
                68,0,11.2f,
                new[]{S("entry",-10,2,0),S("climb_a",3.3f,6,1.6f),S("climb_b",7.3f,10,3.2f),
                    S("lower_camp",11.3f,21,4.8f),S("climb_c",22.3f,25,6.4f),S("climb_d",26.3f,29,8),
                    S("upper_camp",30.3f,41,9.6f),S("saddle",42.5f,47,8.2f),
                    S("last_step",48.3f,51,9.7f),S("summit",52.3f,68,11.2f)},
                new[]{C("entry","entry",-5),C("slope","lower_camp",12.5f),C("ridge","upper_camp",31.5f),C("arena","summit",53.5f)},
                new[]{F("lower_camp",17,14.5f,20),F("upper_camp",37,34,40),F("summit",60.5f,56,63.5f)},A("summit",65.8f),
                H("saddle",45,.7f)),

            new ChapterLayout("Lòng chảo lò rèn",
                "Đi xuống lòng chảo rồi leo về lò chính. Vệt vàng báo trước lửa đỏ; bệ cao ở giữa giúp tránh vùng nóng.",
                72,-3.2f,3.2f,
                new[]{S("entry",-10,4,0),S("rim",5.5f,15,1.6f),S("down_a",16.3f,19,0),
                    S("down_b",20.3f,23,-1.6f),S("basin",24.3f,37,-3.2f),
                    S("up_a",38.3f,41,-1.6f),S("up_b",42.3f,45,0),S("anvil",46.3f,51,1.6f),
                    S("furnace",52.5f,72,3.2f),S("vent_a",26,29,-.6f),S("vent_b",32,35,-.6f)},
                new[]{C("entry","entry",-5),C("basin","basin",25.5f),C("arena","furnace",54)},
                new[]{F("rim",11,8,14),F("basin",34.5f,32.5f,36),F("furnace",63,58,67)},A("furnace",69.7f),
                H("down_a",17.5f,.1f),H("basin",30.5f,1.6f),H("anvil",48.5f,.8f)),

            new ChapterLayout("Thư viện ba tầng vòng ngược",
                "Đi sang phải ở tầng thấp, vòng sang trái ở tầng giữa rồi lên cầu Linh hồn bên trái. Tầng trên dẫn sang phải tới nữ vương.",
                56,0,10.8f,
                new[]{S("entry",-10,16,0),S("stair_r1",17.4f,20.4f,1.8f),S("stair_r2",21.8f,24.8f,3.6f),
                    S("stair_r3",17.4f,19,5.4f),
                    S("middle",-2,16,5.4f),S("stair_l1",-6.5f,-3.5f,7.2f,SurfaceKind.Spirit),
                    S("stair_l2",-9.5f,-7.8f,9),S("stair_l3",-5.2f,-3.5f,10.8f),
                    S("upper",-2,16,10.8f),
                    S("book_a",17.5f,20.5f,9.4f),S("book_b",22,25,10.8f),
                    S("gallery",26.5f,32,9.4f),S("throne",33.5f,56,10.8f)},
                new[]{C("entry","entry",-5),C("reading","middle",15),C("archive","upper",-.5f),C("arena","throne",35)},
                new[]{F("entry",10,7,14),F("middle",4,1,7),F("throne",46,40,50.5f)},A("throne",53.5f),
                H("gallery",29,1.3f)),

            new ChapterLayout("Ba lớp thành Nhật Thực",
                "Vượt cổng ngoài, xuống hào rồi leo thành trong. Hai cột đèn chia chặng đường đến sân quyết đấu trên cao.",
                86,-1.4f,6.4f,
                new[]{S("entry",-10,2,0),S("outer_step",3.3f,6,1.6f),S("outer",7.3f,18,3.2f),
                    S("moat_step",19.3f,22,1.6f),S("moat",23.3f,27,0),S("trench",28.3f,32,-1.4f),
                    S("inner_step",33.3f,36,.2f),S("inner",37.3f,49,1.8f),
                    S("tower_a",50.3f,53,3.4f),S("tower_b",54.3f,57,5),S("landing",58.3f,62,3.4f),
                    S("last",63.3f,66,4.9f),S("citadel",67.3f,86,6.4f),
                    S("watch",40,43,4.5f),S("watch_top",44.5f,47.5f,6.1f)},
                new[]{C("entry","entry",-5),C("moat","moat",24.5f),C("inner","inner",38.6f),C("arena","citadel",68.8f)},
                new[]{F("outer",13,10,17),F("inner",45,42,48),F("citadel",77,72,81)},A("citadel",83.5f),
                H("trench",30,.2f),H("landing",60,1.8f))
        };
        // Reward slots remain 0/1/2. Extra patrol IDs are appended for old saves.
        static ChapterLayouts()
        {
            string[][] names={
                new[]{"Đảo đèn","Tán cây","Rễ sâu"},
                new[]{"Phòng đếm","Xe goòng","Cột thứ 21"},
                new[]{"Bến triều","Mái chuông","Kênh khuất"},
                new[]{"Sườn trắng","Tuyết đuổi","Trại gió"},
                new[]{"Băng chuyền","Nhịp búa","Lò nguội"},
                new[]{"Gương đọc","Gương linh hồn","Gương tích điện"},
                new[]{"Lớp rừng và mỏ","Lớp đò và đèo","Lớp lò và sách"}
            };
            for(int n=0;n<All.Length;n++)
            {
                var old=All[n];
                var end=old.Surface(old.Exit.Surface);
                var floor=new System.Collections.Generic.List<LayoutSurface>(old.Surfaces);
                var cps=new System.Collections.Generic.List<LayoutCheckpoint>(old.Checkpoints);
                var fights=new System.Collections.Generic.List<LayoutEncounter>(old.Encounters);
                var hazards=new System.Collections.Generic.List<LayoutHazard>(old.Hazards);
                var rooms=new System.Collections.Generic.List<ChapterRoom>();
                float x=end.Right, y=end.Top, highest=old.MaxY, lowest=old.MinY;
                bool roomTraps=n==0 || n==1 || n==5 || n==6;
                for(int room=0;room<3;room++)
                {
                    float begin=x;
                    var platforms=new System.Collections.Generic.List<string>();
                    // Chapter-specific profiles produce climbing, descending and alternating rhythms.
                    float[][] widths={
                        new[]{12f,5,9,6,11},new[]{9f,6,12,4,10},
                        new[]{8f,5,7,12,9},new[]{7f,7,7,7,14},
                        new[]{11f,5,11,5,11},new[]{7f,10,5,9,12},
                        new[]{10f,6,9,5,13}
                    };
                    float[][] heights={
                        new[]{0f,1.5f,3f,1.5f,0},new[]{-1.4f,-2.8f,-1.4f,0,0},
                        new[]{1.5f,3f,1.5f,3f,3f},new[]{1.5f,3f,4.5f,3f,1.5f},
                        new[]{-1.5f,-3f,-1.5f,0,0},new[]{1.5f,3f,3f,1.5f,0},
                        new[]{1.5f,0,-1.5f,0,1.5f}
                    };
                    float baseY=n==2?end.Top:y;
                    for(int i=0;i<5;i++)
                    {
                        string id="room_"+room+"_"+i;
                        float gap=n==3?1.1f:1.3f+(room%2)*.15f;
                        float width=widths[n][(i+room)%5]+1.2f;
                        bool middleTrap=roomTraps && room>0 && i==2;
                        bool gateTrap=roomTraps && room==2 && i==4;
                        if(middleTrap)width=Math.Max(width,10.2f);
                        if(gateTrap)width=Math.Max(width,11.6f);

                        y=baseY+heights[n][i];
                        var part=S(id,x+gap,x+gap+width,y);
                        floor.Add(part);platforms.Add(id);x=part.Right;
                        highest=Math.Max(highest,y+3.5f);lowest=Math.Min(lowest,y);
                        if(middleTrap)
                            hazards.Add(new LayoutHazard(id,part.Right-2.4f,room==1?.4f:2.1f));
                        if(gateTrap)
                            hazards.Add(new LayoutHazard(id,part.Right-3.2f,3f));
                        if(i==0)cps.Add(C("room_"+room,id,part.Left+1));
                        if(i==1||i==3)fights.Add(F(id,part.Center,part.Left+.65f,part.Right-.65f));
                    }
                    if(n==6)
                    {
                        int first=floor.Count-5;
                        for(int i=0;i<5;i++)
                        {
                            var lower=floor[first+i];
                            // Upper route rejoins the lower route at each core station.
                            floor.Add(S("upper_"+room+"_"+i,lower.Left,lower.Right,lower.Top+2.3f));
                        }
                    }
                    var landing=floor.Find(part=>part.Id==platforms[4]);
                    var branch=S("secret_"+room,landing.Left+1,landing.Right-1,landing.Top+2.3f);
                    floor.Add(branch);highest=Math.Max(highest,branch.Top);
                    rooms.Add(new ChapterRoom(room,names[n][room],begin,x,platforms.ToArray(),branch.Id));
                }
                var battle=S("boss_court",x+1.2f,x+23,y);
                floor.Add(battle);
                fights[2]=F(battle.Id,battle.Center,battle.Left+3,battle.Right-3);
                cps.Add(C("boss_court",battle.Id,battle.Left+1));
                All[n]=new ChapterLayout(old.Name,old.Hint,battle.Right,lowest,highest,
                    floor.ToArray(),cps.ToArray(),fights.ToArray(),A(battle.Id,battle.Right-1.5f),hazards.ToArray());
                Rooms[n]=rooms.ToArray();
            }
        }
        public static readonly ChapterRoom[][] Rooms=new ChapterRoom[7][];
    }
    public sealed class ChapterRoom
    {
        public readonly int Index;
        public readonly string Title,Secret;
        public readonly float Left,Right;
        public readonly string[] Platforms;
        public ChapterRoom(int index,string title,float left,float right,string[] platforms,string secret)
        {Index=index;Title=title;Left=left;Right=right;Platforms=platforms;Secret=secret;}
    }
}
