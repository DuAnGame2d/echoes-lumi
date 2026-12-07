#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using EchoesOfTheForgotten.Core;
using EchoesOfTheForgotten.Player;
using EchoesOfTheForgotten.Data;
using EchoesOfTheForgotten.Gameplay;
using EchoesOfTheForgotten.Environment;

namespace EchoesOfTheForgotten.Editor
{
    public static partial class EchoesProjectBuilder
    {
        static Sprite[] regularArt;
        static Sprite[] bossArt,views,bossFrames,storyArt;
        static readonly Color[] Terrain={
            Color.white,new Color(.74f,.57f,1),new Color(.95f,.8f,.62f),
            new Color(.69f,.93f,1),new Color(1,.55f,.42f),new Color(.57f,.96f,.85f),new Color(.79f,.61f,.86f)
        };
        static void BuildSevenChapters()
        {
            var builds=new EditorBuildSettingsScene[Chapters.All.Length];
            for(int stage=0;stage<builds.Length;stage++)
            {
                var ch=Chapters.All[stage];
                var layout=ChapterLayouts.All[stage];
                var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                var world=new GameObject(ch.Title).transform;
                var lighting=new GameObject("Ambient light").AddComponent<Light2D>();
                lighting.lightType=Light2D.LightType.Global;lighting.intensity=.95f;
                var cameraObject=new GameObject("Main Camera",typeof(Camera),typeof(AudioListener));
                cameraObject.tag="MainCamera";cameraObject.transform.position=new Vector3(0,2.7f,-10);
                var cam=cameraObject.GetComponent<Camera>();cam.orthographic=true;cam.orthographicSize=6;
                cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.02f,.03f,.06f);
                cameraObject.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing=false;
                var sky=Visual(ch.Title,stage==0?background:views[stage-1],new Vector3(0,2.7f,5),16,unlit,-100);
                new GameObject("Game manager",typeof(GameManager));
                GameObject lumi=stage==0?CreateLumi():(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Generated/Prefabs/Lumi.prefab"));
                lumi.transform.position=new Vector3(-6,.9f,0);
                var follow=cameraObject.AddComponent<FollowCamera>();follow.target=lumi.transform;follow.backdrop=sky.transform;
                var entry=new GameObject("Entry");entry.transform.position=lumi.transform.position;
                PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/ForestHUD.prefab"));
                var session=new GameObject("Chapter session").AddComponent<GameSession>();
                session.stage=stage;session.entry=entry.transform;session.player=lumi.GetComponent<PlayerController>();
                follow.minX=layout.MinX+8;follow.maxX=layout.MaxX-8;
                follow.minY=layout.MinY+2.7f;follow.maxY=layout.MaxY+2.7f;
                var color=Terrain[stage];
                foreach(var surface in layout.Surfaces)
                {
                    if(surface.Kind==SurfaceKind.Solid)
                        Floor(surface.Left,surface.Right,surface.Top,color,world,surface.Id);
                    else
                    {
                        var crossing=Tile(surface.Id,surface.Center,surface.Top,surface.Width,color,world);
                        if(surface.Kind==SurfaceKind.Memory||surface.Kind==SurfaceKind.Spirit)
                        {
                            var visual=crossing.GetComponentInChildren<SpriteRenderer>();
                            var h=visual.gameObject.AddComponent<HiddenObject>();visual.gameObject.layer=HiddenGround;
                            crossing.layer=HiddenGround;
                            Set(h,"linkedColliders",new UnityEngine.Object[]{crossing.GetComponent<BoxCollider2D>()});
                            Set(h,"hiddenAlpha",.3f);Set(h,"stayRevealedOnce",true);
                            Set(h,"requiredLanternMode",(int)(surface.Kind==SurfaceKind.Memory?LanternMode.MemoryVision:LanternMode.SpiritSight));
                        }
                        else
                        {
                            var drift=crossing.AddComponent<DriftingStone>();drift.distance=.35f;drift.rate=1.1f;
                        }
                    }
                }
                // Small landmarks follow the authored shelves, never a fixed repeated row.
                foreach(var surface in layout.Surfaces)
                {
                    if(surface.Kind!=SurfaceKind.Solid||surface.Width<5)continue;
                    float x=surface.Left+.6f;
                    var deco=Visual("Wayside · "+surface.Id,props[7],new Vector3(x,surface.Top,0),.5f,lit,-2);
                    deco.GetComponent<SpriteRenderer>().color=color;deco.transform.SetParent(world,true);
                }
                foreach(var cp in layout.Checkpoints)
                    CreateCheckpoint("ch"+(stage+1)+"_"+cp.Suffix,cp.At.X,layout.Surface(cp.At.Surface).Top);
                StageHazard forgeVent=null;
                string trapSound="TrapSfx/"+ChapterBeats.All[stage].Loop;
                var warnClip=Resources.Load<AudioClip>(trapSound+"_warn");
                var burstClip=Resources.Load<AudioClip>(trapSound+"_burst");
                foreach(var hazard in layout.Hazards)
                {
                    var trap=new GameObject("Warning rune · "+hazard.At.Surface);
                    trap.transform.position=new Vector3(hazard.At.X,layout.Surface(hazard.At.Surface).Top+.03f,0);
                    var pulse=trap.AddComponent<StageHazard>();pulse.phase=hazard.Phase;
                    pulse.warnClip=warnClip;
                    pulse.burstClip=burstClip;
                    if(stage==4 && hazard.At.Surface==ChapterBeats.All[stage].Surface)forgeVent=pulse;
                    pulse.artwork=trap.AddComponent<SpriteRenderer>();
                    pulse.artwork.sharedMaterial=unlit;
                    pulse.artwork.sortingOrder=7;
                    pulse.frames=new Sprite[16];
                    bool roomTrap=hazard.At.Surface.StartsWith("room_",StringComparison.Ordinal);
                    // The atlas has rows for chapters 3–7. Forest and mine reuse
                    // blue water and crystal shapes with their own palette.
                    int trapFrameOffset=(stage<2?stage:stage-2)*16;
                    Array.Copy(trapFrames,trapFrameOffset,pulse.frames,0,16);
                    if(roomTrap)
                    {
                        if(stage==0)pulse.artwork.color=new Color(.45f,1f,.65f);
                        if(stage==1)pulse.artwork.color=new Color(.88f,.72f,1f);
                        pulse.hitHalfWidth=LayoutHazard.RoomHitHalfWidth;

                        float widestActiveFrame=0;
                        for(int frame=4;frame<12;frame++)
                            widestActiveFrame=Mathf.Max(widestActiveFrame,pulse.frames[frame].bounds.size.x);
                        trap.transform.localScale=new Vector3(2f*pulse.hitHalfWidth/widestActiveFrame,1,1);
                    }
                    pulse.artwork.sprite=pulse.frames[15];
                }
                BuildRooms(session,world);
                CreateGuide(stage);
                BuildPlace(session,forgeVent);
                if(stage==2)BuildHarbor();
                if(stage==1)RouteNotice(27,.4f,"Q → Ký ức · Tiến gần để hiện cầu, rồi giữ D và nhấn W hoặc Space.");
                if(stage==5)
                {
                    RouteNotice(23,3.6f,"Đường vòng lên tầng giữa: giữ A và nhấn W hoặc Space để nhảy sang trái.");
                    RouteNotice(0,5.4f,"Q → Linh hồn · Hiện bệ bên TRÁI, nhảy lên rồi vòng PHẢI vào tầng trên.");
                    RouteNotice(1,10.8f,"Tầng trên: tiếp tục sang PHẢI tới đấu trường nữ vương.");
                }
                session.foes=new CampaignFoe[layout.Encounters.Length];session.memoryCatalog=new MemoryFragment[3];
                for(int slot=0;slot<layout.Encounters.Length;slot++)
                {
                    var foe=layout.Encounters[slot];
                    Spawn(stage,slot,foe.At.X,layout.Surface(foe.At.Surface).Top,foe.Left,foe.Right,session);
                }
                float gateY=layout.Surface(layout.Exit.Surface).Top;
                var gate=new GameObject("Exit • "+ch.Title);gate.transform.position=new Vector3(layout.Exit.X,gateY,0);gate.layer=Interactable;
                var arch=Visual("Arch",props[5],gate.transform.position,3.3f,lit,3);arch.transform.SetParent(gate.transform,true);
                var area=gate.AddComponent<BoxCollider2D>();area.isTrigger=true;area.size=new Vector2(1.5f,2.8f);area.offset=new Vector2(0,1.4f);
                gate.AddComponent<ExitGate>();
                foreach(float x in new[]{layout.MinX-.5f,layout.MaxX+.5f})
                {var wall=new GameObject("World edge",typeof(BoxCollider2D));wall.layer=Ground;wall.transform.position=new Vector3(x,(layout.MinY+layout.MaxY)*.5f,0);wall.GetComponent<BoxCollider2D>().size=new Vector2(1,layout.MaxY-layout.MinY+24);}
                string path="Assets/Scenes/"+ch.Scene+".unity";
                if(!EditorSceneManager.SaveScene(scene,path))throw new IOException("Could not save "+path);
                builds[stage]=new EditorBuildSettingsScene(path,true);
            }
            EditorBuildSettings.scenes=builds;
        }
        static GameObject Tile(string name,float x,float y,float w,Color tint,Transform root)
        {
            var tile=Platform(name,x,y,w,root);
            tile.GetComponentInChildren<SpriteRenderer>().color=tint;return tile;
        }
        static void Floor(float a,float b,float y,Color tint,Transform root,string name)
        {
            int count=Mathf.CeilToInt((b-a)/4);float w=(b-a)/count;
            for(int i=0;i<count;i++)Tile(name+" · "+i,a+(i+.5f)*w,y,w,tint,root);
        }
        // Aren and the chapter's own NPC, all driven by StoryScript.
        static void CreateGuide(int stage)
        {
            if(!AssetDatabase.IsValidFolder("Assets/Generated/Data/Story"))AssetDatabase.CreateFolder("Assets/Generated/Data","Story");
            var layout=ChapterLayouts.All[stage];
            foreach(var npc in StoryScript.CastFor(stage))
            {
                var go=new GameObject(npc.Name);go.layer=Interactable;
                var at=npc.Id=="lien"?new LayoutAnchor(layout.Exit.Surface,layout.Exit.X-2.5f):new LayoutAnchor(npc.Surface,npc.X);
                go.transform.position=new Vector3(at.X,layout.Surface(at.Surface).Top,0);
                var portrait=npc.Id=="aren"+stage?storyArt[0]:storyArt[stage+1];
                var art=Visual("Figure",portrait,go.transform.position,npc.Height,lit,4);art.transform.SetParent(go.transform,true);
                art.GetComponent<SpriteRenderer>().color=new Color(1,1,1,npc.Tint.a);
                if(npc.Ghost)art.AddComponent<WorldFloat>().amplitude=.06f;
                var zone=go.AddComponent<BoxCollider2D>();zone.isTrigger=true;zone.size=new Vector2(.9f,1.65f);zone.offset=new Vector2(0,.85f);
                var talker=go.AddComponent<StoryNPC>();
                talker.displayName=npc.Name;talker.minPhase=npc.MinPhase;talker.figure=art;
                if(npc.MinPhase>0){art.SetActive(false);zone.enabled=false;}
                talker.phases=WriteTalks(npc.Phases);talker.again=WriteTalks(npc.Again);talker.endings=WriteTalks(npc.Endings);
            }
        }
        static DialogueData[] WriteTalks(Talk[] talks)
        {
            if(talks==null)return null;
            var result=new DialogueData[talks.Length];
            for(int i=0;i<talks.Length;i++)result[i]=WriteTalk(talks[i]);
            return result;
        }
        // Always rewrites the asset, so edited text in StoryScript reaches existing projects.
        static DialogueData WriteTalk(Talk talk)
        {
            if(talk==null)return null;
            var data=Asset<DialogueData>("Assets/Generated/Data/Story/"+talk.Id+".asset",()=>ScriptableObject.CreateInstance<DialogueData>());
            var so=new SerializedObject(data);
            so.FindProperty("dialogueId").stringValue=talk.Id;so.FindProperty("title").stringValue=talk.Id;
            so.FindProperty("defaultTypeSpeed").floatValue=42;
            var lines=so.FindProperty("lines");lines.arraySize=talk.Lines.Length;
            for(int i=0;i<talk.Lines.Length;i++)
            {
                string speaker=talk.Speaker,text=talk.Lines[i];
                int bar=text.IndexOf('|');
                if(bar>0){speaker=text.Substring(0,bar);text=text.Substring(bar+1);}
                var item=lines.GetArrayElementAtIndex(i);
                item.FindPropertyRelative("speakerName").stringValue=speaker;
                item.FindPropertyRelative("text").stringValue=text;
                item.FindPropertyRelative("typeSpeed").floatValue=0;
                item.FindPropertyRelative("autoAdvanceDelay").floatValue=0;
            }
            var choices=so.FindProperty("choices");choices.arraySize=talk.Picks.Length;
            for(int i=0;i<talk.Picks.Length;i++)
            {
                var item=choices.GetArrayElementAtIndex(i);
                item.FindPropertyRelative("choiceText").stringValue=talk.Picks[i].Text;
                item.FindPropertyRelative("eventId").stringValue=talk.Picks[i].Command;
                item.FindPropertyRelative("nextDialogue").objectReferenceValue=WriteTalk(talk.Picks[i].Next);
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(data);
            return data;
        }
        static void RouteNotice(float x,float floor,string text)
        {
            var sign=new GameObject("Route hint");sign.transform.position=new Vector3(x,floor+1,0);
            var zone=sign.AddComponent<BoxCollider2D>();zone.isTrigger=true;zone.size=new Vector2(2.2f,1.8f);
            sign.AddComponent<RouteHint>().message=text;
        }
        static void Spawn(int stage,int slot,float x,float floor,float left,float right,GameSession session)
        {
            var ch=Chapters.All[stage];
            MemoryPickup pickup=null;
            if(slot<=2){
                var id=Chapters.Fragment(stage,slot);
                var data=Asset<MemoryFragment>("Assets/Generated/Data/"+id+".asset",()=>ScriptableObject.CreateInstance<MemoryFragment>());
                Set(data,"memoryId",id);Set(data,"title",slot==2?"Ấn của "+ch.Boss:"Dấu vết "+(slot+1)+" · "+ch.Title);
                Set(data,"storyText",slot==2?ch.Reveal:ch.Echoes[slot]);Set(data,"icon",bossArt[7]);Set(data,"memoryImage",bossArt[7]);Set(data,"sortOrder",slot);
                session.memoryCatalog[slot]=data;
                var loot=new GameObject("Ruby "+id);loot.layer=Interactable;loot.transform.position=new Vector3(x,floor+.35f,0);
                var ruby=Visual("Ruby",bossArt[7],loot.transform.position,slot==2?.95f:.72f,unlit,15);ruby.transform.SetParent(loot.transform,true);ruby.AddComponent<WorldFloat>();
                var trigger=loot.AddComponent<BoxCollider2D>();trigger.isTrigger=true;trigger.size=new Vector2(.85f,1);trigger.offset=new Vector2(0,.4f);
                pickup=loot.AddComponent<MemoryPickup>();pickup.memory=data;pickup.ownerSlot=slot;
                loot.SetActive(false);
            }
            var go=new GameObject(slot==2?ch.Boss:CampaignFoe.Species(stage,slot));go.layer=EnemyLayer;go.transform.position=new Vector3(x,floor,0);
            int firstFrame=(stage*2+(CampaignFoe.IsShooter(slot)?1:0))*CampaignFoe.RegularFrameCount;
            var sprite=slot==2?bossFrames[stage*6]:regularArt[firstFrame];
            var visual=Visual("Body",sprite,go.transform.position,slot==2?2.35f:1.03f,lit,6);visual.transform.SetParent(go.transform,true);
            var foe=go.AddComponent<CampaignFoe>();foe.chapter=stage;foe.slot=slot;foe.drop=pickup;foe.ink=unlit;
            if(slot==2)
            {
                foe.poses=new Sprite[6];
                Array.Copy(bossFrames,stage*6,foe.poses,0,6);
            }
            else
            {
                foe.poses=new Sprite[CampaignFoe.RegularFrameCount];
                Array.Copy(regularArt,firstFrame,foe.poses,0,foe.poses.Length);
                // The standing pose is 44 pixels tall at 100 pixels per unit.
                float scale=1.03f*100f/44f;
                visual.transform.localScale=new Vector3(scale,scale,1);
            }
            foe.left=left;foe.right=right;foe.body=visual.GetComponent<SpriteRenderer>();session.foes[slot]=foe;
        }
    }
}
#endif
