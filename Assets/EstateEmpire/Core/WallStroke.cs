using System;
using System.Collections.Generic;

namespace EstateEmpire.Core
{
    /// <summary>
    /// One press-drag-release action. A click changes one piece (an edge or a diagonal).
    /// A drag draws a line from the grid corner nearest the press towards the cursor,
    /// horizontal, vertical or at 45 degrees, whichever matches the drag direction best.
    /// </summary>
    public class WallStroke
    {
        /// <summary>Points further than this from every edge (in metres) mean "diagonal".</summary>
        public const float DiagonalZone = 0.25f;

        /// <summary>The cursor must move this far (in metres) before a click becomes a drag.</summary>
        public const float DragThreshold = 0.4f;

        private readonly FloorGrid grid;
        private readonly bool erase;
        private readonly float startPx;
        private readonly float startPy;
        private readonly List<Action> undo = new List<Action>();
        private bool dragging;

        public WallStroke(FloorGrid grid, float px, float py, bool erase)
        {
            this.grid = grid;
            this.erase = erase;
            startPx = px;
            startPy = py;
            Extend(px, py);
        }

        public static bool PicksDiagonal(FloorGrid grid, float px, float py)
        {
            if (px < 0f || py < 0f || px >= grid.Width || py >= grid.Height) return false;
            float fx = px - (int)px;
            float fy = py - (int)py;
            return Math.Min(Math.Min(fx, 1f - fx), Math.Min(fy, 1f - fy)) > DiagonalZone;
        }

        /// <summary>Redraws the line for the current cursor position. The direction may change.</summary>
        public void Extend(float px, float py)
        {
            Cancel();
            float movedX = px - startPx, movedY = py - startPy;
            if (movedX * movedX + movedY * movedY > DragThreshold * DragThreshold) dragging = true;

            if (dragging) ApplyLine(px, py);
            else ApplyClick();
        }

        /// <summary>Restores everything this stroke changed.</summary>
        public void Cancel()
        {
            for (int i = undo.Count - 1; i >= 0; i--) undo[i]();
            undo.Clear();
        }

        private static int Corner(float p, int size) =>
            Math.Max(0, Math.Min(size, (int)Math.Floor(p + 0.5f)));

        private void ApplyClick()
        {
            if (PicksDiagonal(grid, startPx, startPy))
            {
                int x = (int)startPx, y = (int)startPy;
                // A click places "/", or flips an existing "/".
                SetDiagonal(x, y, grid.GetDiagonal(x, y) == Diagonal.Slash
                    ? Diagonal.Backslash : Diagonal.Slash);
                return;
            }

            Edge e = EdgePicker.Nearest(grid, startPx, startPy);
            if (e.Horizontal) SetHorizontal(e.X, e.Y);
            else SetVertical(e.X, e.Y);
        }

        private void ApplyLine(float px, float py)
        {
            int cx = Corner(startPx, grid.Width), cy = Corner(startPy, grid.Height);
            float dx = px - cx, dy = py - cy;

            // Snap the drag angle to the nearest of eight directions (45 degree steps).
            int octant = (int)Math.Round(Math.Atan2(dy, dx) / (Math.PI / 4));
            int stepX = Math.Sign(Math.Round(Math.Cos(octant * Math.PI / 4), 3));
            int stepY = Math.Sign(Math.Round(Math.Sin(octant * Math.PI / 4), 3));

            float reach = (dx * stepX + dy * stepY) / (Math.Abs(stepX) + Math.Abs(stepY));
            int length = (int)Math.Floor(reach + 0.5f);

            for (int i = 0; i < length; i++)
            {
                // Lower-left corner of the edge or square covered by this step.
                int x = stepX < 0 ? cx - 1 - i : cx + stepX * i;
                int y = stepY < 0 ? cy - 1 - i : cy + stepY * i;

                if (stepY == 0)
                {
                    if (x >= 0 && x < grid.Width) SetHorizontal(x, cy);
                }
                else if (stepX == 0)
                {
                    if (y >= 0 && y < grid.Height) SetVertical(cx, y);
                }
                else if (x >= 0 && y >= 0 && x < grid.Width && y < grid.Height)
                {
                    SetDiagonal(x, y, stepX == stepY ? Diagonal.Slash : Diagonal.Backslash);
                }
            }
        }

        private void SetHorizontal(int x, int y)
        {
            bool old = grid.HasHorizontalWall(x, y);
            undo.Add(() => grid.SetHorizontalWall(x, y, old));
            grid.SetHorizontalWall(x, y, !erase);
        }

        private void SetVertical(int x, int y)
        {
            bool old = grid.HasVerticalWall(x, y);
            undo.Add(() => grid.SetVerticalWall(x, y, old));
            grid.SetVerticalWall(x, y, !erase);
        }

        private void SetDiagonal(int x, int y, Diagonal direction)
        {
            Diagonal old = grid.GetDiagonal(x, y);
            undo.Add(() => grid.SetDiagonal(x, y, old));
            grid.SetDiagonal(x, y, erase ? Diagonal.None : direction);
        }
    }
}
