#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEngine;
using EchoesOfTheForgotten.Gameplay;
using EchoesOfTheForgotten.Environment;

namespace EchoesOfTheForgotten.Editor
{
    public static class LayoutValidation
    {
        public static void CheckScene(GameSession session,GameObject[] roots,Action<bool,string> check)
        {
            var layout=ChapterLayouts.All[session.stage];
            string prefix=session.Story.Scene+" layout: ";
            var world=roots.First(r=>r.name==session.Story.Title && r.GetComponentsInChildren<BoxCollider2D>(true).Length>0);
            var tiles=world.GetComponentsInChildren<BoxCollider2D>(true);
            foreach(var surface in layout.Surfaces)
            {
                var pieces=tiles.Where(t=>t.name==surface.Id||t.name.StartsWith(surface.Id+" · ",StringComparison.Ordinal)).OrderBy(t=>t.transform.position.x).ToArray();
                int expected=surface.Kind==SurfaceKind.Solid?Mathf.CeilToInt(surface.Width/4):1;
                check(pieces.Length==expected,prefix+surface.Id+" tile count");
                float left=surface.Left;
                foreach(var tile in pieces)
                {
                    check(Mathf.Abs(tile.transform.position.x-tile.size.x*.5f-left)<.01f &&
                        Mathf.Abs(tile.transform.position.y+tile.size.y*.5f-surface.Top)<.01f,
                        prefix+surface.Id+" collider top and seam");
                    left+=tile.size.x;
                }
                check(Mathf.Abs(left-surface.Right)<.01f,prefix+surface.Id+" right edge");
                if(surface.Id.StartsWith("secret_",StringComparison.Ordinal) || surface.Id.StartsWith("upper_",StringComparison.Ordinal))
                {
                    foreach(var tile in pieces)
                        check(2.3f-tile.size.y>=1.7f+.15f,prefix+surface.Id+" head clearance");
                }
                if(surface.Kind==SurfaceKind.Memory||surface.Kind==SurfaceKind.Spirit)
                    check(pieces[0].GetComponentInChildren<HiddenObject>()!=null,prefix+surface.Id+" reveal component");
            }
            if(session.stage==2){
                var harbor=roots.SelectMany(r=>r.GetComponentsInChildren<BellTownHarbor>(true)).Single();
                var parts=new[]{ChapterLayouts.HarborShore,ChapterLayouts.HarborIce,ChapterLayouts.HarborBoat};
                var names=new[]{"Bờ dưới mái","Băng tạm","Bến thuyền"};
                for(int i=0;i<parts.Length;i++){
                    var col=harbor.transform.Find(names[i]).GetComponent<BoxCollider2D>();
                    check(Mathf.Abs(col.transform.position.x-parts[i].Center)<.01f && Mathf.Abs(col.size.x-parts[i].Width)<.01f &&
                    Mathf.Abs(col.transform.position.y+col.offset.y+col.size.y*.5f-parts[i].Top)<.01f,prefix+names[i]);
                }
            }
            foreach(var room in ChapterLayouts.Rooms[session.stage])
            {
                check(room.Platforms.Length==5,prefix+room.Title+" room platforms");
                LayoutSurface previous=null;
                foreach(string id in room.Platforms)
                {
                    var current=layout.Surface(id);
                    if(previous!=null)
                        check(current.Left-previous.Right<=1.6f &&
                            current.Top-previous.Top<=1.6f,prefix+room.Title+" jump clearance");
                    previous=current;
                }
                check(layout.Surface(room.Secret).Top-previous.Top<=2.4f,prefix+room.Title+" optional shelf");
                foreach(var hazard in layout.Hazards.Where(h=>room.Platforms.Contains(h.At.Surface)))
                {
                    var surface=layout.Surface(hazard.At.Surface);
                    float halfWidth=LayoutHazard.RoomHitHalfWidth;
                    check(hazard.At.X-halfWidth-surface.Left>=1.5f &&
                        surface.Right-hazard.At.X-halfWidth>=1.5f,prefix+surface.Id+" trap landing clearance");
                    check(Mathf.Abs(hazard.At.X-surface.Center)-halfWidth>=1.7f,prefix+surface.Id+" trap station clearance");
                }
            }
            check(roots.SelectMany(r=>r.GetComponentsInChildren<ChapterRoomTrial>(true)).Count()==3,
                prefix+"three room trials");
            var traps=roots.SelectMany(r=>r.GetComponentsInChildren<StageHazard>(true)).ToArray();
            check(traps.Length==layout.Hazards.Length,prefix+" trap count");
            string trapTheme=ChapterBeats.All[session.stage].Loop;
            foreach(var trap in traps)
            {
                check(trap.warnClip!=null && trap.warnClip.name==trapTheme+"_warn" &&
                    Mathf.Abs(trap.warnClip.length-.4f)<.02f,prefix+trap.name+" warning audio");
                check(trap.burstClip!=null && trap.burstClip.name==trapTheme+"_burst" &&
                    Mathf.Abs(trap.burstClip.length-.8f)<.02f,prefix+trap.name+" burst audio");
            }
            var checkpoints=roots.SelectMany(r=>r.GetComponentsInChildren<Checkpoint>(true)).ToArray();
            check(checkpoints.Length==layout.Checkpoints.Length,prefix+"checkpoint count");
            foreach(var point in layout.Checkpoints)
            {
                var cp=checkpoints.Single(c=>c.CheckpointId=="ch"+(session.stage+1)+"_"+point.Suffix);
                float floor=layout.Surface(point.At.Surface).Top;
                check(Vector3.Distance(cp.RespawnPosition,new Vector3(point.At.X,floor+.9f,0))<.01f,prefix+"safe spawn "+point.Suffix);
                check(ProgressRules.IsValidPosition(cp.RespawnPosition.x,cp.RespawnPosition.y,cp.RespawnPosition.z),prefix+"save range "+point.Suffix);
            }
            for(int slot=0;slot<layout.Encounters.Length;slot++)
            {
                var authored=layout.Encounters[slot];var foe=session.foes[slot];
                var floor=layout.Surface(authored.At.Surface);
                if(slot==2)check(foe.poses!=null && foe.poses.Length==6 && foe.poses.All(frame=>frame!=null) &&
                    foe.poses.Distinct().Count()==6,prefix+"six unique boss poses");
                else check(foe.poses!=null && foe.poses.Length==CampaignFoe.RegularFrameCount &&
                    foe.poses.All(frame=>frame!=null),prefix+"regular enemy animation "+slot);
                check(Vector3.Distance(foe.transform.position,new Vector3(authored.At.X,floor.Top,0))<.01f &&
                    Mathf.Abs(foe.left-authored.Left)<.01f && Mathf.Abs(foe.right-authored.Right)<.01f,
                    prefix+"patrol and loot "+slot);
            }
            var gate=roots.SelectMany(r=>r.GetComponentsInChildren<ExitGate>(true)).Single();
            check(Vector3.Distance(gate.transform.position,new Vector3(layout.Exit.X,layout.Surface(layout.Exit.Surface).Top,0))<.01f,prefix+"exit position");
            var camera=roots.SelectMany(r=>r.GetComponentsInChildren<FollowCamera>(true)).Single();
            check(Mathf.Abs(camera.minY-(layout.MinY+2.7f))<.01f && Mathf.Abs(camera.maxY-(layout.MaxY+2.7f))<.01f &&
                Mathf.Abs(camera.minX-(layout.MinX+8))<.01f && Mathf.Abs(camera.maxX-(layout.MaxX-8))<.01f,prefix+"camera bounds");
        }
    }
}
#endif
