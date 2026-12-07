#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using EchoesOfTheForgotten.Gameplay;
namespace EchoesOfTheForgotten.Editor
{
    public static partial class EchoesProjectBuilder
    {
        
        [MenuItem("Echoes/Chơi thử Phố Chuông")]
        static void PreviewBellTown()=>PreviewStage(2);
        [MenuItem("Echoes/Chơi thử chương/1 · Rừng")]
        static void Preview0()=>PreviewStage(0);
        [MenuItem("Echoes/Chơi thử chương/2 · Hang Thạch Âm")]
        static void Preview1()=>PreviewStage(1);
        [MenuItem("Echoes/Chơi thử chương/3 · Phố Chuông")]
        static void Preview2()=>PreviewStage(2);
        [MenuItem("Echoes/Chơi thử chương/4 · Đèo")]
        static void Preview3()=>PreviewStage(3);
        [MenuItem("Echoes/Chơi thử chương/5 · Lò rèn")]
        static void Preview4()=>PreviewStage(4);
        [MenuItem("Echoes/Chơi thử chương/6 · Thư viện")]
        static void Preview5()=>PreviewStage(5);
        [MenuItem("Echoes/Chơi thử chương/7 · Thành")]
        static void Preview6()=>PreviewStage(6);
        static void PreviewStage(int stage)
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            string BellScene="Assets/Scenes/"+Chapters.All[stage].Scene+".unity";
            if(!File.Exists(BellScene))Build();
            EditorSceneManager.OpenScene(BellScene);
            if(Object.FindAnyObjectByType<ChapterPlace>()==null)
            {EditorUtility.DisplayDialog("Phố Chuông Chìm","Hãy chọn Echoes → Build seven chapters để thêm bến đò vào scene hiện tại.","OK");return;}
            SessionState.SetInt("EchoesPreviewStage",stage);
            EditorApplication.isPlaying=true;
        }
        static void BuildHarbor()
        {
            var sheet=Slice("Assets/Art/BellTown_Harbor.png",2,2,false);
            var root=new GameObject("Bến đò cũ");
            var harbor=root.AddComponent<BellTownHarbor>();
            GameObject Piece(string name,int sprite,float x,float top,float width,float height,bool solid,int order)
            {
                var go=new GameObject(name);
                go.transform.SetParent(root.transform,false);
                go.transform.position=new Vector3(x,top-height,0);
                var visual=Visual(name+" art",sheet[sprite],go.transform.position,height,unlit,order);
                visual.transform.localScale=new Vector3(width/sheet[sprite].bounds.size.x,height/sheet[sprite].bounds.size.y,1);
                visual.transform.SetParent(go.transform,true);
                if(solid){
                    go.layer=Ground;
                    var box=go.AddComponent<BoxCollider2D>();box.size=new Vector2(width,.20f);box.offset=new Vector2(0,height-.1f);box.sharedMaterial=friction;
                }
                return go;
            }
            var shore=ChapterLayouts.HarborShore;var boat=ChapterLayouts.HarborBoat;var bridge=ChapterLayouts.HarborIce;
            Piece("Bờ dưới mái",3,shore.Center,shore.Top,shore.Width,.7f,true,2);
            Piece("Mặt kênh",1,bridge.Center,bridge.Top-.11f,bridge.Width+.45f,.50f,false,-3);
            harbor.ice=Piece("Băng tạm",2,bridge.Center,bridge.Top,bridge.Width,.34f,true,3);
            harbor.iceArt=harbor.ice.GetComponentInChildren<SpriteRenderer>();
            Piece("Bến thuyền",3,boat.Center,boat.Top,boat.Width,.65f,true,1);
            Piece("Con đò của Nhị",0,boat.Center-.25f,boat.Top+1.65f,3.4f,1.65f,false,0);
            harbor.knot=new GameObject("Sợi chỉ trên cọc chèo").transform;
            harbor.knot.SetParent(root.transform,false);harbor.knot.position=new Vector3(boat.Center+.7f,boat.Top+1.34f,0);
            var echo=Visual("Liên trong ký ức",storyArt[7],new Vector3(boat.Center-.05f,boat.Top+.57f,0),1.1f,unlit,5);
            echo.transform.SetParent(root.transform,true);harbor.echo=echo.GetComponent<SpriteRenderer>();harbor.echo.enabled=false;
            harbor.thread=new GameObject("Sợi chỉ ký ức").AddComponent<LineRenderer>();harbor.thread.transform.SetParent(root.transform,false);
            harbor.thread.sharedMaterial=unlit;harbor.thread.sortingOrder=6;harbor.thread.positionCount=3;
            harbor.thread.startWidth=.034f;harbor.thread.endWidth=.022f;
            harbor.thread.startColor=harbor.thread.endColor=new Color(.86f,.18f,.23f);harbor.thread.enabled=false;
            harbor.ice.SetActive(false);
        }
    }
}
#endif
