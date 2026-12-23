using UnityEngine;

namespace ColorSortMaster.Gameplay
{
    public static class MoveValidator
    {
        public static bool CanPour(TubeData source, TubeData target)
        {
            if (source == null || target == null) return false;
            if (source == target) return false;
            if (source.IsEmpty) return false;
            if (target.IsFull) return false;
            if (target.IsEmpty) return true;
            return source.TopColor == target.TopColor;
        }

        public static int CalculatePourAmount(TubeData source, TubeData target)
        {
            if (!CanPour(source, target)) return 0;
            return Mathf.Min(source.TopColorCount, target.AvailableSpace);
        }
    }
}
