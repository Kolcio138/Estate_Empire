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
