using System;
using System.Collections.Generic;
using System.Text;

namespace ColorSortMaster.Gameplay
{
    public static class HintSolver
    {
        private struct SearchNode
        {
            public List<TubeData> Tubes;
            public int Moves;
            public float Priority;
            public int FirstSource;
            public int FirstTarget;
        }

        public static bool TryFindBestMove(
            IReadOnlyList<TubeData> currentTubes,
            out int sourceIndex,
            out int targetIndex,
            int maxNodes = 8000)
        {
            sourceIndex = -1;
            targetIndex = -1;

            if (currentTubes == null || WinConditionChecker.IsLevelComplete(currentTubes))
            {
                return false;
            }

            List<TubeData> start = CloneTubes(currentTubes);
            HashSet<string> visited = new HashSet<string> { CanonicalKey(start) };
            List<SearchNode> open = new List<SearchNode>
            {
                new SearchNode
                {
                    Tubes = start,
                    Moves = 0,
                    Priority = Heuristic(start),
                    FirstSource = -1,
                    FirstTarget = -1
                }
            };

            int nodes = 0;
            while (open.Count > 0 && nodes < maxNodes)
            {
                int bestIdx = 0;
                for (int k = 1; k < open.Count; k++)
                {
                    if (open[k].Priority < open[bestIdx].Priority) bestIdx = k;
                }

                SearchNode cur = open[bestIdx];
                open[bestIdx] = open[open.Count - 1];
                open.RemoveAt(open.Count - 1);
                nodes++;

                int n = cur.Tubes.Count;
                for (int i = 0; i < n; i++)
                {
                    TubeData src = cur.Tubes[i];
                    if (src.IsEmpty || src.IsCompletedUniform) continue;

                    bool usedEmptyTarget = false;
                    for (int j = 0; j < n; j++)
                    {
                        if (i == j) continue;
                        TubeData dst = cur.Tubes[j];
                        if (!MoveValidator.CanPour(src, dst)) continue;

                        if (dst.IsEmpty)
                        {
                            if (src.IsUniform) continue;
                            if (usedEmptyTarget) continue;
                            usedEmptyTarget = true;
                        }

                        List<TubeData> next = CloneTubes(cur.Tubes);
                        int amount = MoveValidator.CalculatePourAmount(next[i], next[j]);
                        int color = next[i].TopColor;
                        next[i].Pop(amount);
                        next[j].Push(color, amount);

                        string key = CanonicalKey(next);
                        if (!visited.Add(key)) continue;

                        int firstSrc = cur.FirstSource >= 0 ? cur.FirstSource : i;
                        int firstDst = cur.FirstTarget >= 0 ? cur.FirstTarget : j;

                        if (WinConditionChecker.IsLevelComplete(next))
                        {
                            sourceIndex = firstSrc;
                            targetIndex = firstDst;
                            return true;
                        }

                        open.Add(new SearchNode
                        {
                            Tubes = next,
                            Moves = cur.Moves + 1,
                            Priority = cur.Moves + 1 + Heuristic(next) * 1.5f,
                            FirstSource = firstSrc,
                            FirstTarget = firstDst
                        });
                    }
                }
            }

            // Fallback: pick any productive legal move (prefer merging same colors)
            for (int i = 0; i < currentTubes.Count; i++)
            {
                if (currentTubes[i].IsEmpty || currentTubes[i].IsCompletedUniform) continue;
                for (int j = 0; j < currentTubes.Count; j++)
                {
                    if (i == j || currentTubes[j].IsEmpty) continue;
                    if (MoveValidator.CanPour(currentTubes[i], currentTubes[j]))
                    {
                        sourceIndex = i;
                        targetIndex = j;
                        return true;
                    }
                }
            }

            for (int i = 0; i < currentTubes.Count; i++)
            {
                if (currentTubes[i].IsEmpty || currentTubes[i].IsUniform) continue;
                for (int j = 0; j < currentTubes.Count; j++)
                {
                    if (i != j && MoveValidator.CanPour(currentTubes[i], currentTubes[j]))
                    {
                        sourceIndex = i;
                        targetIndex = j;
                        return true;
                    }
                }
            }

            return false;
        }

        private static List<TubeData> CloneTubes(IReadOnlyList<TubeData> tubes)
        {
            List<TubeData> copy = new List<TubeData>(tubes.Count);
            for (int i = 0; i < tubes.Count; i++)
            {
                copy.Add(tubes[i].Clone());
            }
            return copy;
        }

        private static float Heuristic(IReadOnlyList<TubeData> tubes)
        {
            float score = 0f;
            for (int i = 0; i < tubes.Count; i++)
            {
                TubeData t = tubes[i];
                if (t.IsEmpty) continue;
                for (int u = 1; u < t.Units.Count; u++)
                {
                    if (t.Units[u] != t.Units[u - 1]) score += 2f;
                }
                if (!t.IsUniform) score += 1f;
            }
            return score;
        }

        private static string CanonicalKey(IReadOnlyList<TubeData> tubes)
        {
            string[] parts = new string[tubes.Count];
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < tubes.Count; i++)
            {
                sb.Clear();
                IReadOnlyList<int> units = tubes[i].Units;
                for (int u = 0; u < units.Count; u++)
                {
                    if (u > 0) sb.Append(',');
                    sb.Append(units[u]);
                }
                parts[i] = sb.ToString();
            }
            Array.Sort(parts, StringComparer.Ordinal);
            return string.Join("|", parts);
        }
    }
}
