using System;
using System.Collections.Generic;

namespace EstateEmpire.Core
{
    /// <summary>
    /// Drag a rectangle to paint (or clear) a zone. Only the part inside the room
    /// where the drag started is changed, so a zone never leaks through a wall.
    /// </summary>
    public class ZoneStroke
    {
        private readonly FloorGrid grid;
        private readonly RoomMap rooms;
        private readonly Zone zone;
        private readonly int startX;
        private readonly int startY;
        private readonly int room;
        private readonly List<Action> undo = new List<Action>();

        public ZoneStroke(FloorGrid grid, RoomMap rooms, float px, float py, Zone zone)
        {
            this.grid = grid;
            this.rooms = rooms;
            this.zone = zone;
            startX = Cell(px, grid.Width);
            startY = Cell(py, grid.Height);
            room = rooms.RoomIndexAt(startX, startY, SideAt(px - startX, py - startY));
            Extend(px, py);
        }

        /// <summary>The quarter of a square that holds the point (fx, fy), each from 0 to 1.</summary>
        public static Side SideAt(float fx, float fy)
        {
            if (fy >= fx) return fy >= 1f - fx ? Side.North : Side.West;
            return fy >= 1f - fx ? Side.East : Side.South;
        }

        public void Extend(float px, float py)
        {
            Cancel();
            if (room < 0) return;

            int endX = Cell(px, grid.Width), endY = Cell(py, grid.Height);
            for (int x = Math.Min(startX, endX); x <= Math.Max(startX, endX); x++)
                for (int y = Math.Min(startY, endY); y <= Math.Max(startY, endY); y++)
                    for (int s = 0; s < 4; s++)
                    {
                        var side = (Side)s;
                        if (rooms.RoomIndexAt(x, y, side) != room) continue;
                        // A common zone belongs to nobody's apartment.
                        if (zone == Zone.Common && grid.GetUnit(x, y, side) != 0) continue;

                        int cx = x, cy = y;
                        Zone old = grid.GetZone(cx, cy, side);
                        undo.Add(() => grid.SetZone(cx, cy, side, old));
                        grid.SetZone(cx, cy, side, zone);
                    }
        }

        public void Cancel()
        {
            for (int i = undo.Count - 1; i >= 0; i--) undo[i]();
            undo.Clear();
        }

        private static int Cell(float p, int size) =>
            Math.Max(0, Math.Min(size - 1, (int)Math.Floor(p)));
    }
}
