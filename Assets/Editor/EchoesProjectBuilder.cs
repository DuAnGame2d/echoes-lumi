#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using EchoesOfTheForgotten.Core;
using EchoesOfTheForgotten.Player;
using EchoesOfTheForgotten.Data;
using EchoesOfTheForgotten.Environment;
using EchoesOfTheForgotten.Puzzle;
using EchoesOfTheForgotten.Gameplay;
using Object = UnityEngine.Object;

namespace EchoesOfTheForgotten.Editor
{
    public static partial class EchoesProjectBuilder
    {
        const string ScenePath = "Assets/Scenes/MoonlitForest.unity";
        const string Marker = "ProjectSettings/EchoesCampaign7Setup.txt";
        const int Ground = 6, Interactable = 7, Hidden = 8, PlayerLayer = 9, EnemyLayer = 10, HiddenGround = 11;
        static Material lit, unlit;
        static Sprite[] hero, props, trapFrames;
        static Sprite background;
        static InputActionAsset inputs;
        static Dictionary<string, InputActionReference> actions;
        static AnimatorController animator;
        static PhysicsMaterial2D friction;

        [InitializeOnLoadMethod]
        static void OnImport() { EditorApplication.delayCall += FirstSetup; }
        static void FirstSetup()
        {
            if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode || File.Exists(Marker)) return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            { EditorApplication.delayCall += FirstSetup; return; }
            if (SessionState.GetBool("EchoesCampaign7Attempted", false)) return;
            SessionState.SetBool("EchoesCampaign7Attempted", true);
            try { Build(); }
            catch (Exception e) { Debug.LogException(e); EditorUtility.DisplayDialog("Echoes", "Chưa dựng được màn chơi. Xem Console và dùng Echoes > Build seven chapters để thử lại.\n"+e.Message,"OK"); }
        }
        [MenuItem("Echoes/Update map layouts")]
        public static void UpdateMapLayouts() => BuildMenu();

