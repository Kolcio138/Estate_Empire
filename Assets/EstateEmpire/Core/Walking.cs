using System;
using System.Collections.Generic;

namespace EstateEmpire.Core
{
    public struct Spot
    {
        public readonly int X;
        public readonly int Y;
        public readonly Side Side;

        public Spot(int x, int y, Side side)
        {
            X = x;
            Y = y;
            Side = side;
        }
    }

    /// <summary>Shortest walk between square quarters: through doors, never through walls.</summary>
    public static class Walking
    {
        /// <summary>
        /// Walks from the nearest quarter matching isStart to the goal, staying in this
        /// apartment (and any others named) and public space. Null if there is no way.
        /// </summary>
        public static List<Spot> Path(FloorGrid grid, int unit, Func<Spot, bool> isStart, Spot goal,
            int also = 0, int andAlso = 0)
        {
            // Searches backwards from the goal, so following "next" leads there.
            var next = new Dictionary<Spot, Spot> { [goal] = goal };
            var open = new Queue<Spot>();
            open.Enqueue(goal);

            while (open.Count > 0)
            {
                Spot s = open.Dequeue();
                if (isStart(s))
                {
                    var path = new List<Spot> { s };
                    while (!s.Equals(goal)) path.Add(s = next[s]);
                    return path;
                }

                foreach (Spot n in Neighbours(grid, s))
                {
                    int owner = grid.GetUnit(n.X, n.Y, n.Side);
                    if ((owner != 0 && owner != unit && owner != also && owner != andAlso)
                        || next.ContainsKey(n)) continue;
                    next[n] = s;
                    open.Enqueue(n);
                }
            }
            return null;
        }

        private static IEnumerable<Spot> Neighbours(FloorGrid grid, Spot s)
        {
            int x = s.X, y = s.Y;
            Diagonal d = grid.GetDiagonal(x, y);
            bool doorInDiagonal = grid.GetDiagonalOpening(x, y) == Opening.Door;

            // The two other quarters of the same square that touch this one.
            bool vertical = s.Side == Side.North || s.Side == Side.South;
            Side a = vertical ? Side.East : Side.North;
            Side b = vertical ? Side.West : Side.South;
            foreach (Side other in new[] { a, b })
            {
                // "/" separates North+West from East+South; "\" separates North+East from West+South.
                bool northOrSouth = s.Side == Side.North || other == Side.North;
                bool eastSide = s.Side == Side.East || other == Side.East;
                Diagonal blocker = northOrSouth == eastSide ? Diagonal.Slash : Diagonal.Backslash;
                if (d != blocker || doorInDiagonal) yield return new Spot(x, y, other);
            }

            Edge e = s.Side == Side.North ? new Edge(true, x, y + 1)
                : s.Side == Side.South ? new Edge(true, x, y)
                : s.Side == Side.East ? new Edge(false, x + 1, y)
                : new Edge(false, x, y);
            if (grid.HasWall(e) && grid.GetOpening(e) != Opening.Door) yield break;

            if (s.Side == Side.North && y + 1 < grid.Height) yield return new Spot(x, y + 1, Side.South);
            if (s.Side == Side.South && y > 0) yield return new Spot(x, y - 1, Side.North);
            if (s.Side == Side.East && x + 1 < grid.Width) yield return new Spot(x + 1, y, Side.West);
            if (s.Side == Side.West && x > 0) yield return new Spot(x - 1, y, Side.East);
        }
    }
}
