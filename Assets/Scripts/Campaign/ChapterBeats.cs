using UnityEngine;
using EchoesOfTheForgotten.Core;
using EchoesOfTheForgotten.Player;

namespace EchoesOfTheForgotten.Gameplay
{
    public sealed class ChapterBeat
    {
        public readonly string Surface, Hint, Loop, Step;
        public readonly LanternMode Mode;
        public readonly int Spell;
        public ChapterBeat(string surface,string hint,string sound,string step,int spell,LanternMode mode=LanternMode.MemoryVision)
        { Surface=surface; Hint=hint; Loop=sound; Step=step; Spell=spell; Mode=mode; }
    }
    public static class ChapterBeats
    {
        public static readonly ChapterBeat[] All={
            new ChapterBeat("entry","J thắp nấm · F bật đèn, Q chọn Ký ức","forest","wood",0),
            new ChapterBeat("echo_a","F bật đèn, Q chọn Ký ức để đếm bóng · K đánh thức thang nâng","mine","stone",1),
            new ChapterBeat("roof_a","F bật đèn, Q chọn Ký ức","water","wood",2),
            new ChapterBeat("saddle","U chắn gió · L tạo bậc băng · theo thư trắng","pass","snow",3),
            new ChapterBeat("basin","L làm nguội lỗ thoát hơi · I nhóm lò","forge","metal",4),
            new ChapterBeat("middle","O thắp đèn đọc · F bật đèn, Q chọn Linh hồn","library","wood",5,LanternMode.SpiritSight),
            new ChapterBeat("inner","P thắp ba đèn thành · F bật đèn, Q chọn Ký ức","keep","stone",6)
        };
        public static float Volume(bool music=false,bool step=false)
        {
            var audio=AudioManager.Instance;
            return audio.MasterVolume*(music?audio.MusicVolume:step?audio.SfxVolume:audio.AmbientVolume);
        }
    }
}
