using System;
using System.Collections.Generic;
using UnityEngine;

namespace Scripts.Data.Conflict
{
    [Serializable]
    public sealed class ConflictMatrix
    {
        [SerializeField] private int size;
        [SerializeField] private bool[] cells = Array.Empty<bool>();

        public int Size => size;
        public bool IsValid
        {
            get
            {
                if (size < 0 || cells == null || cells.Length != (long)size * size)
                    return false;
                for (int a = 0; a < size; a++)
                {
                    if (cells[a * size + a])
                        return false;
                    for (int b = a + 1; b < size; b++)
                        if (cells[a * size + b] != cells[b * size + a])
                            return false;
                }
                return true;
            }
        }

        public bool IsIncompatible(int first, int second)
        {
            if (!Contains(first) || !Contains(second) || first == second)
                return false;
            int index = first * size + second;
            return cells != null && index < cells.Length && cells[index];
        }

        public void SetIncompatible(int first, int second, bool incompatible)
        {
            if (!Contains(first) || !Contains(second) || first == second)
                return;
            EnsureSize(size);
            cells[first * size + second] = incompatible;
            cells[second * size + first] = incompatible;
        }

        public void EnsureSize(int newSize)
        {
            newSize = Math.Max(0, newSize);
            if (newSize == size && cells != null && cells.Length == (long)size * size)
                return;
            var resized = new bool[checked(newSize * newSize)];
            int retained = Math.Min(size, newSize);
            for (int a = 0; a < retained; a++)
                for (int b = a + 1; b < retained; b++)
                    resized[a * newSize + b] = resized[b * newSize + a] = IsIncompatible(a, b);
            size = newSize;
            cells = resized;
        }

        public ConflictMatrix Remap(IReadOnlyList<int> oldIndices)
        {
            var result = new ConflictMatrix();
            result.EnsureSize(oldIndices.Count);
            for (int a = 0; a < oldIndices.Count; a++)
                for (int b = a + 1; b < oldIndices.Count; b++)
                    result.SetIncompatible(a, b, IsIncompatible(oldIndices[a], oldIndices[b]));
            return result;
        }

        public void Clear()
        {
            if (cells != null)
                Array.Clear(cells, 0, cells.Length);
        }

        public ConflictMatrix Clone()
        {
            return new ConflictMatrix { size = size, cells = cells == null ? null : (bool[])cells.Clone() };
        }

        private bool Contains(int index) => index >= 0 && index < size;
    }
}
