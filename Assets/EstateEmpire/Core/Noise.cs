using System.Collections.Generic;
using System.Linq;

namespace EstateEmpire.Core
{
    /// <summary>A tenant as the noise model sees them.</summary>
    public readonly struct Resident
    {
        public readonly int Id;
        public readonly Person Person;
        public readonly Routine Routine;

        public Resident(int id, Person person, Routine routine)
        {
            Id = id;
            Person = person;
            Routine = routine;
        }
    }

    /// <summary>
    /// Something making noise on one tile. Anything can be a source, so offices or
    /// restaurants can be added later without changing how sound spreads.
    /// </summary>
    public readonly struct NoiseSource
    {
        public readonly int Floor, X, Y, Level, Owner;

        public NoiseSource(int floor, int x, int y, int level, int owner)
        {
            Floor = floor;
            X = x;
            Y = y;
            Level = level;
            Owner = owner;
        }
    }

    /// <summary>How badly one tenant's sleep is disturbed in a day.</summary>
    public readonly struct Disturbance
    {
        public readonly int Hours, Culprit; // culprit is an apartment number, 0 for none

        public Disturbance(int hours, int culprit)
        {
            Hours = hours;
            Culprit = culprit;
        }

        public int Penalty => System.Math.Min(Noise.MaxPenalty, Hours * Noise.PenaltyPerHour);
    }

    /// <summary>
    /// Noise per tile. It loses a little with each tile and a lot through walls and floors.
    /// Sleepers are judged at their bed, only for other people's noise. Only your own tenants
    /// make and suffer noise. All numbers are provisional.
    /// </summary>
    public static class Noise
    {
        public const int StepLoss = 1, WallLoss = 4, DoorLoss = 2, FloorLoss = 6;
        public const int SoundproofLoss = 5, DeskTalk = 5; // extra through a lined wall
        public const int Cooking = 4, Water = 6, TvLevel = 6, Loud = 16;
        public const int CounterBase = 8, Customers = 7; // a counter adds one per worker
        public const int Tolerance = 4, LightTolerance = 1; // the most a sleeper ignores
        public const int PenaltyPerHour = 15, MaxPenalty = 45;
        private const int SleepWhenHome = 23; // for people with no job to get up for

        public static int ToleranceOf(Person person) =>
            person.Sound == Sound.LightSleeper ? LightTolerance : Tolerance;

        public static List<Resident> Residents(Tenancy tenancy) =>
            tenancy.Occupied.OrderBy(id => id).Select(id => Living(id, tenancy.Tenant(id),
                    tenancy.Day - tenancy.DaysLived(id)))
                .Concat(tenancy.Studios.Where(id => tenancy.Working(id).Count > 0)
                    .Select(id => Living(id, Person.StudioUse, 0)))
                .ToList();

        public static Resident Living(int id, Person person, int movedInDay) =>
            new Resident(id, person, person.IsBusiness
                ? Routine.Business(person.OpenFrom, person.CloseAt)
                : Routine.Of(person.Lifestyle, id, movedInDay));

        // ---- Daily life ----

        private static bool Within(int hour, int from, int length) => (hour - from + 24) % 24 < length;

        private static int SleepStart(Routine r)
        {
            switch (r.Lifestyle)
            {
                case Lifestyle.Unemployed: return SleepWhenHome;
                case Lifestyle.Nighter: return 8;
                default: return ((int)r.LeaveHour + 16) % 24; // eight hours before leaving
            }
        }

        // Those with a job to leave for get up an hour before it.
        private static int SleepHours(Routine r) =>
            r.Lifestyle == Lifestyle.Normal || r.Lifestyle == Lifestyle.Workaholic ? 7 : 8;

        private static bool Away(Routine r, int hour) => r.IsAway(hour + 0.5f);

        public static bool Asleep(Routine r, int hour) =>
            !Away(r, hour) && Within(hour, SleepStart(r), SleepHours(r));

        /// <summary>The two hours before bed, when a TV is on.</summary>
        public static bool EveningAtHome(Routine r, int hour) =>
            Within(hour, (SleepStart(r) + 22) % 24, 2) && !Away(r, hour) && !Asleep(r, hour);

        /// <summary>Whether a noisy person is in one of their loud hours.</summary>
        public static bool BeingLoud(Resident who, int hour)
        {
            if (who.Person.Sound != Sound.Noisy) return false;
            int from = who.Person.LoudFrom >= 0 ? who.Person.LoudFrom
                : (SleepStart(who.Routine) + SleepHours(who.Routine)) % 24; // on getting up
            return Within(hour, from, who.Person.LoudHours)
                && !Away(who.Routine, hour) && !Asleep(who.Routine, hour);
        }

