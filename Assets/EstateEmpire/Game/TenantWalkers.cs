using System.Collections.Generic;
using System.Linq;
using EstateEmpire.Core;
using UnityEngine;

namespace EstateEmpire.Game
{
    /// <summary>Where each tenant is. Only for show: rent does not depend on it.</summary>
    public class TenantWalkers
    {
        private const float Speed = 2.5f; // squares per second
        private const float Rest = 2f; // seconds at each stop

        private class Walker
        {
            public Vector2 Position;
            public Spot At;
            public readonly Queue<Spot> Path = new Queue<Spot>();
            public float Wait;
            public bool Meeting;
            public bool Leaving; // on the way out of the building
        }

        private readonly Dictionary<int, Walker> walkers = new Dictionary<int, Walker>();

        private const float Talk = 10f; // seconds two residents stay at the corner
        private float untilMeeting = 6f, talked;
        private int first, second; // who is meeting, 0 if nobody

        /// <summary>True while two residents sit together at the common corner.</summary>
        public bool Talking(out int a, out int b, out float seconds)
        {
            a = first;
            b = second;
            seconds = talked;
            return first != 0 && talked > 0f;
        }

        private void Meet(FloorGrid grid, float time)
        {
            if (first != 0)
            {
                // Anyone who has to leave ends the meeting.
                if (walkers.TryGetValue(first, out Walker a) && walkers.TryGetValue(second, out Walker b)
                    && !a.Leaving && !b.Leaving)
                {
                    if (a.Path.Count > 0 || b.Path.Count > 0) return; // still on the way
                    talked += time;
                    if (talked < Talk) return;
                }
                foreach (Walker w in walkers.Values) w.Meeting = false;
                first = second = 0;
                talked = 0f;
                untilMeeting = 12f;
                return;
            }

            if ((untilMeeting -= time) > 0f) return;
            var spots = Career.MeetingSpots(grid);
            var idle = walkers.Where(w => w.Value.Path.Count == 0 && !w.Value.Leaving).Select(w => w.Key)
                .OrderBy(_ => Random.value).ToList();
            if (spots.Count < 2 || idle.Count < 2) return;

            // One spot by chance, then the one nearest to it, so the two can talk.
            var one = spots[Random.Range(0, spots.Count)];
            var two = spots.Where(s => s != one)
                .OrderBy(s => (s.x - one.x) * (s.x - one.x) + (s.y - one.y) * (s.y - one.y)).First();
            var seats = new[] { one, two };

            var ways = new List<List<Spot>>();
            for (int i = 0; i < 2; i++)
            {
                Spot here = walkers[idle[i]].At;
                ways.Add(Walking.Path(grid, idle[i], s => s.Equals(here),
                    new Spot(seats[i].x, seats[i].y, Side.North)));
            }
            if (ways[0] == null || ways[1] == null)
            {
                untilMeeting = 2f;
                return;
            }
            first = idle[0];
            second = idle[1];
            for (int i = 0; i < 2; i++)
            {
                walkers[idle[i]].Meeting = true;
                foreach (Spot s in ways[i]) walkers[idle[i]].Path.Enqueue(s);
            }
        }

        public IEnumerable<KeyValuePair<int, Vector2>> Positions =>
            walkers.Select(w => new KeyValuePair<int, Vector2>(w.Key, w.Value.Position));

        /// <summary>The apartment of the tenant under this point, or 0 if there is none.</summary>
        public int TenantAt(Vector2 point) => walkers
            .Where(w => (w.Value.Position - point).sqrMagnitude < 0.2f)
            .Select(w => w.Key)
            .FirstOrDefault();

        public bool TryGetPosition(int id, out Vector2 position)
        {
            bool found = walkers.TryGetValue(id, out Walker w);
            position = found ? w.Position : Vector2.zero;
            return found;
        }

        public string Activity(FloorGrid grid, int id)
        {
            if (!walkers.TryGetValue(id, out Walker w)) return "Away";
            bool walking = w.Path.Count > 0;
            Spot spot = walking ? w.Path.Last() : w.At;
            Furniture item = FurnitureRules.At(grid, spot.X, spot.Y);
            string place = item == null ? "a spot at home" : "the " + item.Type.ToString().ToLower();
            return (walking ? "Walking to " : "At ") + place;
        }

