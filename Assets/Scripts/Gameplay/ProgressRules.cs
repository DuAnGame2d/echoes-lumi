using System.Collections.Generic;
using EchoesOfTheForgotten.Data;
namespace EchoesOfTheForgotten.Gameplay
{
    public static class ProgressRules
    {
        public static bool IsValidPosition(float x, float y, float z)
        {
            return !float.IsNaN(x) && !float.IsInfinity(x) &&
                   !float.IsNaN(y) && !float.IsInfinity(y) &&
                   !float.IsNaN(z) && !float.IsInfinity(z) &&
                   x >= -10 && x <= MaximumX() && y >= -5 && y <= MaximumY() && System.Math.Abs(z) < 1;
        }
        static float MaximumX()
        {
            float max=90;
            foreach(var layout in ChapterLayouts.All)max=System.Math.Max(max,layout.MaxX);
            return max+1;
        }
        static float MaximumY()
        {
            float max=20;
            foreach(var layout in ChapterLayouts.All)max=System.Math.Max(max,layout.MaxY+3);
            return max;
        }
        public static bool CanOpenGate(ISet<string> collected, MemoryFragment[] catalog, bool solved)
        {
            if (!solved || collected == null || catalog == null || catalog.Length == 0) return false;
            foreach (var m in catalog) if (m == null || !collected.Contains(m.MemoryId)) return false;
            return true;
        }
    }
}
