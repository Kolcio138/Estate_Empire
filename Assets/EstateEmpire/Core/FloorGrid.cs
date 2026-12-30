using System;
using System.Collections.Generic;

namespace EstateEmpire.Core
{
    /// <summary>Diagonal wall inside one square. Slash is "/", Backslash is "\".</summary>
    public enum Diagonal { None, Slash, Backslash }

    /// <summary>Something cut into a straight wall. The wall still separates rooms.</summary>
    public enum Opening { None, Door, Window }

    /// <summary>A use for part of a room. Needs no walls.</summary>
    public enum Zone { None, Kitchen, Dining, Living, Common }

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

        private readonly Opening[,] horizontalOpenings;
        private readonly Opening[,] verticalOpenings;

        private readonly Zone[,,] zones; // one per square quarter, so diagonals work

        private readonly Opening[,] diagonalOpenings;

        private readonly int[,,] units; // apartment number per square quarter, 0 = none

        private readonly List<Furniture> furniture = new List<Furniture>();

        public IReadOnlyList<Furniture> Furniture => furniture;

        /// <summary>Does not check the rules; see FurnitureRules.WhyNot.</summary>
        public void AddFurniture(Furniture item) => furniture.Add(item);
        public void RemoveFurniture(Furniture item) => furniture.Remove(item);

        /// <summary>Squares with stairs. People can reach the outside from a corridor that has one.</summary>
        public List<(int x, int y)> Stairs { get; } = new List<(int x, int y)>();

        public RoomClasses Classes { get; }

        public FloorGrid(int width, int height)
        {
            if (width <= 0) throw new ArgumentOutOfRangeException(nameof(width));
            if (height <= 0) throw new ArgumentOutOfRangeException(nameof(height));
            Width = width;
            Height = height;
            horizontal = new bool[width, height + 1];
            vertical = new bool[width + 1, height];
            diagonals = new Diagonal[width, height];
            zones = new Zone[width, height, 4];
            diagonalOpenings = new Opening[width, height];
            Classes = new RoomClasses(this);
            units = new int[width, height, 4];
            horizontalOpenings = new Opening[width, height + 1];
            verticalOpenings = new Opening[width + 1, height];
        }

        public bool HasHorizontalWall(int x, int y) => horizontal[x, y];
        public bool HasVerticalWall(int x, int y) => vertical[x, y];
        public Diagonal GetDiagonal(int x, int y) => diagonals[x, y];

        public void SetHorizontalWall(int x, int y, bool present)
        {
            horizontal[x, y] = present;
            if (present) return;
            horizontalOpenings[x, y] = Opening.None;
            soundproof.Remove((true, x, y));
        }

        public void SetVerticalWall(int x, int y, bool present)
        {
            vertical[x, y] = present;
            if (present) return;
            verticalOpenings[x, y] = Opening.None;
            soundproof.Remove((false, x, y));
        }

        public Zone GetZone(int x, int y, Side side) => zones[x, y, (int)side];
        public void SetZone(int x, int y, Side side, Zone zone) => zones[x, y, (int)side] = zone;

        public int GetUnit(int x, int y, Side side) => units[x, y, (int)side];
        public void SetUnit(int x, int y, Side side, int id) => units[x, y, (int)side] = id;

        private readonly HashSet<(bool, int, int)> soundproof = new HashSet<(bool, int, int)>();

        public bool IsSoundproof(Edge e) => soundproof.Contains((e.Horizontal, e.X, e.Y));

        /// <summary>Does nothing if there is no wall to line.</summary>
        public void SetSoundproof(Edge e, bool on)
        {
            if (on && HasWall(e)) soundproof.Add((e.Horizontal, e.X, e.Y));
            else soundproof.Remove((e.Horizontal, e.X, e.Y));
        }

        public bool HasWall(Edge e) => e.Horizontal ? horizontal[e.X, e.Y] : vertical[e.X, e.Y];

        public Opening GetOpening(Edge e) =>
            e.Horizontal ? horizontalOpenings[e.X, e.Y] : verticalOpenings[e.X, e.Y];

        /// <summary>Does nothing and returns false if there is no wall to cut into.</summary>
        public bool SetOpening(Edge e, Opening opening)
        {
            if (!HasWall(e)) return false;
            if (e.Horizontal) horizontalOpenings[e.X, e.Y] = opening;
            else verticalOpenings[e.X, e.Y] = opening;
            return true;
        }

        /// <summary>At most one diagonal per square: setting one replaces the other.</summary>
        public void SetDiagonal(int x, int y, Diagonal diagonal)
        {
            diagonals[x, y] = diagonal;
            if (diagonal == Diagonal.None) diagonalOpenings[x, y] = Opening.None;
        }

        public Opening GetDiagonalOpening(int x, int y) => diagonalOpenings[x, y];

        /// <summary>Does nothing and returns false if the square has no diagonal wall.</summary>
        public bool SetDiagonalOpening(int x, int y, Opening opening)
        {
            if (diagonals[x, y] == Diagonal.None) return false;
            diagonalOpenings[x, y] = opening;
            return true;
        }
    }
}
