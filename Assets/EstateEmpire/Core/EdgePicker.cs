using System;

namespace EstateEmpire.Core
{
    /// <summary>One square edge, addressed the same way as in FloorGrid.</summary>
    public readonly struct Edge
    {
        public readonly bool Horizontal;
        public readonly int X;
        public readonly int Y;

        public Edge(bool horizontal, int x, int y)
        {
            Horizontal = horizontal;
            X = x;
            Y = y;
        }
    }

    public static class EdgePicker
    {
        /// <summary>
        /// True if the point is in a square with a diagonal wall, and that diagonal is
        /// closer than the nearest straight wall.
        /// </summary>
        public static bool PrefersDiagonal(FloorGrid grid, float px, float py)
        {
            if (px < 0f || py < 0f || px >= grid.Width || py >= grid.Height) return false;
            int x = (int)px, y = (int)py;
            Diagonal d = grid.GetDiagonal(x, y);
            if (d == Diagonal.None) return false;
            if (!grid.HasWall(Nearest(grid, px, py))) return true;

            float fx = px - x, fy = py - y;
            float toEdge = Math.Min(Math.Min(fx, 1f - fx), Math.Min(fy, 1f - fy));
            float offset = d == Diagonal.Slash ? fx - fy : fx + fy - 1f;
            return Math.Abs(offset) / 1.41421356f < toEdge;
        }

        /// <summary>
        /// Finds the edge nearest to point (px, py). The point is clamped to the grid,
        /// so the caller decides how far outside a click is still accepted.
        /// </summary>
        public static Edge Nearest(FloorGrid grid, float px, float py)
        {
            px = Math.Max(0f, Math.Min(grid.Width, px));
            py = Math.Max(0f, Math.Min(grid.Height, py));
            int x = Math.Min((int)px, grid.Width - 1);
            int y = Math.Min((int)py, grid.Height - 1);
            float fx = px - x;
            float fy = py - y;

            float toHorizontal = Math.Min(fy, 1f - fy);
            float toVertical = Math.Min(fx, 1f - fx);

            return toHorizontal <= toVertical
                ? new Edge(true, x, fy < 0.5f ? y : y + 1)
                : new Edge(false, fx < 0.5f ? x : x + 1, y);
        }
    }
}
