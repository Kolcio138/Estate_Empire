using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace EstateEmpire.Core
{
    /// <summary>
    /// A copied rectangle of a floor: walls, doors, windows, zones, room types and furniture.
    /// A blueprint is simply a small FloorGrid. Apartment numbers are not copied.
    /// </summary>
    public static class Blueprints
    {
        private static readonly Side[] Sides = { Side.North, Side.East, Side.South, Side.West };

        /// <summary>Copies the squares from (x0, y0), width by height.</summary>
        public static FloorGrid Capture(FloorGrid grid, int x0, int y0, int width, int height)
        {
            var bp = new FloorGrid(width, height);
            for (int x = 0; x <= width; x++)
                for (int y = 0; y <= height; y++)
                {
                    if (x < width) CopyEdge(grid, new Edge(true, x0 + x, y0 + y), bp, new Edge(true, x, y));
                    if (y < height) CopyEdge(grid, new Edge(false, x0 + x, y0 + y), bp, new Edge(false, x, y));
                }

            for (int x = 0; x < width; x++)
                for (int y = 0; y < height; y++)
                {
                    bp.SetDiagonal(x, y, grid.GetDiagonal(x0 + x, y0 + y));
                    bp.SetDiagonalOpening(x, y, grid.GetDiagonalOpening(x0 + x, y0 + y));
                    foreach (Side s in Sides) bp.SetZone(x, y, s, grid.GetZone(x0 + x, y0 + y, s));
                }

            foreach (Furniture f in grid.Furniture)
                if (f.Type != FurnitureType.Junk && !Furniture.IsTenants(f.Type) && Inside(f, x0, y0, width, height))
                    bp.AddFurniture(new Furniture(f.Type, f.X - x0, f.Y - y0, f.Rotation));

            CopyClasses(grid, bp, (int x, int y, Side s, out int tx, out int ty, out Side ts) =>
            {
                tx = x - x0;
                ty = y - y0;
                ts = s;
                return tx >= 0 && ty >= 0 && tx < width && ty < height;
            });
            return bp;
        }

        /// <summary>A quarter turn clockwise.</summary>
        public static FloorGrid Turn(FloorGrid bp)
        {
            int w = bp.Width;
            return Transform(bp, bp.Height, bp.Width,
                (x, y) => (y, w - 1 - x),
                e => e.Horizontal ? new Edge(false, e.Y, w - 1 - e.X) : new Edge(true, e.Y, w - e.X),
                s => s == Side.North ? Side.East : s == Side.East ? Side.South
                    : s == Side.South ? Side.West : Side.North,
                f => new Furniture(f.Type, f.Y, w - f.X - f.Width, (f.Rotation + 1) % 4));
        }

        /// <summary>Left and right swap places.</summary>
        public static FloorGrid Mirror(FloorGrid bp)
        {
            int w = bp.Width;
            return Transform(bp, bp.Width, bp.Height,
                (x, y) => (w - 1 - x, y),
                e => new Edge(e.Horizontal, e.Horizontal ? w - 1 - e.X : w - e.X, e.Y),
                s => s == Side.East ? Side.West : s == Side.West ? Side.East : s,
                f => new Furniture(f.Type, w - f.X - f.Width, f.Y, (4 - f.Rotation) % 4));
        }

        /// <summary>
        /// Builds the blueprint with its lower left corner at (x0, y0). Inside the rectangle it
        /// replaces walls and furniture. On the rectangle's border, walls already there are kept
        /// as they are, because they may belong to a neighbour. Returns how many items did not fit.
        /// </summary>
        public static int Stamp(FloorGrid grid, FloorGrid bp, int x0, int y0)
        {
            int width = bp.Width, height = bp.Height;
            foreach (Furniture f in grid.Furniture.Where(f => Inside(f, x0, y0, width, height)).ToList())
                grid.RemoveFurniture(f);

            for (int x = 0; x <= width; x++)
                for (int y = 0; y <= height; y++)
                {
                    if (x < width)
                        Place(bp, new Edge(true, x, y), grid, new Edge(true, x0 + x, y0 + y), y == 0 || y == height);
                    if (y < height)
                        Place(bp, new Edge(false, x, y), grid, new Edge(false, x0 + x, y0 + y), x == 0 || x == width);
                }

            for (int x = 0; x < width; x++)
                for (int y = 0; y < height; y++)
                {
                    grid.SetDiagonal(x0 + x, y0 + y, bp.GetDiagonal(x, y));
                    grid.SetDiagonalOpening(x0 + x, y0 + y, bp.GetDiagonalOpening(x, y));
                    foreach (Side s in Sides)
                        if (bp.GetZone(x, y, s) != Zone.None) grid.SetZone(x0 + x, y0 + y, s, bp.GetZone(x, y, s));
                }

            RoomMap map = RoomDetector.Detect(grid);
            int skipped = 0;
            foreach (Furniture f in bp.Furniture)
            {
                var item = new Furniture(f.Type, f.X + x0, f.Y + y0, f.Rotation);
                if (FurnitureRules.WhyNot(grid, map, item) == null) grid.AddFurniture(item);
                else skipped++;
            }

            CopyClasses(bp, grid, (int x, int y, Side s, out int tx, out int ty, out Side ts) =>
            {
                tx = x + x0;
                ty = y + y0;
                ts = s;
                return true;
            });
            return skipped;
        }

        /// <summary>The whole collection as text.</summary>
        public static string Write(IEnumerable<FloorGrid> list)
        {
            var text = new StringBuilder();
            foreach (FloorGrid bp in list) text.Append("blueprint\n").Append(FloorPlanFile.Write(bp));
            return text.ToString();
        }

        /// <summary>Throws FormatException if damaged.</summary>
        public static List<FloorGrid> Read(string text) =>
            text.Replace("\r", "").Split(new[] { "blueprint\n" }, StringSplitOptions.RemoveEmptyEntries)
                .Select(FloorPlanFile.Read).ToList();

        private static bool Inside(Furniture f, int x0, int y0, int width, int height) =>
            f.X >= x0 && f.Y >= y0 && f.X + f.Width <= x0 + width && f.Y + f.Depth <= y0 + height;

        private static void CopyEdge(FloorGrid from, Edge a, FloorGrid to, Edge b)
        {
            if (b.Horizontal) to.SetHorizontalWall(b.X, b.Y, from.HasWall(a));
            else to.SetVerticalWall(b.X, b.Y, from.HasWall(a));
            to.SetOpening(b, from.GetOpening(a));
        }

        private static void Place(FloorGrid bp, Edge a, FloorGrid grid, Edge b, bool border)
        {
            if (border && (grid.HasWall(b) || !bp.HasWall(a))) return;
            CopyEdge(bp, a, grid, b);
        }

        private delegate bool Move(int x, int y, Side side, out int toX, out int toY, out Side toSide);

        // A room keeps its type if every quarter of it lands inside the destination.
        private static void CopyClasses(FloorGrid from, FloorGrid to, Move move)
        {
            RoomMap source = RoomDetector.Detect(from), target = RoomDetector.Detect(to);
            for (int room = 0; room < source.Rooms.Count; room++)
            {
                RoomClass type = from.Classes.Get(source, room);
                if (type == RoomClass.None) continue;

                bool whole = true;
                int found = -1;
                for (int x = 0; x < from.Width; x++)
                    for (int y = 0; y < from.Height; y++)
                        foreach (Side s in Sides)
                        {
                            if (source.RoomIndexAt(x, y, s) != room) continue;
                            if (!move(x, y, s, out int tx, out int ty, out Side ts)) whole = false;
                            else found = target.RoomIndexAt(tx, ty, ts);
                        }
                if (whole && found >= 0) to.Classes.Set(target, found, type);
            }
        }

        private static FloorGrid Transform(FloorGrid from, int width, int height,
            Func<int, int, (int x, int y)> square, Func<Edge, Edge> edge, Func<Side, Side> side,
            Func<Furniture, Furniture> item)
        {
            var to = new FloorGrid(width, height);
            for (int x = 0; x <= from.Width; x++)
                for (int y = 0; y <= from.Height; y++)
                {
                    if (x < from.Width) CopyEdge(from, new Edge(true, x, y), to, edge(new Edge(true, x, y)));
                    if (y < from.Height) CopyEdge(from, new Edge(false, x, y), to, edge(new Edge(false, x, y)));
                }

            for (int x = 0; x < from.Width; x++)
                for (int y = 0; y < from.Height; y++)
                {
                    var (tx, ty) = square(x, y);
                    // Turning and mirroring both lean a diagonal the other way.
                    Diagonal d = from.GetDiagonal(x, y);
                    to.SetDiagonal(tx, ty, d == Diagonal.Slash ? Diagonal.Backslash
                        : d == Diagonal.Backslash ? Diagonal.Slash : Diagonal.None);
                    to.SetDiagonalOpening(tx, ty, from.GetDiagonalOpening(x, y));
                    foreach (Side s in Sides) to.SetZone(tx, ty, side(s), from.GetZone(x, y, s));
                }

            foreach (Furniture f in from.Furniture) to.AddFurniture(item(f));

            CopyClasses(from, to, (int x, int y, Side s, out int tx, out int ty, out Side ts) =>
            {
                (tx, ty) = square(x, y);
                ts = side(s);
                return true;
            });
            return to;
        }
    }
}
