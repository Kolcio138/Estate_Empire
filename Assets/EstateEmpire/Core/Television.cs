using System.Collections.Generic;
using System.Linq;

namespace EstateEmpire.Core
{
    /// <summary>
    /// A TV is watched from a sofa or chair standing in the area in front of it: up to three
    /// squares out and one to each side, with no wall in the way.
    /// </summary>
    public static class Television
    {
        public const int Reach = 3;

        public static List<(int x, int y)> ViewArea(FloorGrid grid, Furniture tv)
        {
            // The rotation says which side the back is on, so the screen faces the other way.
            int dx = tv.Rotation == 1 ? -1 : tv.Rotation == 3 ? 1 : 0;
            int dy = tv.Rotation == 0 ? -1 : tv.Rotation == 2 ? 1 : 0;
            int unit = grid.GetUnit(tv.X, tv.Y, Side.North);
            var cells = new List<(int x, int y)>();

            bool Open(int x, int y, int nx, int ny)
            {
                if (nx < 0 || ny < 0 || nx >= grid.Width || ny >= grid.Height) return false;
                if (grid.GetDiagonal(nx, ny) != Diagonal.None) return false;
                if (grid.GetUnit(nx, ny, Side.North) != unit) return false;
                Edge between = nx != x
                    ? new Edge(false, System.Math.Max(x, nx), y)
                    : new Edge(true, x, System.Math.Max(y, ny));
                return !grid.HasWall(between);
            }

            int cx = tv.X, cy = tv.Y;
            for (int k = 1; k <= Reach && Open(cx, cy, cx + dx, cy + dy); k++)
            {
                cx += dx;
                cy += dy;
                cells.Add((cx, cy));
                foreach (int side in new[] { -1, 1 })
                {
                    int x = cx + dy * side, y = cy + dx * side;
                    if (Open(cx, cy, x, y)) cells.Add((x, y));
                }
            }
            return cells;
        }

        private static bool IsSeat(FurnitureType type) =>
            type == FurnitureType.Sofa || type == FurnitureType.Chair;

        private static bool Reaches(Furniture item, List<(int x, int y)> area) =>
            area.Any(c => item.Covers(c.x, c.y));

        /// <summary>The seat this TV is watched from, sofas first. Null if there is none.</summary>
        public static Furniture SeatFor(FloorGrid grid, Furniture tv)
        {
            List<(int x, int y)> area = ViewArea(grid, tv);
            return grid.Furniture.Where(f => IsSeat(f.Type) && Reaches(f, area))
                .OrderBy(f => f.Type == FurnitureType.Sofa ? 0 : 1).FirstOrDefault();
        }

        /// <summary>A TV in this apartment with somewhere to watch it from.</summary>
        public static bool Watching(FloorGrid grid, int id, out Furniture tv, out Furniture seat)
        {
            foreach (Furniture f in grid.Furniture)
            {
                if (f.Type != FurnitureType.TV || grid.GetUnit(f.X, f.Y, Side.North) != id) continue;
                seat = SeatFor(grid, f);
                if (seat == null) continue;
                tv = f;
                return true;
            }
            tv = seat = null;
            return false;
        }

        /// <summary>
        /// The rotation that turns a seat placed here towards a TV, or the given one if it
        /// would not be in front of one.
        /// </summary>
        public static int SeatRotation(FloorGrid grid, FurnitureType type, int x, int y, int otherwise)
        {
            if (!IsSeat(type)) return otherwise;
            foreach (Furniture tv in grid.Furniture.Where(f => f.Type == FurnitureType.TV))
            {
                int facing = (tv.Rotation + 2) % 4;
                if (Reaches(new Furniture(type, x, y, facing), ViewArea(grid, tv))) return facing;
            }
            return otherwise;
        }
    }
}
