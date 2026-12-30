using System;
using System.Collections.Generic;
using System.Linq;

namespace EstateEmpire.Core
{
    /// <summary>Breakdowns and repairs. All numbers are provisional.</summary>
    public partial class Tenancy
    {
        public const int BreakOneIn = 17; // chance per day for an occupied apartment
        public const int DaysBeforeBreakdowns = 3; // a new tenant gets a quiet start
        public const int BrokenPenalty = 20, PenaltyPerDay = 5, MaxPenalty = 60;

        private static readonly FurnitureType[] Breakable =
            { FurnitureType.Toilet, FurnitureType.Shower, FurnitureType.Stove, FurnitureType.Fridge };

        // What is broken where, and for how many days a tenant has put up with it.
        private readonly Dictionary<(int id, FurnitureType type), int> broken =
            new Dictionary<(int id, FurnitureType type), int>();

        public static int RepairCost(FurnitureType type) => Costs.Of(type) / 3;

        public bool IsBroken(int id, FurnitureType type) => broken.ContainsKey((id, type));

        public List<FurnitureType> BrokenIn(int id) =>
            broken.Keys.Where(k => k.id == id).Select(k => k.type).OrderBy(t => t).ToList();

        /// <summary>How much happiness the broken things take away.</summary>
        public int RepairPenalty(int id) => broken.Where(b => b.Key.id == id)
            .Sum(b => Math.Min(MaxPenalty, BrokenPenalty + PenaltyPerDay * b.Value))
            * (Tenant(id)?.Fussy == true ? 2 : 1);

        public bool TryRepair(int id, FurnitureType type) =>
            IsBroken(id, type) && TrySpend(RepairCost(type)) && broken.Remove((id, type));

        private static bool Present(FloorGrid grid, int id, FurnitureType type) =>
            grid.Furniture.Any(f => f.Type == type && grid.GetUnit(f.X, f.Y, Side.North) == id);

        private static bool OnFloor(FloorGrid grid, int id)
        {
            for (int x = 0; x < grid.Width; x++)
                for (int y = 0; y < grid.Height; y++)
                    if (grid.GetUnit(x, y, Side.North) == id) return true;
            return false;
        }

        /// <summary>Forgets breakdowns of things that are no longer there, on this floor only.</summary>
        public void PruneBroken(FloorGrid grid)
        {
            foreach (var key in broken.Keys
                .Where(k => OnFloor(grid, k.id) && !Present(grid, k.id, k.type)).ToList())
                broken.Remove(key);
        }

        /// <summary>Call once a day, after NextDay. Ages, breaks and automatically repairs.</summary>
        public void UpdateRepairs(FloorGrid grid, IEnumerable<int> owned,
            out List<(int id, FurnitureType type)> broke, out List<(int id, FurnitureType type)> repaired) =>
            UpdateRepairs(_ => grid, owned, out broke, out repaired);

        /// <summary>For several floors: gridOf gives the floor an apartment is on.</summary>
        public void UpdateRepairs(Func<int, FloorGrid> gridOf, IEnumerable<int> owned,
            out List<(int id, FurnitureType type)> broke, out List<(int id, FurnitureType type)> repaired)
        {
            broke = new List<(int id, FurnitureType type)>();
            repaired = new List<(int id, FurnitureType type)>();
            foreach (var key in broken.Keys.ToList())
                if (!Present(gridOf(key.id), key.id, key.type)) broken.Remove(key);
            foreach (var key in broken.Keys.Where(k => IsOccupied(k.id)).ToList()) broken[key]++;

            foreach (int id in owned.OrderBy(i => i).ToList())
            {
                // One thing at a time in each apartment.
                if (!IsOccupied(id) || DaysLived(id) <= DaysBeforeBreakdowns || BrokenIn(id).Count > 0) continue;
                FloorGrid grid = gridOf(id);
                uint n = Scramble(unchecked((uint)(id * 1000003 + Day)));
                if (n % (BreakOneIn * (Has(Topic.SturdyAppliances) ? 2 : 1)) != 0) continue;
                List<FurnitureType> there = Breakable.Where(t => Present(grid, id, t)).ToList();
                if (there.Count == 0) continue;
                var item = (id, type: there[(int)(Scramble(n) % (uint)there.Count)]);
                broken[item] = 0;
                broke.Add(item);
            }

            foreach (var key in broken.Keys.Where(k => AutoRepairs(k.id)).ToList())
                if (TryRepair(key.id, key.type)) repaired.Add(key);
        }

        private static uint Scramble(uint n)
        {
            unchecked
            {
                n = (n ^ (n >> 16)) * 0x45d9f3bu;
                n = (n ^ (n >> 16)) * 0x45d9f3bu;
                return n ^ (n >> 16);
            }
        }
    }
}
