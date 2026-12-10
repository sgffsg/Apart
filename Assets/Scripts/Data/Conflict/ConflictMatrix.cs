using System;
using UnityEngine;

namespace Scripts.Data.Conflict
{
    [Serializable]
    public sealed class ConflictMatrix
    {
        [SerializeField] private int size;
        [SerializeField] private bool[] cells = Array.Empty<bool>();

        public int Size => size;

        public void EnsureSize(int newSize)
        {
            if (newSize < 0)
            {
                newSize = 0;
            }

            if (size == newSize && cells != null)
            {
                return;
            }

            bool[] oldCells = cells;
            int oldSize = size;

            size = newSize;
            cells = new bool[size * size];

            if (oldCells == null)
            {
                return;
            }

            for (int a = 0; a < oldSize && a < size; a++)
            {
                for (int b = 0; b < oldSize && b < size; b++)
                {
                    if (oldCells[a * oldSize + b])
                    {
                        cells[a * size + b] = true;
                    }
                }
            }
        }
        
        public bool IsIncompatible(int a, int b)
        {
            if (a == b)
            {
                return false;
            }

            if (a < 0 || b < 0 || a >= size || b >= size)
            {
                return false;
            }

            return cells[a * size + b];
        }

        public void SetIncompatible(int a, int b, bool incompatible)
        {
            if (a == b)
            {
                return;
            }

            if (a < 0 || b < 0 || a >= size || b >= size)
            {
                return;
            }

            cells[a * size + b] = incompatible;
            cells[b * size + a] = incompatible;
        }

        public void Clear()
        {
            if (cells == null)
            {
                return;
            }

            for (int i = 0; i < cells.Length; i++)
            {
                cells[i] = false;
            }
        }

        public ConflictMatrix Clone()
        {
            var copy = new ConflictMatrix();
            copy.size = size;

            if (cells != null)
            {
                copy.cells = new bool[cells.Length];
                for (var i = 0; i < cells.Length; i++)
                {
                    copy.cells[i] = cells[i];
                }
            }
            else
            {
                copy.cells = Array.Empty<bool>();
            }

            return copy;
        }
    }
}