        /// <summary>away says whose routine has them out of the building right now.</summary>
        public void Update(FloorGrid grid, RoomMap rooms, ICollection<int> home,
            System.Func<int, bool> away, float time)
        {
            foreach (int id in walkers.Keys.Where(k => !home.Contains(k)).ToList())
                walkers.Remove(id);
            Meet(grid, time);

            foreach (int id in home)
            {
                bool isOut = away(id);
                if (!walkers.TryGetValue(id, out Walker w))
                {
                    if (isOut) continue;
                    if (!Goal(grid, id, out Spot first)) continue;
                    // A new tenant arrives from outside, if there is a way in.
                    List<Spot> way = Walking.Path(grid, id,
                        s => rooms.RoomIndexAt(s.X, s.Y, s.Side) < 0, first);
                    w = walkers[id] = new Walker { At = way != null ? way[0] : first };
                    w.Position = Point(grid, w.At);
                    if (way != null) foreach (Spot s in way) w.Path.Enqueue(s);
                }

                if (isOut && !w.Leaving) Leave(grid, rooms, id, w);
                else if (!isOut) w.Leaving = false;

                // Gone once outside, or at once if there is no way out.
                if (w.Leaving && w.Path.Count == 0)
                {
                    walkers.Remove(id);
                    continue;
                }

                if (w.Path.Count > 0)
                {
                    // At high game speeds one frame covers several steps of the path.
                    float reach = Speed * time;
                    while (reach > 0f && w.Path.Count > 0)
                    {
                        Vector2 target = Point(grid, w.Path.Peek());
                        float distance = Vector2.Distance(w.Position, target);
                        w.Position = Vector2.MoveTowards(w.Position, target, reach);
                        reach -= distance;
                        if (reach >= 0f) w.At = w.Path.Dequeue();
                    }
                    if (w.Path.Count == 0) w.Wait = Rest;
                }
                else if (!w.Meeting && (w.Wait -= time) <= 0f && Goal(grid, id, out Spot goal))
                {
                    Spot here = w.At;
                    List<Spot> way = Walking.Path(grid, id, s => s.Equals(here), goal);
                    if (way != null) foreach (Spot s in way) w.Path.Enqueue(s);
                    else w.Wait = Rest;
                }
            }
        }

        // The arrival route, walked backwards: through the nearest front door to outside.
        private static void Leave(FloorGrid grid, RoomMap rooms, int id, Walker w)
        {
            w.Leaving = true;
            w.Path.Clear();
            List<Spot> way = Walking.Path(grid, id, s => rooms.RoomIndexAt(s.X, s.Y, s.Side) < 0, w.At);
            if (way == null) return;
            way.Reverse();
            foreach (Spot s in way) w.Path.Enqueue(s);
        }

        // A random piece of the tenant's furniture, or any of their floor if there is none.
        private static bool Goal(FloorGrid grid, int id, out Spot goal)
        {
            var spots = grid.Furniture
                .Where(f => f.Type != FurnitureType.Table && grid.GetUnit(f.X, f.Y, Side.North) == id)
                .Select(f => new Spot(f.X, f.Y, Side.North))
                .ToList();

            if (spots.Count == 0)
                for (int x = 0; x < grid.Width; x++)
                    for (int y = 0; y < grid.Height; y++)
                        if (grid.GetUnit(x, y, Side.North) == id
                            && FurnitureRules.At(grid, x, y)?.Type != FurnitureType.Table)
                            spots.Add(new Spot(x, y, Side.North));

            goal = spots.Count > 0 ? spots[Random.Range(0, spots.Count)] : default(Spot);
            return spots.Count > 0;
        }

        // The middle of the square, or of the quarter where a diagonal cuts the square.
        private static Vector2 Point(FloorGrid grid, Spot s)
        {
            var point = new Vector2(s.X + 0.5f, s.Y + 0.5f);
            if (grid.GetDiagonal(s.X, s.Y) == Diagonal.None) return point;
            Vector2 toward = s.Side == Side.North ? Vector2.up
                : s.Side == Side.South ? Vector2.down
                : s.Side == Side.East ? Vector2.right : Vector2.left;
            return point + toward * 0.3f;
        }
    }
}
