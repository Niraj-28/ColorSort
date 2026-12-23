using System.Collections.Generic;

namespace ColorSortMaster.Gameplay
{
    public static class WinConditionChecker
    {
        public static bool IsLevelComplete(IReadOnlyList<TubeData> tubes)
        {
            if (tubes == null || tubes.Count == 0) return false;

            bool hasAnyLiquid = false;
            for (int i = 0; i < tubes.Count; i++)
            {
                TubeData tube = tubes[i];
                if (tube.IsEmpty) continue;
                hasAnyLiquid = true;
                if (!tube.IsCompletedUniform) return false;
            }

            return hasAnyLiquid;
        }

        public static bool HasAnyValidMove(IReadOnlyList<TubeData> tubes)
        {
            if (tubes == null) return false;

            for (int i = 0; i < tubes.Count; i++)
            {
                for (int j = 0; j < tubes.Count; j++)
                {
                    if (i == j) continue;
                    if (MoveValidator.CanPour(tubes[i], tubes[j]))
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
}