        /// <summary>Everything this resident is making noise with during this hour.</summary>
        public static List<NoiseSource> SourcesOf(FloorGrid[] floors, Resident who, int hour)
        {
            var list = new List<NoiseSource>();
            Routine r = who.Routine;
            if (Away(r, hour) || !who.Person.IsBusiness && Asleep(r, hour)) return list;

            int floor = floors.Length > 1 ? Career.FloorOf(who.Id) : 0;
            FloorGrid grid = floors[floor];
            List<Furniture> mine = grid.Furniture
                .Where(f => grid.GetUnit(f.X, f.Y, Side.North) == who.Id).ToList();

            void Use(FurnitureType type, int level)
            {
                Furniture item = mine.FirstOrDefault(f => f.Type == type);
                if (item != null) list.Add(new NoiseSource(floor, item.X, item.Y, level, who.Id));
            }

            // An open café: the counter, and people talking at each table.
            if (who.Person.IsStudio)
            {
                foreach (Furniture desk in mine.Where(f => f.Type == FurnitureType.Desk))
                    list.Add(new NoiseSource(floor, desk.X, desk.Y, DeskTalk, who.Id));
                return list;
            }
            if (who.Person.IsBusiness)
            {
                Use(FurnitureType.Counter, CounterBase + who.Person.Workers);
                foreach (Furniture table in mine.Where(f => f.Type == FurnitureType.Table))
                    list.Add(new NoiseSource(floor, table.X, table.Y, Customers, who.Id));
                return list;
            }

            int up = (SleepStart(r) + SleepHours(r)) % 24;
            int home = (int)(r.LeaveHour + r.HoursAway) % 24;
            if (hour == up)
            {
                Use(FurnitureType.Shower, Water);
                Use(FurnitureType.Coffee, Cooking);
            }
            if (hour == (up + 1) % 24 || (r.HoursAway > 0f && hour == home))
                Use(FurnitureType.Stove, Cooking);
            if (EveningAtHome(r, hour)
                && Television.Watching(grid, who.Id, out Furniture tv, out _))
                list.Add(new NoiseSource(floor, tv.X, tv.Y, TvLevel, who.Id));

            if (BeingLoud(who, hour))
            {
                // From their own drums or desk if they have one, so moving it helps.
                Furniture spot = mine.FirstOrDefault(f => f.Type == who.Person.Brings)
                    ?? mine.FirstOrDefault(f => f.Type == FurnitureType.Sofa)
                    ?? mine.FirstOrDefault(f => f.Type == FurnitureType.Table)
                    ?? mine.FirstOrDefault(f => f.Type == FurnitureType.Bed);
                if (spot != null) list.Add(new NoiseSource(floor, spot.X, spot.Y, Loud, who.Id));
            }
            return list;
        }

        /// <summary>All the noise of one hour: residents at home, and any visits going on.</summary>
        public static List<NoiseSource> At(FloorGrid[] floors, IEnumerable<Resident> residents,
            int hour, List<Visit> visits = null)
        {
            var list = new List<NoiseSource>();
            var tenants = new HashSet<int>();
            foreach (Resident r in residents)
            {
                tenants.Add(r.Id);
                // Out visiting, their own home is quiet.
                if (visits == null || !visits.Any(v => v.Guest == r.Id && v.At(hour)))
                    list.AddRange(SourcesOf(floors, r, hour));
            }
            if (visits == null) return list;
            foreach (Visit v in visits)
            {
                if (!v.At(hour) || !tenants.Contains(v.Guest) && !tenants.Contains(v.Host)) continue;
                int floor = floors.Length > 1 ? Career.FloorOf(v.Host) : 0;
                Furniture seat = Visits.Seat(floors[floor], v.Host);
                if (seat != null)
                    list.Add(new NoiseSource(floor, seat.X, seat.Y, Visits.Chatting, v.Host));
            }
            return list;
        }

        // ---- Spreading ----

