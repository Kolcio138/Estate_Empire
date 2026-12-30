using System.Collections.Generic;
using System.Linq;

namespace EstateEmpire.Core
{
    /// <summary>What building costs. All prices are provisional.</summary>
    public static class Costs
    {
        public const int Wall = 20;
        public const int DiagonalWall = 30;
        public const int Door = 100;
        public const int Window = 80;
        public const int Soundproof = 40; // on top of a wall
        public const int LandTile = 125; // new floor space on the ground
        public const int OverFloorTile = 100; // new floor space upstairs, over a room below
        public const int OverAirTile = 200; // new floor space with nothing under it

        /// <summary>
        /// The price of floor space: tiles newly inside the walls, minus half for tiles given up.
        /// below is null on the ground floor; upstairs the price depends on what is under the tile.
        /// </summary>
        public static int Space(FloorGrid below, FloorGrid before, FloorGrid after)
        {
            RoomMap under = below == null ? null : RoomDetector.Detect(below),
                old = RoomDetector.Detect(before), now = RoomDetector.Detect(after);
            int added = 0, removed = 0; // in money per whole tile, one quarter at a time
            for (int x = 0; x < after.Width; x++)
                for (int y = 0; y < after.Height; y++)
                    for (int s = 0; s < 4; s++)
                    {
                        bool was = old.RoomIndexAt(x, y, (Side)s) >= 0, inside = now.RoomIndexAt(x, y, (Side)s) >= 0;
                        if (was == inside) continue;
                        int tile = under == null ? LandTile
                            : under.RoomIndexAt(x, y, (Side)s) >= 0 ? OverFloorTile : OverAirTile;
                        if (inside) added += tile;
                        else removed += tile;
                    }
            return added / 4 - removed / 8; // four quarters to a tile, half back
        }

        public static int Of(FurnitureType type)
        {
            switch (type)
            {
                case FurnitureType.Junk: return 0; // free to throw out
                case FurnitureType.DrumKit:
                case FurnitureType.StreamDesk:
                case FurnitureType.Speaker:
                case FurnitureType.Plants: return 0; // the tenant's own
                case FurnitureType.Bed: return 300;
                case FurnitureType.TV: return 350;
                case FurnitureType.Counter: return 500;
                case FurnitureType.Bookshelf: return 150;
                case FurnitureType.Wardrobe: return 250;
                case FurnitureType.Desk: return 220;
                case FurnitureType.Sofa: return 400;
                case FurnitureType.Table: return 200;
                case FurnitureType.Chair: return 80;
                case FurnitureType.Bench: return 150;
                case FurnitureType.Coffee: return 250;
                case FurnitureType.Toilet: return 200;
                case FurnitureType.Shower: return 300;
                case FurnitureType.Stove: return 250;
                default: return 300; // fridge
            }
        }

        /// <summary>The price of an edit: new things in full, minus half of what was removed.</summary>
        public static int OfChange(FloorGrid before, FloorGrid after, int wallDiscount = 0)
        {
            Dictionary<string, int> old = Items(before, wallDiscount), now = Items(after, wallDiscount);
            int added = now.Where(i => !old.ContainsKey(i.Key)).Sum(i => i.Value);
            int removed = old.Where(i => !now.ContainsKey(i.Key)).Sum(i => i.Value);
            return added - removed / 2;
        }

        // Everything that was paid for, with a name that says what and where.
        private static Dictionary<string, int> Items(FloorGrid grid, int off)
        {
            var items = new Dictionary<string, int>();

            void Edge(Edge e)
            {
                if (!grid.HasWall(e)) return;
                string at = e.Horizontal + " " + e.X + " " + e.Y;
                items["wall " + at] = Wall * (100 - off) / 100;
                if (grid.IsSoundproof(e)) items["sound " + at] = Soundproof * (100 - off) / 100;
                Opening o = grid.GetOpening(e);
                if (o != Opening.None) items[o + " " + at] = (o == Opening.Door ? Door : Window) * (100 - off) / 100;
            }

            for (int x = 0; x <= grid.Width; x++)
                for (int y = 0; y <= grid.Height; y++)
                {
                    if (x < grid.Width) Edge(new Edge(true, x, y));
                    if (y < grid.Height) Edge(new Edge(false, x, y));
                    if (x == grid.Width || y == grid.Height) continue;

                    Diagonal d = grid.GetDiagonal(x, y);
                    if (d == Diagonal.None) continue;
                    items[d + " " + x + " " + y] = DiagonalWall * (100 - off) / 100;
                    Opening o = grid.GetDiagonalOpening(x, y);
                    if (o != Opening.None) items[o + " d " + x + " " + y] = (o == Opening.Door ? Door : Window) * (100 - off) / 100;
                }

            foreach (Furniture f in grid.Furniture)
                items[f.Type + " " + f.X + " " + f.Y + " " + f.Rotation] = Of(f.Type);

            return items;
        }
    }
}