        [MenuItem("Echoes/Build seven chapters")]
        public static void BuildMenu()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("Dừng Play trước khi dựng scene."); return; }
            if (File.Exists(Marker) && !EditorUtility.DisplayDialog("Dựng lại màn mẫu?", "Các asset trong Generated và cả bảy scene chiến dịch sẽ được dựng lại. Hãy sao chép các asset bạn đã chỉnh trước.", "Dựng lại", "Hủy")) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Build();
        }
        // Also usable with Unity -batchmode -executeMethod EchoesOfTheForgotten.Editor.EchoesProjectBuilder.Build
        public static void Build()
        {
            foreach (string dir in new[]{"Assets/Generated","Assets/Generated/Prefabs","Assets/Generated/Animation","Assets/Generated/Data","Assets/Generated/Rendering","Assets/Generated/Input","Assets/Scenes"}) Directory.CreateDirectory(dir);
            AssetDatabase.Refresh();
            SetProjectSettings();
            SetupRendering();
            hero=Slice("Assets/Art/Lumi_Atlas.png",4,4,true)
                .Concat(Slice("Assets/Art/Lumi_Casting.png",4,4,true)).ToArray();
            trapFrames=Slice("Assets/Art/Terrain_Traps.png",16,5,false);
            props=Slice("Assets/Art/Forest_Props.png",4,2,false);
            background=SingleSprite("Assets/Art/Moonlit_Forest.png");
            bossFrames=Slice("Assets/Art/Boss_Poses.png",6,7,false);
            regularArt=Slice("Assets/Art/RegularEnemyMotion.png",CampaignFoe.RegularFrameCount,14,false,fixedEnemyCells:true);
            storyArt=Slice("Assets/Art/Story_NPCs.png",4,2,false);
            bossArt=Slice("Assets/Art/Bosses_Ruby.png",4,2,false);
            views=Slice("Assets/Art/Chapter_Panoramas.png",2,3,false,true);
            CreateInputs();CreateAnimation();
            friction = Asset<PhysicsMaterial2D>("Assets/Generated/NoFriction.physicsMaterial2D",()=>new PhysicsMaterial2D("LumiNoFriction") {friction=0,bounciness=0});
            BuildSevenChapters();
            AssetDatabase.SaveAssets();
            File.WriteAllText(Marker,"7 chapters / 6000.6.2f1 / "+ChapterLayouts.Revision);
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Debug.Log("Bảy chương đã sẵn sàng. Nhấn Play rồi Chơi mới.");
        }
        static GameObject CreateLumi()
        {
            var go=new GameObject("Lumi");go.tag="Player";go.layer=PlayerLayer;
            var rb=go.AddComponent<Rigidbody2D>();rb.gravityScale=2.5f;rb.freezeRotation=true;rb.interpolation=RigidbodyInterpolation2D.Interpolate;rb.collisionDetectionMode=CollisionDetectionMode2D.Continuous;
            var capsule=go.AddComponent<CapsuleCollider2D>();capsule.size=new Vector2(.6f,1.7f);capsule.sharedMaterial=friction;
            var controller=go.AddComponent<PlayerController>();Set(controller,"_moveSpeed",5.2f);Set(controller,"_jumpForce",12f);Set(controller,"_fallGravityMultiplier",1.65f);Set(controller,"_lowJumpGravityMultiplier",2.2f);
            Set(controller,"_groundLayer",(1<<Ground)|(1<<HiddenGround));Set(controller,"_wallLayer",(1<<Ground)|(1<<HiddenGround));
            Set(controller,"_groundCheckPoint",Child(go,"Feet",new Vector3(0,-.85f,0)));Set(controller,"_groundCheckSize",new Vector2(.47f,.12f));
            Set(controller,"_wallCheckPoint",Child(go,"Wall check",Vector3.zero));Set(controller,"_wallCheckDistance",.36f);
            Set(controller,"_ceilingCheckPoint",Child(go,"Ceiling check",new Vector3(0,.85f,0)));
            Set(controller,"_moveAction",actions["Move"]);Set(controller,"_jumpAction",actions["Jump"]);Set(controller,"_crouchAction",actions["Crouch"]);
            var visual=new GameObject("Visual",typeof(SpriteRenderer),typeof(Animator));visual.transform.SetParent(go.transform,false);visual.transform.localPosition=new Vector3(0,-.85f,0);
            var sr=visual.GetComponent<SpriteRenderer>();sr.sprite=hero[0];sr.sharedMaterial=lit;sr.sortingOrder=10;
            var anim=visual.GetComponent<Animator>();anim.runtimeAnimatorController=animator;
            var hp=go.AddComponent<PlayerHealth>();Set(hp,"_spriteRenderer",sr);
            var interact=go.AddComponent<PlayerInteraction>();Set(interact,"_interactableLayer",(1<<Interactable)|(1<<Hidden));Set(interact,"_interactionRadius",1.35f);Set(interact,"_interactAction",actions["Interact"]);
            var lantern=go.AddComponent<PlayerLantern>();Set(lantern,"_normalDrainRate",.35f);Set(lantern,"_memoryVisionDrainRate",1.5f);Set(lantern,"_spiritSightDrainRate",2f);Set(lantern,"_hiddenObjectLayer",(1<<Hidden)|(1<<HiddenGround));
            Set(lantern,"_toggleLanternAction",actions["Lantern"]);Set(lantern,"_cycleModeAction",actions["Mode"]);
            var companionRoot=new GameObject("Lantern companion");companionRoot.transform.SetParent(go.transform,false);companionRoot.transform.localPosition=new Vector3(.72f,.55f,0);
            var light=companionRoot.AddComponent<Light2D>();light.lightType=Light2D.LightType.Point;light.pointLightOuterRadius=4;light.pointLightInnerRadius=1;light.intensity=1.2f;
            Set(lantern,"_mainLight",light);
            var lanternArt=Visual("Golden lantern",props[0],Vector3.zero,.65f,unlit,12);lanternArt.transform.SetParent(companionRoot.transform,false);lanternArt.transform.localPosition=new Vector3(0,-.25f,0);
            var companion=companionRoot.AddComponent<LanternCompanion>();companion.player=controller;companion.lantern=lantern;companion.visual=lanternArt.GetComponent<SpriteRenderer>();
            var combat=go.AddComponent<LumiCombat>();combat.ink=unlit;
            var driver=go.AddComponent<LumiAnimator>();driver.animator=anim;driver.sprite=sr;
            SavePrefab(go,"Assets/Generated/Prefabs/Lumi.prefab");return go;
        }
        static GameObject Platform(string name,float x,float top,float width,Transform parent)
        {
            bool overhead=name.StartsWith("secret_",StringComparison.Ordinal) || name.StartsWith("upper_",StringComparison.Ordinal);
            float thickness=overhead?.18f:.8f;
            var root=new GameObject(name);root.layer=Ground;root.transform.position=new Vector3(x,top-thickness*.5f,0);root.transform.SetParent(parent,true);
            var collider=root.AddComponent<BoxCollider2D>();collider.size=new Vector2(width,thickness);collider.sharedMaterial=friction;
            var art=Visual("Moss platform",props[4],new Vector3(x,top-thickness,0),thickness,lit,0);
            art.transform.localScale=new Vector3(width/props[4].bounds.size.x,thickness/props[4].bounds.size.y,1);
            art.transform.SetParent(root.transform,true);
            if(!File.Exists("Assets/Generated/Prefabs/MossPlatform.prefab"))SavePrefab(root,"Assets/Generated/Prefabs/MossPlatform.prefab");
            return root;
        }
        static void CreateCheckpoint(string id,float x,float floor)
        {
            var root=new GameObject(id);root.transform.position=new Vector3(x,floor+.9f,0);
            var trigger=root.AddComponent<BoxCollider2D>();trigger.isTrigger=true;trigger.size=new Vector2(1.2f,2);
            var art=Visual("Soul checkpoint",props[2],new Vector3(x,floor,0),1.65f,lit,2);art.transform.SetParent(root.transform,true);
            var respawn=Child(root,"Safe spawn",Vector3.zero);
            var cp=root.AddComponent<Checkpoint>();Set(cp,"checkpointId",id);Set(cp,"respawnPoint",respawn);Set(cp,"checkpointSprite",art.GetComponent<SpriteRenderer>());Set(cp,"activateOnce",false);Set(cp,"inactiveColor",new Color(.6f,.65f,.72f));Set(cp,"activeColor",Color.white);
            SavePrefab(root,"Assets/Generated/Prefabs/"+id+".prefab");
        }
        static void SetDialogue(DialogueData data,string id,string[] lines)
        {
            var so=new SerializedObject(data);so.FindProperty("dialogueId").stringValue=id;so.FindProperty("title").stringValue=id;so.FindProperty("defaultTypeSpeed").floatValue=42;
            var array=so.FindProperty("lines");array.arraySize=lines.Length;
            for(int i=0;i<lines.Length;i++){var item=array.GetArrayElementAtIndex(i);item.FindPropertyRelative("speakerName").stringValue="Aren · Người giữ rừng";item.FindPropertyRelative("text").stringValue=lines[i];item.FindPropertyRelative("typeSpeed").floatValue=0;item.FindPropertyRelative("autoAdvanceDelay").floatValue=0;}
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        static Transform Child(GameObject parent,string name,Vector3 local)
        {var t=new GameObject(name).transform;t.SetParent(parent.transform,false);t.localPosition=local;return t;}
        static GameObject Visual(string name,Sprite sprite,Vector3 position,float height,Material material,int order)
        {
            var go=new GameObject(name,typeof(SpriteRenderer));go.transform.position=position;
            float scale=height/sprite.bounds.size.y;go.transform.localScale=new Vector3(scale,scale,1);
            var sr=go.GetComponent<SpriteRenderer>();sr.sprite=sprite;sr.sharedMaterial=material;sr.sortingOrder=order;return go;
        }
        static void SavePrefab(GameObject root, string path)
        {
            PrefabUtility.SaveAsPrefabAssetAndConnect(root, path, InteractionMode.AutomatedAction, out bool success);
            if (!success) throw new IOException("Could not save prefab: " + path);
        }
        static T Asset<T>(string path,Func<T> create) where T:Object
        {var existing=AssetDatabase.LoadAssetAtPath<T>(path);if(existing!=null)return existing;var value=create();AssetDatabase.CreateAsset(value,path);return value;}
        static void Set(Object target,string property,object value)
        {
            var so=new SerializedObject(target);var p=so.FindProperty(property);
            if(p==null)throw new InvalidOperationException(target.GetType().Name+" has no serialized field "+property);
            if(value is Object o)p.objectReferenceValue=o;
            else if(value is bool b)p.boolValue=b;
            else if(value is float f)p.floatValue=f;
            else if(value is int i)p.intValue=i;
            else if(value is string text)p.stringValue=text;
            else if(value is Vector2 v)p.vector2Value=v;
            else if(value is Color c)p.colorValue=c;
            else if(value is int[] ints){p.arraySize=ints.Length;for(int j=0;j<ints.Length;j++)p.GetArrayElementAtIndex(j).intValue=ints[j];}
            else if(value is Object[] objects){p.arraySize=objects.Length;for(int j=0;j<objects.Length;j++)p.GetArrayElementAtIndex(j).objectReferenceValue=objects[j];}
            else throw new ArgumentException("Unsupported serialized type");
            so.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(target);
        }
        static void SetProjectSettings()
        {
            PlayerSettings.companyName="HiepStudio";PlayerSettings.productName="Echoes of the Forgotten";
            PlayerSettings.defaultScreenWidth=1280;PlayerSettings.defaultScreenHeight=720;
            PlayerSettings.runInBackground=true;PlayerSettings.colorSpace=ColorSpace.Linear;
            var settings=new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            var handler=settings.FindProperty("activeInputHandler");if(handler!=null){handler.intValue=2;settings.ApplyModifiedPropertiesWithoutUndo();}
            var tags=new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers=tags.FindProperty("layers");
            foreach(var item in new Dictionary<int,string>{{Ground,"Ground"},{Interactable,"Interactable"},{Hidden,"Hidden"},{PlayerLayer,"Player"},{EnemyLayer,"Enemy"},{HiddenGround,"HiddenGround"}})layers.GetArrayElementAtIndex(item.Key).stringValue=item.Value;
            var tagArray=tags.FindProperty("tags");foreach(var tag in new[]{"HiddenByDarkness","MemoryFragment","SpiritEntity"}){bool exists=false;for(int i=0;i<tagArray.arraySize;i++)if(tagArray.GetArrayElementAtIndex(i).stringValue==tag)exists=true;if(!exists){tagArray.InsertArrayElementAtIndex(tagArray.arraySize);tagArray.GetArrayElementAtIndex(tagArray.arraySize-1).stringValue=tag;}}
            tags.ApplyModifiedPropertiesWithoutUndo();
        }
        static void SetupRendering()
        {
            var renderer=Asset<Renderer2DData>("Assets/Generated/Rendering/Forest2DRenderer.asset",()=>ScriptableObject.CreateInstance<Renderer2DData>());
            var pipeline=Asset<UniversalRenderPipelineAsset>("Assets/Generated/Rendering/ForestURP.asset",()=>UniversalRenderPipelineAsset.Create(renderer));
            GraphicsSettings.defaultRenderPipeline=pipeline;QualitySettings.renderPipeline=pipeline;
            pipeline.msaaSampleCount=1;
            Shader litShader=Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default"),unlitShader=Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if(litShader==null||unlitShader==null)throw new InvalidOperationException("URP 2D shaders chưa sẵn sàng. Chờ Package Manager tải xong rồi thử lại.");
            lit=Asset<Material>("Assets/Generated/Rendering/SpriteLit.mat",()=>new Material(litShader));
            unlit=Asset<Material>("Assets/Generated/Rendering/SpriteUnlit.mat",()=>new Material(unlitShader));
        }
        static Sprite SingleSprite(string path)
        {
            var ti=(TextureImporter)AssetImporter.GetAtPath(path);ti.textureType=TextureImporterType.Sprite;ti.spriteImportMode=SpriteImportMode.Single;ti.spritePixelsPerUnit=100;ti.filterMode=FilterMode.Point;ti.npotScale=TextureImporterNPOTScale.None;ti.mipmapEnabled=false;ti.textureCompression=TextureImporterCompression.Uncompressed;ti.maxTextureSize=4096;ti.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
        static Sprite[] Slice(string path,int cols,int rows,bool isHero,bool centered=false,bool fixedEnemyCells=false)
        {
            var ti=(TextureImporter)AssetImporter.GetAtPath(path);ti.textureType=TextureImporterType.Sprite;ti.spriteImportMode=SpriteImportMode.Multiple;ti.isReadable=true;ti.filterMode=FilterMode.Point;ti.npotScale=TextureImporterNPOTScale.None;ti.mipmapEnabled=false;ti.alphaIsTransparency=true;ti.textureCompression=TextureImporterCompression.Uncompressed;ti.maxTextureSize=4096;ti.SaveAndReimport();
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);int w=texture.width,h=texture.height;var pixels=texture.GetPixels32();
            ti.spritePixelsPerUnit=isHero?Mathf.Round((h/(float)rows)*.83f/1.7f):100;
            var factory=new SpriteDataProviderFactories();factory.Init();var provider=factory.GetSpriteEditorDataProviderFromObject(ti);provider.InitSpriteEditorDataProvider();
            var old=provider.GetSpriteRects().ToDictionary(r=>r.name,r=>r.spriteID);
            var rects=new List<SpriteRect>();
            for(int row=0;row<rows;row++)for(int col=0;col<cols;col++)
            {
                int x0=Mathf.RoundToInt(col*w/(float)cols),x1=Mathf.RoundToInt((col+1)*w/(float)cols),y0=Mathf.RoundToInt((rows-row-1)*h/(float)rows),y1=Mathf.RoundToInt((rows-row)*h/(float)rows);
                if(fixedEnemyCells)
                {
                    string frameName="Enemy_"+(row*cols+col).ToString("D3");
                    rects.Add(new SpriteRect{name=frameName,rect=new Rect(x0,y0,x1-x0,y1-y0),
                        pivot=new Vector2(.5f,9f/128f),alignment=SpriteAlignment.Custom,
                        spriteID=old.TryGetValue(frameName,out var frameGuid)?frameGuid:GUID.Generate()});
                    continue;
                }
                int left=x1,right=x0,bottom=y1,top=y0;
                for(int y=y0;y<y1;y++)for(int x=x0;x<x1;x++)if(pixels[y*w+x].a>128){left=Mathf.Min(left,x);right=Mathf.Max(right,x);bottom=Mathf.Min(bottom,y);top=Mathf.Max(top,y);}
                if(right<left)throw new InvalidDataException("Empty sprite cell "+row+","+col);
                Rect rect;Vector2 pivot;
                if(isHero){rect=new Rect(x0,y0,x1-x0,y1-y0);pivot=new Vector2(.5f,(bottom-y0)/(float)(y1-y0));}
                else {rect=new Rect(left,bottom,right-left+1,top-bottom+1);pivot=new Vector2(.5f,centered?.5f:0);}
                string name=(isHero?"Lumi_":"Prop_")+(row*cols+col).ToString("D2");
                rects.Add(new SpriteRect{name=name,rect=rect,pivot=pivot,alignment=SpriteAlignment.Custom,spriteID=old.TryGetValue(name,out var guid)?guid:GUID.Generate()});
            }
            provider.SetSpriteRects(rects.ToArray());
            var names=provider.GetDataProvider<ISpriteNameFileIdDataProvider>();if(names!=null)names.SetNameFileIdPairs(rects.Select(r=>new SpriteNameFileIdPair(r.name,r.spriteID)));
            provider.Apply();ti.SaveAndReimport();
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s=>s.name).ToArray();
        }
        [MenuItem("Echoes/Enable W and Space to jump")]
        public static void EnableJumpKeys()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Dừng Play trước khi đổi phím.");
                return;
            }
            var controls = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/Generated/Input/LumiControls.asset");
            if (controls == null) return;
            UpdateJumpBinding(controls);
        }

        static void UpdateJumpBinding(InputActionAsset controls)
        {
            var jump = controls.FindAction("Lumi/Jump");
            if (jump == null) return;
            bool changed = false;
            foreach(var key in new[] { "<Keyboard>/w", "<Keyboard>/space" })
            {
                if(jump.bindings.Any(binding=>string.Equals(binding.path,key,StringComparison.OrdinalIgnoreCase)))
                    continue;
                jump.AddBinding(key);
                changed = true;
            }
            if(changed)
            {
                EditorUtility.SetDirty(controls);
                AssetDatabase.SaveAssetIfDirty(controls);
            }
        }

        static void CreateInputs()
        {
            const string path="Assets/Generated/Input/LumiControls.asset";
            inputs=Asset<InputActionAsset>(path,()=>ScriptableObject.CreateInstance<InputActionAsset>());
            if(inputs.actionMaps.Count==0)
            {
                var map=inputs.AddActionMap("Lumi");
                var move=map.AddAction("Move",InputActionType.Value);
                move.AddCompositeBinding("2DVector").With("Left","<Keyboard>/a").With("Right","<Keyboard>/d");
                move.AddCompositeBinding("2DVector").With("Left","<Keyboard>/leftArrow").With("Right","<Keyboard>/rightArrow");
                move.AddBinding("<Gamepad>/leftStick");
                foreach(var pair in new Dictionary<string,string>{{"Jump","w"},{"Crouch","s"},{"Interact","e"},{"Lantern","f"},{"Mode","q"}})map.AddAction(pair.Key,InputActionType.Button,"<Keyboard>/"+pair.Value);
            }
            UpdateJumpBinding(inputs);
            actions=new Dictionary<string,InputActionReference>();
            foreach(var action in inputs)
            {
                string actionPath="Assets/Generated/Input/"+action.name+".asset";
                var reference=Asset<InputActionReference>(actionPath,()=>InputActionReference.Create(action));
                reference.Set(action);actions[action.name]=reference;
            }
            EditorUtility.SetDirty(inputs);
        }
        static void CreateAnimation()
        {
            string controllerPath="Assets/Generated/Animation/Lumi.controller";
            animator=AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if(animator==null)animator=AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            var sm=animator.layers[0].stateMachine;
            foreach(var state in sm.states)sm.RemoveState(state.state);
            var definitions=new Dictionary<string,int[]>{{"Idle",new[]{0,1,2,3}},{"Run",new[]{4,5,6,7}},{"Jump",new[]{8,9}},{"Fall",new[]{10,11}},{"Hurt",new[]{12,13}},{"Death",new[]{14,15}},{"CastBolt",new[]{18,19,16,17}},{"CastRing",new[]{20,21,22,23}},
                {"CastEarth",new[]{25,26,26,27,24}},{"CastHeal",new[]{28,29,30,31}}};
            foreach(var pair in definitions)
            {
                var clip=Asset<AnimationClip>("Assets/Generated/Animation/"+pair.Key+".anim",()=>new AnimationClip());clip.frameRate=pair.Key=="CastBolt"?16:pair.Key=="CastEarth"?10:pair.Key.StartsWith("Cast")?8:pair.Key=="Run"?10:pair.Key=="Idle"?5:6;
                var keys=new ObjectReferenceKeyframe[pair.Value.Length+1];for(int i=0;i<pair.Value.Length;i++)keys[i]=new ObjectReferenceKeyframe{time=i/clip.frameRate,value=hero[pair.Value[i]]};
                keys[keys.Length-1]=new ObjectReferenceKeyframe{time=pair.Value.Length/clip.frameRate,value=hero[pair.Value[pair.Value.Length-1]]};
                AnimationUtility.SetObjectReferenceCurve(clip,EditorCurveBinding.PPtrCurve("",typeof(SpriteRenderer),"m_Sprite"),keys);
                var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.loopTime=pair.Key=="Idle"||pair.Key=="Run";AnimationUtility.SetAnimationClipSettings(clip,settings);
                var state=sm.AddState(pair.Key);state.motion=clip;if(pair.Key=="Idle")sm.defaultState=state;EditorUtility.SetDirty(clip);
            }
            EditorUtility.SetDirty(animator);
        }
    }
}
#endif
