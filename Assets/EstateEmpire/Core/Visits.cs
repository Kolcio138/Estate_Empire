using System.Collections.Generic;
using System.Linq;

namespace EstateEmpire.Core
{
    /// <summary>One neighbour calling on another for a few hours.</summary>
    public readonly struct Visit
    {
        public readonly int Guest, Host, Start;

        public Visit(int guest, int host, int start)
        {
            Guest = guest;
            Host = host;
            Start = start;
        }

        public bool At(int hour) => hour >= Start && hour < Start + Visits.Hours;
    }

    /// <summary>
    /// Neighbours on the same floor call on each other when both are home and awake. The same
    /// day and residents always give the same visits, so nothing is saved. Numbers are
    /// provisional.
    /// </summary>
    public static class Visits
    {
        public const int Hours = 3;
        public const int CafeTwoIn = 3; // a resident goes for a drink on two days in three
        public const int OneIn = 2; // chance that a pair meets on a given day
        public const int Bonus = 5; // happiness that day, for guest and host
        public const int Chatting = 6; // noise level at the host's

        private static readonly string StartOrder = "17 18 19 16 15 14 20 13 12 11 10 9 21 8 7";

        public static List<Visit> Plan(FloorGrid[] floors,
            IEnumerable<(int id, Routine routine)> residents, int day,
            IEnumerable<(int id, Routine routine)> cafes = null)
        {
            var visits = new List<Visit>();
            var everyone = residents.ToList();
            residents = everyone;
            var byFloor = residents.GroupBy(r => floors.Length > 1 ? Career.FloorOf(r.id) : 0);
            foreach (var floor in byFloor.OrderBy(g => g.Key))
            {
                // A new random order each day decides who might call on whom.
                var order = floor.OrderBy(r => Mix(day * 1009 + r.id)).ToList();
                for (int i = 0; i + 1 < order.Count; i += 2)
                {
                    var (a, b) = (order[i], order[i + 1]);
                    if (Mix(day * 7919 + a.id * 131 + b.id) % OneIn != 0) continue;

                    FloorGrid grid = floors[floor.Key];
                    if (Seat(grid, b.id) == null) (a, b) = (b, a);
                    if (Seat(grid, b.id) == null) continue; // nowhere to sit at either

                    foreach (int start in StartOrder.Split(' ').Select(int.Parse))
                        if (Free(a.routine, start) && Free(b.routine, start))
                        {
                            visits.Add(new Visit(a.id, b.id, start));
                            break;
                        }
                }
            }

            // Whoever has no other plans may go to a café while it is open, from any floor.
            var open = (cafes ?? Enumerable.Empty<(int id, Routine routine)>()).OrderBy(c => c.id).ToList();
            foreach (var (id, routine) in everyone.OrderBy(r => r.id))
            {
                if (visits.Any(v => v.Guest == id || v.Host == id)) continue;
                if (Mix(day * 3571 + id * 17) % CafeTwoIn == 0) continue;
                if (open.Count == 0) continue;
                var cafe = open[(int)(Mix(day * 613 + id) % open.Count)];

                // Different people like different times of day.
                int first = (int)(Mix(day * 271 + id * 29) % 24);
                for (int i = 0; i < 24; i++)
                {
                    int start = (first + i) % 24;
                    if (start + Hours >= 24 || !Free(routine, start)
                        || Enumerable.Range(start, Hours).Any(h => cafe.routine.IsAway(h + 0.5f))) continue;
                    visits.Add(new Visit(id, cafe.id, start));
                    break;
                }
            }
            return visits;
        }

        // Awake and at home for the whole visit, with an hour over to walk back.
        private static bool Free(Routine r, int start)
        {
            for (int h = start; h < start + Hours; h++)
                if (r.IsAway(h + 0.5f) || Noise.Asleep(r, h)) return false;
            return !r.IsAway(start + Hours + 0.5f);
        }

        /// <summary>Where a host receives guests: a sofa, else a chair. Null if neither.</summary>
        public static Furniture Seat(FloorGrid grid, int id) => grid.Furniture
            .Where(f => (f.Type == FurnitureType.Sofa || f.Type == FurnitureType.Chair)
                && grid.GetUnit(f.X, f.Y, Side.North) == id)
            .OrderBy(f => f.Type == FurnitureType.Sofa ? 0 : 1).FirstOrDefault();

        private static uint Mix(int value)
        {
            unchecked
            {
                uint n = (uint)value;
                n = (n ^ (n >> 16)) * 0x45d9f3bu;
                n = (n ^ (n >> 16)) * 0x45d9f3bu;
                return n ^ (n >> 16);
            }
        }
    }
}
