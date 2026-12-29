using System.Collections.Generic;
using System.Linq;

namespace EstateEmpire.Core
{
    /// <summary>
    /// Things tenants own. They arrive with the tenant and leave with them. The player can
    /// move them inside the apartment but not sell them.
    /// </summary>
    public static class Belongings
    {
        /// <summary>
        /// Where a tenant would put their thing: in a living space before a kitchen or
        /// bathroom, and against a wall. Null if nowhere fits.
        /// </summary>
        public static Furniture FindSpot(FloorGrid grid, int id, FurnitureType type)
        {
            RoomMap map = RoomDetector.Detect(grid);
            Furniture best = null;
            int bestRank = int.MaxValue;
            for (int y = 0; y < grid.Height; y++)
                for (int x = 0; x < grid.Width; x++)
                    for (int rotation = 0; rotation < 4; rotation++)
                    {
                        var item = new Furniture(type, x, y, rotation);
                        if (!Inside(grid, id, item) || FurnitureRules.WhyNot(grid, map, item) != null)
                            continue;
                        int rank = Rank(grid, map, item);
                        if (rank >= bestRank) continue;
                        best = item;
                        bestRank = rank;
                    }
            return best;
        }

        private static bool Inside(FloorGrid grid, int id, Furniture item)
        {
            for (int x = item.X; x < item.X + item.Width; x++)
                for (int y = item.Y; y < item.Y + item.Depth; y++)
                    if (x >= grid.Width || y >= grid.Height || grid.GetUnit(x, y, Side.North) != id)
                        return false;
            return true;
        }

        // Lower is better.
        private static int Rank(FloorGrid grid, RoomMap map, Furniture item)
        {
            RoomClass c = grid.Classes.Get(map, map.RoomIndexAt(item.X, item.Y, Side.North));
            int rank = c == RoomClass.Bathroom ? 4 : c == RoomClass.Kitchen ? 2 : 0;

            // Its back against a wall.
            bool backed = true;
            if (item.Rotation % 2 == 0)
                for (int x = item.X; x < item.X + item.Width; x++)
                    backed &= grid.HasHorizontalWall(x, item.Rotation == 0 ? item.Y + item.Depth : item.Y);
            else
                for (int y = item.Y; y < item.Y + item.Depth; y++)
                    backed &= grid.HasVerticalWall(item.Rotation == 1 ? item.X + item.Width : item.X, y);
            return backed ? rank : rank + 1;
        }

        /// <summary>Takes away the things of people who no longer live where they stand.</summary>
        public static void Sweep(FloorGrid[] floors, Tenancy tenancy)
        {
            foreach (FloorGrid grid in floors)
            {
                List<Furniture> gone = grid.Furniture.Where(f => Furniture.IsTenants(f.Type)
                    && tenancy.Tenant(grid.GetUnit(f.X, f.Y, Side.North))?.Brings != f.Type).ToList();
                foreach (Furniture f in gone) grid.RemoveFurniture(f);
            }
        }
    }
}
