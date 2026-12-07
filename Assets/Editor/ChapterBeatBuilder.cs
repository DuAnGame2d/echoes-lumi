#if UNITY_EDITOR
using UnityEngine;
using EchoesOfTheForgotten.Gameplay;
namespace EchoesOfTheForgotten.Editor
{
    public static partial class EchoesProjectBuilder
    {
        static void BuildPlace(GameSession session,StageHazard forgeVent)
        {
            int n=session.stage;
            var surface=ChapterLayouts.All[n].Surface(ChapterBeats.All[n].Surface);
            var origin=new Vector3(surface.Center,surface.Top,0);
            var place=new GameObject("Ký ức · "+surface.Id).AddComponent<ChapterPlace>();
            session.place=place;place.transform.position=origin;place.stage=n;
            var art=Slice("Assets/Art/ChapterBeatProps.png",16,1,false);
            SpriteRenderer Draw(string name,Sprite sprite,float x,float y,float h,int order=2){
                var go=Visual(name,sprite,origin+new Vector3(x,y,0),h,unlit,order);
                go.transform.SetParent(place.transform,true);return go.GetComponent<SpriteRenderer>();
            }
            if(n==2)return;
            var structures=Slice("Assets/Art/ChapterStructures.png",10,1,false);
            place.fixture=Draw("Dấu tích",art[n],0,0,1.2f);
            int count=n==1?21:n==3?3:n==5?3:n==0||n==4?3:1;
            place.echoes=new SpriteRenderer[count];
            for(int i=0;i<count;i++){
                Sprite sprite=n==3?art[3]:n==5&&i==0?art[5]:n==1&&i<20||n==5&&i==1?storyArt[2]:storyArt[7];
                if(n==0 && i>0)sprite=art[i==1?8:9];
                if(n==4)sprite=i==0?storyArt[7]:art[i==1?13:10];
                if(n==5)sprite=i==1?storyArt[2]:art[i==0?5:11];
                var ghost=Draw("Dấu nhớ "+(i+1),sprite,n==3?i*1.25f-1.3f:i*.82f,n==3?.9f:0,n==1&&i==20?.78f:1.25f,5);
                ghost.color=new Color(.65f,.85f,1,.65f);ghost.enabled=false;place.echoes[i]=ghost;
            }
            place.markers=new SpriteRenderer[3];
            for(int i=0;i<place.markers.Length;i++){
                var marker=Draw("Dấu sáng "+(i+1),structures[3+n],1.3f+i*.85f,.2f+(n==0?i*.5f:0),.53f);
                marker.color=Color.gray;place.markers[i]=marker;
            }
            if(n==1||n==3||n==4||n==5||n==6){
                bool gate=n==4||n==6;
                var layout=ChapterLayouts.All[n];
                float x=gate?layout.Encounters[1].Right+1f:origin.x+2f;
                float width=gate?.65f:2.6f;
                float height=gate?layout.MaxY-surface.Top+4.5f:.42f;
                var tile=new GameObject(gate?"Cửa chấn song":"Bệ phụ");
                tile.transform.SetParent(place.transform,false);
                tile.transform.position=new Vector3(x,surface.Top+(gate?0:.75f),0);
                tile.layer=Ground;
                var box=tile.AddComponent<BoxCollider2D>();
                box.size=new Vector2(width,height);box.offset=Vector2.up*height*.5f;
                int pieces=gate?Mathf.CeilToInt(height):1;
                float pieceHeight=height/pieces;
                for(int j=0;j<pieces;j++){
                    var sprite=structures[gate?2:0];
                    var panel=Visual(gate?"Đốt song":"Sàn nâng",sprite,tile.transform.position+Vector3.up*(pieceHeight*j),pieceHeight,unlit,2);
                    panel.transform.localScale=new Vector3(width/sprite.bounds.size.x,pieceHeight/sprite.bounds.size.y,1);
                    panel.transform.SetParent(tile.transform,true);
                }
                place.path=tile;tile.SetActive(gate);
                if(n==1){
                    place.mineLetter=Draw("Mảnh thư ở ròng rọc",art[3],2,4.05f,.65f,5);
                }
                if(n==4){
                    place.forgeVent=forgeVent;
                    var cold=Draw("Bệ nguội",structures[1],forgeVent!=null?forgeVent.transform.position.x-origin.x:0f,.9f,1);
                    cold.transform.localScale=new Vector3(2.5f/structures[1].bounds.size.x,.45f/structures[1].bounds.size.y,1);
                    cold.gameObject.layer=Ground;cold.gameObject.AddComponent<BoxCollider2D>();
                    place.cooled=cold.gameObject;cold.gameObject.SetActive(false);
                }
            }
            if(n==5){
                var plaque=place.echoes[2];
                var label=new GameObject("Biển tên Liên").AddComponent<TextMesh>();
                label.transform.SetParent(plaque.transform,false);label.transform.localPosition=Vector3.up*plaque.sprite.bounds.size.y*.55f;
                label.text="Liên";label.characterSize=.023f;label.fontSize=32;label.anchor=TextAnchor.MiddleCenter;
                label.GetComponent<MeshRenderer>().sortingOrder=6;place.nameplate=label.gameObject;
            }
            if(n==6){
                var seat=ChapterLayouts.All[n].Surface(ChapterLayouts.All[n].Exit.Surface);
                place.echoes[0].transform.position=new Vector3(seat.Right-4,seat.Top,0);
                place.windows=new SpriteRenderer[6];
                for(int i=0;i<6;i++){
                    var w=Draw("Cửa sổ "+(i+1),art[15],0,0,.65f,-1);
                    w.transform.position=new Vector3(seat.Right-8+i*1.25f,seat.Top+2.1f+(i%2)*.25f,0);
                    w.color=Color.gray;place.windows[i]=w;
                }
            }
            if(n==4||n==6)place.lantern=session.player.transform.Find("Lantern companion/Golden lantern").GetComponent<SpriteRenderer>();
        }
    }
}
#endif
