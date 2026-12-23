using System;
using System.Collections.Generic;

namespace ColorSortMaster.Data
{
    [Serializable]
    public class LevelDatabaseJson
    {
        public List<LevelDefinition> levels = new List<LevelDefinition>();
    }

    [Serializable]
    public class LevelDefinition
    {
        public int levelNumber;
        public string difficulty;
        public int capacity = 4;
        public int minMoves;
        public int parMoves;
        public List<TubeDefinition> tubes = new List<TubeDefinition>();
    }

    [Serializable]
    public class TubeDefinition
    {
        // Ordered bottom (index 0) to top (last index)
        public List<int> units = new List<int>();
    }

    [Serializable]
    public struct MoveRecord
    {
        public int sourceIndex;
        public int targetIndex;
        public int colorId;
        public int amount;

        public MoveRecord(int sourceIndex, int targetIndex, int colorId, int amount)
        {
            this.sourceIndex = sourceIndex;
            this.targetIndex = targetIndex;
            this.colorId = colorId;
            this.amount = amount;
        }
    }
}
