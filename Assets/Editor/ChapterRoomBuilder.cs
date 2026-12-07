#if UNITY_EDITOR
using UnityEngine;
using EchoesOfTheForgotten.Gameplay;
using EchoesOfTheForgotten.Environment;
namespace EchoesOfTheForgotten.Editor
{
    public static partial class EchoesProjectBuilder
    {
        static readonly int[] RoomStationIcons={2,1,13,9,4,5,12};
        static void BuildRooms(GameSession session,Transform world)
        {
            var structures=Slice("Assets/Art/ChapterStructures.png",10,1,false);
            var art=Slice("Assets/Art/ChapterBeatProps.png",16,1,false);
            int stage=session.stage;
            var layout=ChapterLayouts.All[stage];
            var rooms=ChapterLayouts.Rooms[stage];
            session.roomTrials=new ChapterRoomTrial[rooms.Length];
            foreach(var room in rooms)
            {
                var go=new GameObject(room.Title);
                go.transform.SetParent(world,false);
                var trial=go.AddComponent<ChapterRoomTrial>();
                trial.stage=stage;trial.index=room.Index;
                session.roomTrials[room.Index]=trial;
                if(stage==4)trial.hammerZones=new SpriteRenderer[3];
                trial.stations=new Transform[3];trial.symbols=new SpriteRenderer[3];
                for(int i=0;i<3;i++)
                {
                    int platformIndex=stage==1 && room.Index==1 && i==1?3:i*2;
                    var floor=layout.Surface(room.Platforms[platformIndex]);
                    var marker=Visual("Dấu "+(i+1),art[RoomStationIcons[stage]],
                        new Vector3(floor.Center,floor.Top,0),.85f,unlit,5);
                    marker.transform.SetParent(go.transform,true);
                    if(stage==0)
                    {
                        var lamp=marker.AddComponent<SoulLamp>();
                        Set(lamp,"isLitOnStart",true);
                        Set(lamp,"safeZoneRadius",2f);
                        if(room.Index>0)Set(lamp,"lanternRechargeRate",0f);
                    }
                    if(stage==4)
                    {
                        var zone=Visual("Vùng búa",art[14],marker.transform.position,.18f,unlit,6);
                        zone.transform.SetParent(go.transform,true);
                        zone.transform.localScale=new Vector3(ChapterRoomTrial.HammerHalfWidth*2/art[14].bounds.size.x,
                            .18f/art[14].bounds.size.y,1);
                        trial.hammerZones[i]=zone.GetComponent<SpriteRenderer>();
                        trial.hammerZones[i].enabled=false;
                    }
                    trial.stations[i]=marker.transform;
                    trial.symbols[i]=marker.GetComponent<SpriteRenderer>();
                    var label=new GameObject("Số trên mặt trụ").AddComponent<TextMesh>();
                    label.transform.SetParent(go.transform,false);
                    label.transform.position=trial.symbols[i].bounds.center;
                    label.text=(i+1).ToString();
                    label.anchor=TextAnchor.MiddleCenter;
                    label.alignment=TextAlignment.Center;
                    label.characterSize=.075f;
                    label.fontSize=32;
                    label.fontStyle=FontStyle.Bold;
                    label.color=stage==0?new Color(.04f,.14f,.17f):new Color(1f,.97f,.82f);
                    var numberRenderer=label.GetComponent<MeshRenderer>();
                    numberRenderer.sortingOrder=trial.symbols[i].sortingOrder+1;
                    trial.stationNumbers[i]=numberRenderer;
                }
                var last=layout.Surface(room.Platforms[4]);
                trial.gate=new GameObject("Cổng thử thách");
                trial.gate.transform.SetParent(go.transform,false);
                trial.gate.transform.position=new Vector3(last.Right-.5f,last.Top,0);
                trial.gate.layer=Ground;
                var blocker=trial.gate.AddComponent<BoxCollider2D>();
                blocker.size=new Vector2(.5f,18);blocker.offset=Vector2.up*9;
                for(int i=0;i<18;i++)
                {
                    var bar=Visual("Khóa ánh sáng",structures[2],trial.gate.transform.position+Vector3.up*i,1,unlit,4);
                    bar.transform.SetParent(trial.gate.transform,true);
                    bar.transform.localScale=new Vector3(.5f/structures[2].bounds.size.x,1/structures[2].bounds.size.y,1);
                }
                trial.gateStatus=new GameObject("Tiến độ mở cổng").AddComponent<TextMesh>();
                trial.gateStatus.transform.SetParent(trial.gate.transform,false);
                trial.gateStatus.transform.localPosition=new Vector3(-.65f,2.7f,0);
                trial.gateStatus.anchor=TextAnchor.MiddleRight;
                trial.gateStatus.characterSize=.055f;
                trial.gateStatus.fontSize=38;
                trial.gateStatus.GetComponent<MeshRenderer>().sortingOrder=12;
                var shelf=layout.Surface(room.Secret);
                var letter=Visual("Thư thất lạc",art[3],new Vector3(shelf.Center,shelf.Top+.3f,0),.65f,unlit,8);
                letter.transform.SetParent(go.transform,true);trial.secret=letter.transform;
                var title=new GameObject("Hướng dẫn").AddComponent<TextMesh>();
                title.transform.SetParent(go.transform,false);
                title.transform.position=trial.stations[0].position+Vector3.up*2.7f;
                title.text=room.Title;title.characterSize=.07f;title.fontSize=36;
                title.GetComponent<MeshRenderer>().sortingOrder=10;trial.caption=title;
                if(stage==2)
                {
                    var water=Visual("Triều dâng",art[14],new Vector3((room.Left+room.Right)*.5f,last.Top-2,0),2,unlit,3);
                    water.transform.SetParent(go.transform,true);
                    water.transform.localScale=new Vector3((room.Right-room.Left)/art[14].bounds.size.x,2/art[14].bounds.size.y,1);
                    trial.water=water.GetComponent<SpriteRenderer>();
                    trial.water.color=new Color(.3f,.75f,1,.55f);
                    trial.water.enabled=false;
                    trial.tideBell=go.AddComponent<AudioSource>();
                    trial.tideBell.playOnAwake=false;
                    trial.tideBell.clip=Resources.Load<AudioClip>("BellTown/ChuongXa");
                }
                if(stage==3 && room.Index==1)
                {
                    var snow=Visual("Màn tuyết",art[14],trial.stations[0].position-Vector3.right*7,12,unlit,4);
                    snow.transform.SetParent(go.transform,true);trial.snow=snow.transform;
                    snow.transform.localScale=new Vector3(1.8f/art[14].bounds.size.x,12f/art[14].bounds.size.y,1);
                    snow.GetComponent<SpriteRenderer>().color=new Color(.8f,.95f,1,.65f);
                    snow.SetActive(false);
                }
            }
        }
    }
}
#endif
