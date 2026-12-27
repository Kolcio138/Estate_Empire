using System;

namespace EstateEmpire.Core
{
    /// <summary>Diagonal wall inside one square. Slash is "/", Backslash is "\".</summary>
    public enum Diagonal { None, Slash, Backslash }

    /// <summary>
    /// Wall data for one floor. x grows to the right, y grows upwards.
    /// Square (x, y) has its lower-left corner at point (x, y). 1 square = 1 m x 1 m.
    /// </summary>
    public class FloorGrid
    {
        public int Width { get; }
        public int Height { get; }

        private readonly bool[,] horizontal; // [x, y]: wall from point (x, y) to (x+1, y)
        private readonly bool[,] vertical;   // [x, y]: wall from point (x, y) to (x, y+1)
        private readonly Diagonal[,] diagonals;

        public FloorGrid(int width, int height)
        {
            if (width <= 0) throw new ArgumentOutOfRangeException(nameof(width));
            if (height <= 0) throw new ArgumentOutOfRangeException(nameof(height));
            Width = width;
            Height = height;
            horizontal = new bool[width, height + 1];
            vertical = new bool[width + 1, height];
            diagonals = new Diagonal[width, height];
        }

        public bool HasHorizontalWall(int x, int y) => horizontal[x, y];
        public bool HasVerticalWall(int x, int y) => vertical[x, y];
        public Diagonal GetDiagonal(int x, int y) => diagonals[x, y];

        public void SetHorizontalWall(int x, int y, bool present) => horizontal[x, y] = present;
        public void SetVerticalWall(int x, int y, bool present) => vertical[x, y] = present;

        /// <summary>At most one diagonal per square: setting one replaces the other.</summary>
        public void SetDiagonal(int x, int y, Diagonal diagonal) => diagonals[x, y] = diagonal;
    }
}
