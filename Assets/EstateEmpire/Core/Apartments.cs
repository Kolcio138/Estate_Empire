using System.Collections.Generic;
using System.Linq;

namespace EstateEmpire.Core
{
    /// <summary>
    /// Apartments are numbered from 1. The number is stored on square quarters, so an
    /// apartment survives walls being added or removed inside it.
    /// Rooms that belong to no apartment count as corridors.
    /// </summary>
    public static class Apartments
    {
        private const int Outside = -1;

        public static List<int> Ids(FloorGrid grid)
        {
            var ids = new SortedSet<int>();
            ForEachQuarter(grid, (x, y, side) => ids.Add(grid.GetUnit(x, y, side)));
            ids.Remove(0);
            return ids.ToList();
        }

        /// <summary>Apartment numbers found in a room. More than one is a conflict.</summary>
        public static List<int> InRoom(FloorGrid grid, RoomMap map, int room)
        {
            var ids = new SortedSet<int>();
            ForEachQuarter(grid, (x, y, side) =>
            {
                if (map.RoomIndexAt(x, y, side) == room) ids.Add(grid.GetUnit(x, y, side));
            });
            ids.Remove(0);
            return ids.ToList();
        }

        /// <summary>Gives the whole room to an apartment, or to none with id 0.</summary>
        public static void SetRoom(FloorGrid grid, RoomMap map, int room, int id)
        {
            ForEachQuarter(grid, (x, y, side) =>
            {
                if (map.RoomIndexAt(x, y, side) == room) grid.SetUnit(x, y, side, id);
            });
        }

        /// <summary>
        /// Rooms that a rectangle touches and that belong to no apartment yet. The corners may
        /// be given in any order.
        /// </summary>
        public static List<int> FreeRoomsTouching(FloorGrid grid, RoomMap map,
            float ax, float ay, float bx, float by)
        {
            float left = System.Math.Min(ax, bx), right = System.Math.Max(ax, bx);
            float bottom = System.Math.Min(ay, by), top = System.Math.Max(ay, by);
            var touched = new SortedSet<int>();
            ForEachQuarter(grid, (x, y, side) =>
            {
                // The box round this triangle of the square.
                float x0 = x + (side == Side.East ? 0.5f : 0f), x1 = x + (side == Side.West ? 0.5f : 1f);
                float y0 = y + (side == Side.North ? 0.5f : 0f), y1 = y + (side == Side.South ? 0.5f : 1f);
                if (x1 <= left || x0 >= right || y1 <= bottom || y0 >= top) return;
                int room = map.RoomIndexAt(x, y, side);
                if (room >= 0) touched.Add(room);
            });
            return touched.Where(room => InRoom(grid, map, room).Count == 0).ToList();
        }

        /// <summary>
        /// Makes one new apartment of the rooms. Returns its number, or 0 for none. Without a
        /// wanted number it takes the lowest unused one.
        /// </summary>
        public static int Create(FloorGrid grid, RoomMap map, List<int> rooms, int wanted = 0)
        {
            if (rooms.Count == 0) return 0;
            List<int> used = Ids(grid);
            int id = wanted > 0 ? wanted : 1;
            while (wanted == 0 && used.Contains(id)) id++;
            foreach (int room in rooms) SetRoom(grid, map, room, id);
            return id;
        }

        public static void Delete(FloorGrid grid, int id)
        {
            ForEachQuarter(grid, (x, y, side) =>
            {
                if (grid.GetUnit(x, y, side) == id) grid.SetUnit(x, y, side, 0);
            });
        }

        /// <summary>After a finished edit: a room holding one apartment number belongs to it entirely.</summary>
        public static void Normalize(FloorGrid grid, RoomMap map)
        {
            for (int room = 0; room < map.Rooms.Count; room++)
            {
                List<int> ids = InRoom(grid, map, room);
                if (ids.Count == 1) SetRoom(grid, map, room, ids[0]);
            }
        }

        public const int CafeTables = 2, CafeChairs = 2, StudioDesks = 2, StudioChairs = 2;

