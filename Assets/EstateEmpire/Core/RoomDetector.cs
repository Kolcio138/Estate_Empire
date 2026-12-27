using System.Collections.Generic;

namespace EstateEmpire.Core
{
    /// <summary>One quarter of a square: the triangle touching that side.</summary>
    public enum Side { North, East, South, West }

    public class Room
    {
        public int TriangleCount { get; internal set; }

        /// <summary>Floor area in square metres.</summary>
        public float Area => TriangleCount * 0.25f;
    }

    public class RoomMap
    {
        private readonly int[,,] ids;

        public IReadOnlyList<Room> Rooms { get; }

        internal RoomMap(int[,,] ids, List<Room> rooms)
        {
            this.ids = ids;
            Rooms = rooms;
        }

        /// <summary>Index into Rooms, or -1 if this triangle is not inside a room.</summary>
        public int RoomIndexAt(int x, int y, Side side) => ids[x, y, (int)side];
    }

    /// <summary>
    /// Splits every square into four triangles and flood-fills between them.
    /// Anything reachable from beyond the grid is outside; every other connected area is a room.
    /// </summary>
    public static class RoomDetector
    {
        private const int Unvisited = -2;
        private const int Outside = -1;

        private readonly struct Triangle
        {
            public readonly int X;
            public readonly int Y;
            public readonly Side Side;

            public Triangle(int x, int y, Side side)
            {
                X = x;
                Y = y;
                Side = side;
            }
        }

        public static RoomMap Detect(FloorGrid grid)
        {
            var ids = new int[grid.Width, grid.Height, 4];
            for (int x = 0; x < grid.Width; x++)
                for (int y = 0; y < grid.Height; y++)
                    for (int s = 0; s < 4; s++)
                        ids[x, y, s] = Unvisited;

            // Outside first: start from every border edge that has no wall.
            for (int x = 0; x < grid.Width; x++)
            {
                if (!grid.HasHorizontalWall(x, 0))
                    Fill(grid, ids, new Triangle(x, 0, Side.South), Outside);
                if (!grid.HasHorizontalWall(x, grid.Height))
                    Fill(grid, ids, new Triangle(x, grid.Height - 1, Side.North), Outside);
            }
            for (int y = 0; y < grid.Height; y++)
            {
                if (!grid.HasVerticalWall(0, y))
                    Fill(grid, ids, new Triangle(0, y, Side.West), Outside);
                if (!grid.HasVerticalWall(grid.Width, y))
                    Fill(grid, ids, new Triangle(grid.Width - 1, y, Side.East), Outside);
            }

            var rooms = new List<Room>();
            for (int x = 0; x < grid.Width; x++)
                for (int y = 0; y < grid.Height; y++)
                    for (int s = 0; s < 4; s++)
                    {
                        if (ids[x, y, s] != Unvisited) continue;
                        int count = Fill(grid, ids, new Triangle(x, y, (Side)s), rooms.Count);
                        rooms.Add(new Room { TriangleCount = count });
                    }

            return new RoomMap(ids, rooms);
        }

        private static int Fill(FloorGrid grid, int[,,] ids, Triangle start, int id)
        {
            var open = new Stack<Triangle>();
            int count = 0;

            void Visit(int x, int y, Side side)
            {
                if (ids[x, y, (int)side] != Unvisited) return;
                ids[x, y, (int)side] = id;
                count++;
                open.Push(new Triangle(x, y, side));
            }

            Visit(start.X, start.Y, start.Side);

            while (open.Count > 0)
            {
                Triangle t = open.Pop();
                int x = t.X, y = t.Y;
                Diagonal d = grid.GetDiagonal(x, y);

                // Neighbours inside the same square, unless the diagonal separates them.
                // "/" separates North+West from East+South.
                // "\" separates North+East from West+South.
                switch (t.Side)
                {
                    case Side.North:
                        if (d != Diagonal.Slash) Visit(x, y, Side.East);
                        if (d != Diagonal.Backslash) Visit(x, y, Side.West);
                        if (y + 1 < grid.Height && !grid.HasHorizontalWall(x, y + 1))
                            Visit(x, y + 1, Side.South);
                        break;
                    case Side.South:
                        if (d != Diagonal.Slash) Visit(x, y, Side.West);
                        if (d != Diagonal.Backslash) Visit(x, y, Side.East);
                        if (y > 0 && !grid.HasHorizontalWall(x, y))
                            Visit(x, y - 1, Side.North);
                        break;
                    case Side.East:
                        if (d != Diagonal.Slash) Visit(x, y, Side.North);
                        if (d != Diagonal.Backslash) Visit(x, y, Side.South);
                        if (x + 1 < grid.Width && !grid.HasVerticalWall(x + 1, y))
                            Visit(x + 1, y, Side.West);
                        break;
                    case Side.West:
                        if (d != Diagonal.Slash) Visit(x, y, Side.South);
                        if (d != Diagonal.Backslash) Visit(x, y, Side.North);
                        if (x > 0 && !grid.HasVerticalWall(x, y))
                            Visit(x - 1, y, Side.East);
                        break;
                }
            }

            return count;
        }
    }
}
