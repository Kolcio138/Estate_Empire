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
        public static int OfChange(FloorGrid before, FloorGrid after)
        {
            Dictionary<string, int> old = Items(before), now = Items(after);
            int added = now.Where(i => !old.ContainsKey(i.Key)).Sum(i => i.Value);
            int removed = old.Where(i => !now.ContainsKey(i.Key)).Sum(i => i.Value);
            return added - removed / 2;
        }

        // Everything that was paid for, with a name that says what and where.
        private static Dictionary<string, int> Items(FloorGrid grid)
        {
            var items = new Dictionary<string, int>();

            void Edge(Edge e)
            {
                if (!grid.HasWall(e)) return;
                string at = e.Horizontal + " " + e.X + " " + e.Y;
                items["wall " + at] = Wall;
                Opening o = grid.GetOpening(e);
                if (o != Opening.None) items[o + " " + at] = o == Opening.Door ? Door : Window;
            }

            for (int x = 0; x <= grid.Width; x++)
                for (int y = 0; y <= grid.Height; y++)
                {
                    if (x < grid.Width) Edge(new Edge(true, x, y));
                    if (y < grid.Height) Edge(new Edge(false, x, y));
                    if (x == grid.Width || y == grid.Height) continue;

                    Diagonal d = grid.GetDiagonal(x, y);
                    if (d == Diagonal.None) continue;
                    items[d + " " + x + " " + y] = DiagonalWall;
                    Opening o = grid.GetDiagonalOpening(x, y);
                    if (o != Opening.None) items[o + " d " + x + " " + y] = o == Opening.Door ? Door : Window;
                }

            foreach (Furniture f in grid.Furniture)
                items[f.Type + " " + f.X + " " + f.Y + " " + f.Rotation] = Of(f.Type);

            return items;
        }
    }
}
