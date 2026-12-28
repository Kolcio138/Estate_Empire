using System.Text;

namespace EstateEmpire.Core
{
    /// <summary>
    /// A fingerprint of one apartment's layout: its area, walls, doors, windows and room
    /// classes. Furniture and zones are left out, so tenants' homes can still be furnished.
    /// </summary>
    public static class LayoutLock
    {
        public static string Fingerprint(FloorGrid grid, RoomMap map, int id)
        {
            var text = new StringBuilder();
            for (int x = 0; x < grid.Width; x++)
                for (int y = 0; y < grid.Height; y++)
                    for (int s = 0; s < 4; s++)
                    {
                        var side = (Side)s;
                        if (grid.GetUnit(x, y, side) != id) continue;

                        Edge e = side == Side.North ? new Edge(true, x, y + 1)
                            : side == Side.South ? new Edge(true, x, y)
                            : side == Side.East ? new Edge(false, x + 1, y)
                            : new Edge(false, x, y);
                        int room = map.RoomIndexAt(x, y, side);

                        text.Append(x).Append(',').Append(y).Append(',').Append(s).Append(',')
                            .Append(grid.HasWall(e)).Append(grid.GetOpening(e))
                            .Append(grid.GetDiagonal(x, y)).Append(grid.GetDiagonalOpening(x, y))
                            .Append(room < 0 ? RoomClass.None : grid.Classes.Get(map, room))
                            .Append(';');
                    }
            return text.ToString();
        }
    }
}
