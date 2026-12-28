using System;
using System.Collections.Generic;
using System.Linq;

namespace EstateEmpire.Core
{
    /// <summary>How well an apartment suits its rent. All numbers are provisional.</summary>
    public static class Happiness
    {
        public static float Area(FloorGrid grid, int id)
        {
            int quarters = 0;
            for (int x = 0; x < grid.Width; x++)
                for (int y = 0; y < grid.Height; y++)
                    for (int s = 0; s < 4; s++)
                        if (grid.GetUnit(x, y, (Side)s) == id) quarters++;
            return quarters * 0.25f;
        }

        private static bool Has(FloorGrid grid, int id, FurnitureType type) =>
            grid.Furniture.Any(f => f.Type == type && grid.GetUnit(f.X, f.Y, Side.North) == id);

        /// <summary>The monthly rent this home feels worth.</summary>
        public static int FairRent(FloorGrid grid, int id) =>
            600 + (int)(8 * Area(grid, id))
            + (Has(grid, id, FurnitureType.Sofa) ? 100 : 0)
            + (Has(grid, id, FurnitureType.Table) ? 100 : 0);

        public const int CornerBonus = 5; // for having somewhere to meet

        /// <summary>0 to 100. 70 means the rent is exactly fair.</summary>
        public static int Score(FloorGrid grid, int id, int rent, bool complete)
        {
            int score = 70 + (FairRent(grid, id) - rent) / 5 - (complete ? 0 : 40)
                + (Career.HasCorner(grid) ? CornerBonus : 0);
            return Math.Max(0, Math.Min(100, score));
        }

        public static List<string> Hints(FloorGrid grid, int id, int rent, bool complete)
        {
            var hints = new List<string>();
            if (!complete) hints.Add("Something essential is missing");
            if (rent > FairRent(grid, id)) hints.Add("Rent is high for this home");
            if (!Has(grid, id, FurnitureType.Sofa)) hints.Add("A sofa would help");
            if (!Has(grid, id, FurnitureType.Table)) hints.Add("A table would help");
            return hints;
        }
    }
}
