using System;
using System.Collections.Generic;
using System.Linq;

namespace EstateEmpire.Core
{
    /// <summary>What an apartment is worth and how its tenant feels. All numbers are provisional.</summary>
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

        /// <summary>The monthly rent the size alone is worth. Applicants add their own extra.</summary>
        public static int BaseRent(FloorGrid grid, int id) => 600 + (int)(8 * Area(grid, id));

        /// <summary>True if the apartment has what this person asks for.</summary>
        public static bool Meets(FloorGrid grid, int id, Person person)
        {
            switch (person.Demand)
            {
                case Demand.Table: return Has(grid, id, FurnitureType.Table);
                case Demand.Sofa: return Has(grid, id, FurnitureType.Sofa);
                case Demand.SofaAndTable:
                    return Has(grid, id, FurnitureType.Sofa) && Has(grid, id, FurnitureType.Table);
                case Demand.Space: return Area(grid, id) >= Person.SpaceWanted;
                default: return true;
            }
        }

        public const int CornerBonus = 5; // for having somewhere to meet
        public const int ExtraBonus = 3; // each for a bookshelf and a wardrobe
        public const int ComfortBonus = 5; // each for a sofa, a table and a TV with a seat

        /// <summary>0 to 100. The rent was agreed, so it no longer matters here.</summary>
        public static int Score(FloorGrid grid, int id, Person person, bool complete) =>
            Score(grid, id, person, complete, Career.HasCorner(grid));

        /// <summary>corner is given separately, because the common corner is on the ground floor.</summary>
        public static int Score(FloorGrid grid, int id, Person person, bool complete, bool corner)
        {
            // A business only cares that its premises work.
            if (person.IsBusiness) return complete ? 80 : 30;

            int score = 70 - (complete ? 0 : 40) - (Meets(grid, id, person) ? 0 : 40)
                + (Has(grid, id, FurnitureType.Sofa) ? ComfortBonus : 0)
                + (Has(grid, id, FurnitureType.Table) ? ComfortBonus : 0)
                + (Television.Watching(grid, id, out _, out _) ? ComfortBonus : 0)
                + (Has(grid, id, FurnitureType.Bookshelf) ? ExtraBonus : 0)
                + (Has(grid, id, FurnitureType.Wardrobe) ? ExtraBonus : 0)
                + (corner ? CornerBonus : 0);
            return Math.Max(0, Math.Min(100, score));
        }

        public static List<string> Hints(FloorGrid grid, int id, Person person, bool complete)
        {
            var hints = new List<string>();
            if (!complete) hints.Add("Something essential is missing");
            if (person.IsBusiness) return hints;
            if (!Meets(grid, id, person)) hints.Add("Wants " + person.Wants);
            if (!Has(grid, id, FurnitureType.Sofa)) hints.Add("A sofa would help");
            if (!Has(grid, id, FurnitureType.Table)) hints.Add("A table would help");
            if (!Television.Watching(grid, id, out _, out _))
                hints.Add(Has(grid, id, FurnitureType.TV)
                    ? "The TV needs a seat in front of it" : "A TV would help");
            return hints;
        }
    }
}