        /// <summary>What is missing. An empty list means the apartment is complete.</summary>
        public static List<string> Problems(FloorGrid grid, RoomMap map, int id,
            bool cafe = false, bool studio = false)
        {
            cafe |= studio; // a studio is a business too: it needs a bathroom, not a home
            var problems = new List<string>();
            var owners = new List<List<int>>();
            for (int room = 0; room < map.Rooms.Count; room++) owners.Add(InRoom(grid, map, room));

            var mine = new HashSet<int>(
                Enumerable.Range(0, owners.Count).Where(r => owners[r].Contains(id)));
            if (mine.Count == 0)
            {
                problems.Add("No enclosed rooms");
                return problems;
            }

            foreach (int other in mine.SelectMany(r => owners[r]).Where(o => o != id).Distinct())
                problems.Add("Shares a room with apartment " + other);

            RoomClass[] rooms = cafe ? new[] { RoomClass.Bathroom }
                : new[] { RoomClass.Bedroom, RoomClass.Bathroom, RoomClass.Kitchen };
            if (cafe)
            {
                // Only what stands in the right room counts, so nothing can hide in the bathroom.
                RoomClass main = studio ? RoomClass.Studio : RoomClass.Cafe;
                string word = studio ? "studio" : "café";
                List<int> serving = mine.Where(r => grid.Classes.Get(map, r) == main).ToList();
                if (serving.Count == 0) problems.Add("Needs a " + word + " room");
                else
                {
                    void Need(FurnitureType type, int count, string words)
                    {
                        if (grid.Furniture.Count(f => f.Type == type
                                && serving.Contains(map.RoomIndexAt(f.X, f.Y, Side.North))) < count)
                            problems.Add(words);
                    }
                    if (studio)
                    {
                        Need(FurnitureType.Desk, StudioDesks, "Studio room needs " + StudioDesks + " desks");
                        Need(FurnitureType.Chair, StudioChairs, "Studio room needs " + StudioChairs + " chairs");
                    }
                    else
                    {
                        Need(FurnitureType.Counter, 1, "Café room needs a counter");
                        Need(FurnitureType.Table, CafeTables, "Café room needs " + CafeTables + " tables");
                        Need(FurnitureType.Chair, CafeChairs, "Café room needs " + CafeChairs + " chairs");
                    }
                }
            }

            foreach (RoomClass needed in rooms)
            {
                List<int> classed = mine.Where(r => grid.Classes.Get(map, r) == needed).ToList();
                if (classed.Count == 0)
                {
                    problems.Add("Needs a " + needed.ToString().ToLower());
                    continue;
                }

                // One properly furnished room of each kind is enough.
                // A café's bathroom needs no shower.
                List<FurnitureType> Missing(int room) => Furniture.RequiredFor(needed)
                    .Where(type => !cafe || type != FurnitureType.Shower)
                    .Where(type => !grid.Furniture.Any(f =>
                        f.Type == type && map.RoomIndexAt(f.X, f.Y, Side.North) == room))
                    .ToList();

                if (classed.All(r => Missing(r).Count > 0))
                    foreach (FurnitureType type in Missing(classed[0]))
                        problems.Add(needed + " needs a " + type.ToString().ToLower());
            }

            int junk = grid.Furniture.Count(f =>
                f.Type == FurnitureType.Junk && mine.Contains(map.RoomIndexAt(f.X, f.Y, Side.North)));
            if (junk > 0) problems.Add("Old junk to throw out: " + junk);

            List<(int, int)> doors = Doors(grid, map);

            // Public space: outside, plus corridors reachable from outside through doors.
            var open = new HashSet<int> { Outside };
            foreach (var (x, y) in grid.Stairs)
            {
                int room = map.RoomIndexAt(x, y, Side.North);
                if (room >= 0 && owners[room].Count == 0) open.Add(room);
            }
            Spread(open, doors, r => owners[r].Count == 0);

            // Start in the rooms that have a door to public space, then walk through own doors.
            var reached = new HashSet<int>();
            foreach (var (a, b) in doors)
            {
                if (mine.Contains(a) && open.Contains(b)) reached.Add(a);
                if (mine.Contains(b) && open.Contains(a)) reached.Add(b);
            }

            if (reached.Count == 0)
                problems.Add("Needs an entrance door");
            else
            {
                Spread(reached, doors, mine.Contains);
                int cutOff = mine.Count - reached.Count;
                if (cutOff > 0) problems.Add("Rooms not reachable by door: " + cutOff);
            }

            return problems;
        }

        private static void Spread(HashSet<int> set, List<(int, int)> doors, System.Func<int, bool> allowed)
        {
            bool grew = true;
            while (grew)
            {
                grew = false;
                foreach (var (a, b) in doors)
                {
                    if (set.Contains(a) && b != Outside && !set.Contains(b) && allowed(b)) grew = set.Add(b);
                    else if (set.Contains(b) && a != Outside && !set.Contains(a) && allowed(a)) grew = set.Add(a);
                }
            }
        }

        // Every door as the pair of rooms on its two sides.
        private static List<(int, int)> Doors(FloorGrid grid, RoomMap map)
        {
            var doors = new List<(int, int)>();
            int At(int x, int y, Side side) =>
                x < 0 || y < 0 || x >= grid.Width || y >= grid.Height ? Outside : map.RoomIndexAt(x, y, side);

            for (int x = 0; x < grid.Width; x++)
                for (int y = 0; y <= grid.Height; y++)
                    if (grid.GetOpening(new Edge(true, x, y)) == Opening.Door)
                        doors.Add((At(x, y - 1, Side.North), At(x, y, Side.South)));

            for (int x = 0; x <= grid.Width; x++)
                for (int y = 0; y < grid.Height; y++)
                    if (grid.GetOpening(new Edge(false, x, y)) == Opening.Door)
                        doors.Add((At(x - 1, y, Side.East), At(x, y, Side.West)));

            for (int x = 0; x < grid.Width; x++)
                for (int y = 0; y < grid.Height; y++)
                    if (grid.GetDiagonalOpening(x, y) == Opening.Door)
                        doors.Add((At(x, y, Side.North),
                            At(x, y, grid.GetDiagonal(x, y) == Diagonal.Slash ? Side.East : Side.West)));

            return doors;
        }

        private static void ForEachQuarter(FloorGrid grid, System.Action<int, int, Side> action)
        {
            for (int x = 0; x < grid.Width; x++)
                for (int y = 0; y < grid.Height; y++)
                    for (int s = 0; s < 4; s++)
                        action(x, y, (Side)s);
        }
    }
}
