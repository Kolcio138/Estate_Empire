using System.Collections.Generic;
using System.Linq;

namespace EstateEmpire.Core
{
    public enum RoomClass { None, Bedroom, Bathroom, Kitchen, LivingRoom, Cafe, Studio }

    /// <summary>
    /// Remembers which class belongs to which room. Rooms are re-detected after every change,
    /// so a class is tied to the exact set of square quarters the room covers.
    /// </summary>
    public class RoomClasses
    {
        public class Entry
        {
            public RoomClass Class { get; }

            /// <summary>Quarter numbers (see Key), in ascending order.</summary>
            public IReadOnlyList<int> Quarters { get; }

            public Entry(RoomClass roomClass, IReadOnlyList<int> quarters)
            {
                Class = roomClass;
                Quarters = quarters;
            }
        }

        // Keyed by the first quarter of the room.
        private readonly Dictionary<int, Entry> entries = new Dictionary<int, Entry>();
        private readonly FloorGrid grid;

        internal RoomClasses(FloorGrid grid)
        {
            this.grid = grid;
        }

        public IEnumerable<Entry> Entries => entries.OrderBy(e => e.Key).Select(e => e.Value);

        public RoomClass Get(RoomMap map, int room)
        {
            List<int> quarters = QuartersOf(map, room);
            return entries.TryGetValue(quarters[0], out Entry e) && e.Quarters.SequenceEqual(quarters)
                ? e.Class : RoomClass.None;
        }

        public void Set(RoomMap map, int room, RoomClass roomClass)
        {
            List<int> quarters = QuartersOf(map, room);
            if (roomClass == RoomClass.None) entries.Remove(quarters[0]);
            else entries[quarters[0]] = new Entry(roomClass, quarters);
        }

        /// <summary>Used when loading a save.</summary>
        public void Add(Entry entry) => entries[entry.Quarters[0]] = entry;

        /// <summary>
        /// Forgets classes of rooms that no longer exist in that exact shape. Call this when an
        /// edit is finished, not while it is still being previewed.
        /// </summary>
        public void Prune(RoomMap map)
        {
            var alive = new HashSet<int>();
            for (int room = 0; room < map.Rooms.Count; room++)
                if (Get(map, room) != RoomClass.None)
                    alive.Add(QuartersOf(map, room)[0]);

            foreach (int key in entries.Keys.Where(k => !alive.Contains(k)).ToList())
                entries.Remove(key);
        }

        private int Key(int x, int y, int side) => (x * grid.Height + y) * 4 + side;

        private List<int> QuartersOf(RoomMap map, int room)
        {
            var quarters = new List<int>();
            for (int x = 0; x < grid.Width; x++)
                for (int y = 0; y < grid.Height; y++)
                    for (int s = 0; s < 4; s++)
                        if (map.RoomIndexAt(x, y, (Side)s) == room)
                            quarters.Add(Key(x, y, s));
            return quarters;
        }
    }
}
