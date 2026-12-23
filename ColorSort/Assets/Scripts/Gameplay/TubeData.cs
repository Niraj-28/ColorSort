using System.Collections.Generic;

namespace ColorSortMaster.Gameplay
{
    public class TubeData
    {
        public int Capacity { get; }
        private readonly List<int> _units;

        public IReadOnlyList<int> Units => _units;
        public int Count => _units.Count;
        public bool IsEmpty => _units.Count == 0;
        public bool IsFull => _units.Count >= Capacity;
        public int AvailableSpace => Capacity - _units.Count;

        public int TopColor => _units.Count > 0 ? _units[_units.Count - 1] : -1;

        public int TopColorCount
        {
            get
            {
                if (_units.Count == 0) return 0;
                int top = _units[_units.Count - 1];
                int count = 0;
                for (int i = _units.Count - 1; i >= 0; i--)
                {
                    if (_units[i] == top) count++;
                    else break;
                }
                return count;
            }
        }

        public bool IsUniform
        {
            get
            {
                if (_units.Count == 0) return true;
                int first = _units[0];
                for (int i = 1; i < _units.Count; i++)
                {
                    if (_units[i] != first) return false;
                }
                return true;
            }
        }

        public bool IsCompletedUniform => IsFull && IsUniform;

        public TubeData(int capacity, IEnumerable<int> initialUnits = null)
        {
            Capacity = capacity > 0 ? capacity : 4;
            _units = initialUnits != null ? new List<int>(initialUnits) : new List<int>(Capacity);
        }

        public TubeData Clone()
        {
            return new TubeData(Capacity, _units);
        }

        public void Push(int colorId, int amount)
        {
            for (int i = 0; i < amount && _units.Count < Capacity; i++)
            {
                _units.Add(colorId);
            }
        }

        public void Pop(int amount)
        {
            for (int i = 0; i < amount && _units.Count > 0; i++)
            {
                _units.RemoveAt(_units.Count - 1);
            }
        }
    }
}
