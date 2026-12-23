using System.Collections.Generic;
using ColorSortMaster.Data;

namespace ColorSortMaster.Gameplay
{
    public class PourManager
    {
        private readonly List<TubeData> _tubes = new List<TubeData>();
        private readonly Stack<MoveRecord> _history = new Stack<MoveRecord>();

        public IReadOnlyList<TubeData> Tubes => _tubes;
        public int MoveCount { get; private set; }
        public int UndosUsed { get; private set; }
        public bool CanUndo => _history.Count > 0;

        public void Initialize(LevelDefinition level)
        {
            _tubes.Clear();
            _history.Clear();
            MoveCount = 0;
            UndosUsed = 0;

            if (level == null || level.tubes == null) return;

            int cap = level.capacity > 0 ? level.capacity : 4;
            for (int i = 0; i < level.tubes.Count; i++)
            {
                _tubes.Add(new TubeData(cap, level.tubes[i].units));
            }
        }

        public bool CanPour(int sourceIndex, int targetIndex)
        {
            if (!IsValidIndex(sourceIndex) || !IsValidIndex(targetIndex)) return false;
            return MoveValidator.CanPour(_tubes[sourceIndex], _tubes[targetIndex]);
        }

        public bool TryPour(int sourceIndex, int targetIndex, out MoveRecord record)
        {
            record = default;
            if (!IsValidIndex(sourceIndex) || !IsValidIndex(targetIndex)) return false;

            TubeData src = _tubes[sourceIndex];
            TubeData dst = _tubes[targetIndex];
            int amount = MoveValidator.CalculatePourAmount(src, dst);
            if (amount <= 0) return false;

            int colorId = src.TopColor;
            src.Pop(amount);
            dst.Push(colorId, amount);

            record = new MoveRecord(sourceIndex, targetIndex, colorId, amount);
            _history.Push(record);
            MoveCount++;
            return true;
        }

        public bool TryUndo(out MoveRecord undoneRecord)
        {
            undoneRecord = default;
            if (_history.Count == 0) return false;

            MoveRecord last = _history.Pop();
            _tubes[last.targetIndex].Pop(last.amount);
            _tubes[last.sourceIndex].Push(last.colorId, last.amount);

            UndosUsed++;
            if (MoveCount > 0) MoveCount--;
            undoneRecord = last;
            return true;
        }

        public bool IsLevelComplete()
        {
            return WinConditionChecker.IsLevelComplete(_tubes);
        }

        public int ComputeStars(LevelDefinition level)
        {
            int par = level != null && level.parMoves > 0 ? level.parMoves : 12;
            if (MoveCount <= par && UndosUsed == 0) return 3;
            if (MoveCount <= par + 4) return 2;
            return 1;
        }

        private bool IsValidIndex(int index)
        {
            return index >= 0 && index < _tubes.Count;
        }
    }
}
