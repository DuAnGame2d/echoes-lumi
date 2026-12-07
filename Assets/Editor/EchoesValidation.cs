#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using EchoesOfTheForgotten.Core;
using EchoesOfTheForgotten.Gameplay;
using EchoesOfTheForgotten.Player;
using EchoesOfTheForgotten.Data;

namespace EchoesOfTheForgotten.Editor
{
    public static class EchoesValidation
    {
        [MenuItem("Echoes/Validate seven chapters")]
        public static void Validate()
        {
            var checks=new List<string>();
            Action<bool,string> check=(ok,message)=>{if(!ok)throw new InvalidOperationException(message);checks.Add("PASS "+message);};
            check(File.Exists("Assets/Scenes/MoonlitForest.unity"),"Playable scene was generated");
            check(EditorBuildSettings.scenes.Any(s=>s.enabled&&s.path=="Assets/Scenes/MoonlitForest.unity"),"Scene is in build settings");
            var lumi=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Generated/Prefabs/Lumi.prefab");
            check(lumi!=null,"Lumi prefab exists");
            check(lumi.GetComponent<PlayerController>()!=null&&lumi.GetComponent<PlayerHealth>()!=null&&lumi.GetComponent<PlayerLantern>()!=null,"Player gameplay components connected");
            var driver=lumi.GetComponent<LumiAnimator>();check(driver!=null&&driver.animator!=null&&driver.sprite!=null,"Animation and sprite references assigned");
            var clips=driver.animator.runtimeAnimatorController.animationClips;
            check(clips.Select(c=>c.name).Distinct().Count()==10,"Ten distinct animation clips including four casting sequences");
            foreach(var clip in clips)check(AnimationUtility.GetObjectReferenceCurveBindings(clip).Length==1,"Sprite curve: "+clip.name);
            var so=new SerializedObject(lumi.GetComponent<PlayerController>());
            foreach(var name in new[]{"_moveAction","_jumpAction","_crouchAction","_groundCheckPoint","_wallCheckPoint"})check(so.FindProperty(name).objectReferenceValue!=null,"Player field "+name);
            var jumpReference=(InputActionReference)so.FindProperty("_jumpAction").objectReferenceValue;
            var jump=jumpReference.action;
            check(jump!=null && new[]{"<Keyboard>/w","<Keyboard>/space"}.All(key=>
                jump.bindings.Any(binding=>string.Equals(binding.path,key,StringComparison.OrdinalIgnoreCase))),
                "W and Space both bind to the jump action");
            check(AssetDatabase.LoadAllAssetsAtPath("Assets/Art/Lumi_Atlas.png").OfType<Sprite>().Count()==16,"16 imported Lumi frames");
            check(AssetDatabase.LoadAllAssetsAtPath("Assets/Art/Forest_Props.png").OfType<Sprite>().Count()==8,"8 imported forest props");
            var ids=new HashSet<string>();
            var enabled=EditorBuildSettings.scenes.Where(x=>x.enabled).Select(x=>x.path).ToArray();
            check(enabled.SequenceEqual(Chapters.All.Select(x=>"Assets/Scenes/"+x.Scene+".unity")),"Seven campaign scenes in correct order");
            foreach(var chapter in Chapters.All)
            {
                var path="Assets/Scenes/"+chapter.Scene+".unity";
                var opened=SceneManager.GetSceneByPath(path);
                bool temporary=!opened.isLoaded;
                if(temporary)opened=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);
                try
                {
                    var roots=opened.GetRootGameObjects();
                    var session=roots.SelectMany(r=>r.GetComponentsInChildren<GameSession>(true)).Single();
                    check(session.Story.Scene==chapter.Scene && session.player.GetComponent<LumiCombat>()!=null,"Playable "+chapter.Scene);
                    check(session.foes.Length==ChapterLayouts.All[session.stage].Encounters.Length && session.memoryCatalog.Length==3,"Three rewards in "+chapter.Scene);
                    for(int i=0;i<3;i++)
                    {
                        var foe=session.foes[i];
                        check(foe!=null && foe.slot==i && foe.chapter==session.stage && foe.drop.ownerSlot==i &&
                              foe.drop.memory==session.memoryCatalog[i] && !foe.drop.gameObject.activeSelf &&
                              foe.drop.memory.MemoryId==Chapters.Fragment(session.stage,i) &&
                              ids.Add(foe.drop.memory.MemoryId),chapter.Scene+" reward "+i);
                    }
                    check(roots.SelectMany(r=>r.GetComponentsInChildren<ExitGate>(true)).Count()==1,chapter.Scene+" exit");
                    LayoutValidation.CheckScene(session,roots,check);
                }
                finally { if(temporary)EditorSceneManager.CloseScene(opened,true); }
            }
            var data=new SaveData{CurrentScene="MoonlitForest"};data.SetPlayerPosition(new Vector3(15,.9f,0));data.CollectedMemories.Add("ch1_shard1");data.CustomData.Set("ch1_foe3","1");
            var roundTrip=JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(data));
            check(roundTrip.CustomData.Get("ch1_foe3")=="1"&&roundTrip.CollectedMemories.Contains("ch1_shard1")&&roundTrip.GetPlayerPosition()==data.GetPlayerPosition(),"Unity JSON preserves checkpoint, shards and boss flags");
            check(!ProgressRules.IsValidPosition(float.NaN,0,0)&&ProgressRules.IsValidPosition(15,.9f,0),"Save coordinates validated");
            File.WriteAllLines("UNITY_VALIDATION.txt",checks.Concat(new[]{"These are asset/EditMode checks. Play through QA_CHECKLIST.md separately."}));
            Debug.Log("Echoes: "+checks.Count+" asset checks passed. See UNITY_VALIDATION.txt.");
        }
        public static void BuildAndValidate(){EchoesProjectBuilder.Build();Validate();}
        [MenuItem("Echoes/Build Windows campaign")]
        public static void BuildWindows()
        {
            Validate();Directory.CreateDirectory("Builds/Windows");
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray(),locationPathName="Builds/Windows/Echoes.exe",target=BuildTarget.StandaloneWindows64,options=BuildOptions.None});
            if(report.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new InvalidOperationException("Windows build failed; inspect Console.");
            Debug.Log("Built Builds/Windows/Echoes.exe");
        }
    }
}
#endif