        /// <summary>
        /// The level on every tile, [floor][x, y]: the loudest of what reaches it from each
        /// source.
        /// </summary>
        public static int[][,] Spread(FloorGrid[] floors, IEnumerable<NoiseSource> sources)
        {
            int width = floors[0].Width, height = floors[0].Height;
            var levels = new int[floors.Length][,];
            for (int f = 0; f < floors.Length; f++) levels[f] = new int[width, height];

            // Loudest tiles first, so each is settled the first time it is taken.
            var waiting = new List<(int f, int x, int y)>[Loud + 1];
            for (int i = 0; i <= Loud; i++) waiting[i] = new List<(int f, int x, int y)>();

            void Reach(int f, int x, int y, int level)
            {
                if (x < 0 || y < 0 || x >= width || y >= height || level <= levels[f][x, y]) return;
                levels[f][x, y] = level;
                waiting[level].Add((f, x, y));
            }

            foreach (NoiseSource s in sources) Reach(s.Floor, s.X, s.Y, System.Math.Min(Loud, s.Level));

            for (int level = Loud; level > 1; level--)
                for (int i = 0; i < waiting[level].Count; i++)
                {
                    var (f, x, y) = waiting[level][i];
                    if (levels[f][x, y] != level) continue;
                    FloorGrid g = floors[f];

                    void Step(int nx, int ny, Edge between)
                    {
                        if (nx < 0 || ny < 0 || nx >= width || ny >= height) return;
                        int loss = StepLoss;
                        if (g.HasWall(between))
                            loss += (g.GetOpening(between) == Opening.Door ? DoorLoss : WallLoss)
                                + (g.IsSoundproof(between) ? SoundproofLoss : 0);
                        if (g.GetDiagonal(x, y) != Diagonal.None) loss += WallLoss / 2;
                        if (g.GetDiagonal(nx, ny) != Diagonal.None) loss += WallLoss / 2;
                        Reach(f, nx, ny, level - loss);
                    }

                    Step(x + 1, y, new Edge(false, x + 1, y));
                    Step(x - 1, y, new Edge(false, x, y));
                    Step(x, y + 1, new Edge(true, x, y + 1));
                    Step(x, y - 1, new Edge(true, x, y));
                    if (f + 1 < floors.Length) Reach(f + 1, x, y, level - FloorLoss);
                    if (f > 0) Reach(f - 1, x, y, level - FloorLoss);
                }
            return levels;
        }

        /// <summary>The level on every tile at this hour, from all residents.</summary>
        public static int[][,] Map(FloorGrid[] floors, IEnumerable<Resident> residents, int hour,
            List<Visit> visits = null) => Spread(floors, At(floors, residents, hour, visits));

        // ---- Sleep ----

        /// <summary>For each resident: the hours a day other people's noise disturbs their sleep.</summary>
        public static Dictionary<int, Disturbance> Evaluate(FloorGrid[] floors, List<Resident> residents,
            List<Visit> visits = null)
        {
            var cache = new Dictionary<(int, int, int, int), int[][,]>();
            int[][,] From(NoiseSource s)
            {
                var key = (s.Floor, s.X, s.Y, s.Level);
                if (!cache.TryGetValue(key, out int[][,] map)) cache[key] = map = Spread(floors, new[] { s });
                return map;
            }

            var hourly = Enumerable.Range(0, 24)
                .Select(h => At(floors, residents, h, visits)).ToList();

            var result = new Dictionary<int, Disturbance>();
            foreach (Resident who in residents)
            {
                int floor = floors.Length > 1 ? Career.FloorOf(who.Id) : 0;
                FloorGrid grid = floors[floor];
                List<Furniture> beds = grid.Furniture.Where(f => f.Type == FurnitureType.Bed
                    && grid.GetUnit(f.X, f.Y, Side.North) == who.Id).ToList();

                var blame = new Dictionary<int, int>();
                int hours = 0;
                for (int h = 0; h < 24 && beds.Count > 0 && !who.Person.IsBusiness; h++)
                {
                    if (!Asleep(who.Routine, h)) continue;
                    // With more than one bed, they take the quietest.
                    int quietest = int.MaxValue, culprit = 0;
                    foreach (Furniture bed in beds)
                    {
                        int worst = 0, by = 0;
                        foreach (NoiseSource s in hourly[h])
                        {
                            if (s.Owner == who.Id) continue;
                            int[][,] map = From(s);
                            for (int x = bed.X; x < bed.X + bed.Width; x++)
                                for (int y = bed.Y; y < bed.Y + bed.Depth; y++)
                                    if (map[floor][x, y] > worst)
                                    {
                                        worst = map[floor][x, y];
                                        by = s.Owner;
                                    }
                        }
                        if (worst < quietest)
                        {
                            quietest = worst;
                            culprit = by;
                        }
                    }
                    if (quietest <= ToleranceOf(who.Person)) continue;
                    hours++;
                    blame.TryGetValue(culprit, out int times);
                    blame[culprit] = times + 1;
                }
                result[who.Id] = new Disturbance(hours, blame.Count == 0 ? 0
                    : blame.OrderByDescending(b => b.Value).ThenBy(b => b.Key).First().Key);
            }
            return result;
        }

        /// <summary>What would happen if this person moved into apartment id.</summary>
        public static void Preview(FloorGrid[] floors, Tenancy tenancy, int id, Person person,
            out Disturbance suffered, out List<int> woken)
        {
            List<Resident> now = Residents(tenancy).Where(r => r.Id != id).ToList();
            Dictionary<int, Disturbance> before = Evaluate(floors, now);
            now.Add(Living(id, person, tenancy.Day));
            Dictionary<int, Disturbance> after = Evaluate(floors, now);
            suffered = after[id];
            woken = after.Keys.Where(n => n != id && after[n].Hours > before[n].Hours)
                .OrderBy(n => n).ToList();
        }
    }
}
