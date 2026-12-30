using System.Collections.Generic;
using System.Linq;
using EstateEmpire.Core;
using UnityEngine;

namespace EstateEmpire.Game
{
    /// <summary>Somewhere a resident should be just now, such as in front of the TV.</summary>
    public struct Post
    {
        public Spot Spot;
        public int Unit; // the apartment the spot is in
        public string Doing;
    }

    /// <summary>Where each tenant is. Only for show: rent does not depend on it.</summary>
    public class TenantWalkers
    {
        /// <summary>
        /// A walker is known by its apartment number. Further workers of a business add this
        /// once each.
        /// </summary>
        public const int Staff = 1000;

        public static int Unit(int key) => key % Staff;
        private const float Brisk = 2.2f;

        private const float Speed = 2.5f; // squares per second
        private const float Rest = 2f; // seconds at each stop

        private class Walker
        {
            public Vector2 Position;
            public Spot At;
            public readonly Queue<Spot> Path = new Queue<Spot>();
            public float Wait;
            public bool Meeting;
            public Post? Post;
            public bool Leaving; // on the way out of the building
            public float Alpha; // 0 is invisible; rises on arrival, falls on the way out
            public Vector2 Heading; // direction of the last step, kept while fading away
        }

        // Fading follows the distance walked, so it looks the same at every game speed.
        private const float FadeSquares = 3f; // walked while appearing or disappearing
        private const float Approach = 2f; // squares outside the door where arrivals appear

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
            var idle = walkers.Where(w => w.Value.Path.Count == 0 && !w.Value.Leaving
                    && w.Value.Post == null).Select(w => w.Key)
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

        /// <summary>How solid this person is drawn, 0 to 1.</summary>
        public float Alpha(int id) => walkers.TryGetValue(id, out Walker w) ? w.Alpha : 0f;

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

        public bool Has(int key) => walkers.ContainsKey(key);

        public IEnumerable<int> Keys => walkers.Keys;

        /// <summary>True when someone is standing at the stairs, ready to change floor.</summary>
        public bool AtStairs(FloorGrid grid, int key) => walkers.TryGetValue(key, out Walker w)
            && !w.Leaving && w.Path.Count == 0 && grid.Stairs.Contains((w.At.X, w.At.Y));

        /// <summary>Takes someone up or down the stairs, which are in the same place on each floor.</summary>
        public void Hand(int key, TenantWalkers other)
        {
            if (!walkers.TryGetValue(key, out Walker w)) return;
            walkers.Remove(key);
            w.Post = null;
            w.Meeting = false;
            w.Wait = 0f;
            w.Alpha = 0f; // they appear gradually on the other floor
            other.walkers[key] = w;
        }

        /// <summary>True once someone has reached the place they were heading for.</summary>
        public bool Arrived(int id) => walkers.TryGetValue(id, out Walker w)
            && w.Post != null && w.Path.Count == 0 && w.At.Equals(w.Post.Value.Spot);

        public string Activity(FloorGrid grid, int id)
        {
            if (!walkers.TryGetValue(id, out Walker w)) return "Away";
            if (Arrived(id)) return w.Post.Value.Doing;
            if (w.Post != null) return "On the way: " + w.Post.Value.Doing.ToLower();
            bool walking = w.Path.Count > 0;
            Spot spot = walking ? w.Path.Last() : w.At;
            Furniture item = FurnitureRules.At(grid, spot.X, spot.Y);
            string place = item == null ? "a spot at home" : "the " + Furniture.NameOf(item.Type);
            return (walking ? "Walking to " : "At ") + place;
        }

        /// <summary>away says whose routine has them out of the building right now.</summary>
        public void Update(FloorGrid grid, RoomMap rooms, ICollection<int> home,
            System.Func<int, bool> away, float time, System.Func<Spot, bool> exit,
            bool outdoors, System.Func<int, Post?> post)
        {
            foreach (int id in walkers.Keys.Where(k => !home.Contains(k)).ToList())
                walkers.Remove(id);
            Meet(grid, time);

            foreach (int key in home)
            {
                int id = Unit(key);
                bool isOut = away(id);
                if (!walkers.TryGetValue(key, out Walker w))
                {
                    if (isOut) continue;
                    // Someone expected somewhere heads straight there.
                    Post? due = post(key);
                    Spot first;
                    if (due != null) first = due.Value.Spot;
                    else if (!Goal(grid, id, out first)) continue;
                    // A new tenant arrives from outside, if there is a way in.
                    List<Spot> way = Walking.Path(grid, id, exit, first, due?.Unit ?? 0);
                    w = walkers[key] = new Walker { At = way != null ? way[0] : first };
                    w.Position = Point(grid, w.At);
                    if (way != null) foreach (Spot s in way) w.Path.Enqueue(s);
                    // Through a front door, they start a little further out and walk up to it.
                    if (outdoors && way != null && way.Count > 1)
                        w.Position += (Point(grid, way[0]) - Point(grid, way[1])).normalized * Approach;
                }

                w.Post = isOut || w.Meeting ? null : post(key);

                if (isOut && !w.Leaving) Leave(grid, id, w, exit);
                else if (!isOut) w.Leaving = false;

                // How far anyone gets this frame.
                // Someone with somewhere to be walks briskly, or far flats would never get there.
                float step = Speed * time * (w.Post != null ? Brisk : 1f);

                // Upstairs they are gone at the stairs; downstairs they walk on past the door.
                if (w.Leaving && w.Path.Count == 0)
                {
                    if (outdoors) w.Position += w.Heading * step;
                    w.Alpha -= step / FadeSquares;
                    if (!outdoors || w.Alpha <= 0f) walkers.Remove(key);
                    continue;
                }

                if (w.Path.Count > 0)
                {
                    // At high game speeds one frame covers several steps of the path.
                    float reach = step;
                    while (reach > 0f && w.Path.Count > 0)
                    {
                        Vector2 target = Point(grid, w.Path.Peek());
                        float distance = Vector2.Distance(w.Position, target);
                        if (distance > 0.01f) w.Heading = (target - w.Position) / distance;
                        w.Position = Vector2.MoveTowards(w.Position, target, reach);
                        reach -= distance;
                        if (reach >= 0f) w.At = w.Path.Dequeue();
                    }
                    if (w.Path.Count == 0) w.Wait = Rest;

                    w.Alpha = Mathf.Min(1f, w.Alpha + step / FadeSquares);
                    // Heading for the stairs, they fade as they get near.
                    if (w.Leaving && !outdoors)
                        w.Alpha = Mathf.Min(w.Alpha, Remaining(grid, w) / FadeSquares);
                }
                else if ((w.Alpha = Mathf.Min(1f, w.Alpha + step / FadeSquares)) > 0f && !w.Meeting)
                {
                    Spot here = w.At;
                    int inside = grid.GetUnit(here.X, here.Y, here.Side); // maybe a neighbour's
                    if (w.Post is Post p)
                    {
                        if (!here.Equals(p.Spot) && (w.Wait -= time) <= 0f) Walk(grid, id, w, p.Spot, p.Unit, inside);
                    }
                    else if (((w.Wait -= time) <= 0f || inside != id && inside != 0)
                        && Goal(grid, id, out Spot goal))
                        Walk(grid, id, w, goal, inside, 0);
                }
            }
        }

        private static void Walk(FloorGrid grid, int id, Walker w, Spot goal, int also, int andAlso)
        {
            Spot here = w.At;
            List<Spot> way = Walking.Path(grid, id, s => s.Equals(here), goal, also, andAlso);
            if (way != null) foreach (Spot s in way) w.Path.Enqueue(s);
            else w.Wait = Rest;
        }

        // Squares still to walk.
        private static float Remaining(FloorGrid grid, Walker w)
        {
            float sum = 0f;
            Vector2 from = w.Position;
            foreach (Spot s in w.Path)
            {
                sum += Vector2.Distance(from, Point(grid, s));
                from = Point(grid, s);
            }
            return sum;
        }

        // The arrival route, walked backwards: to the nearest front door, or stairs upstairs.
        private static void Leave(FloorGrid grid, int id, Walker w, System.Func<Spot, bool> exit)
        {
            w.Leaving = true;
            w.Path.Clear();
            List<Spot> way = Walking.Path(grid, id, exit, w.At,
                grid.GetUnit(w.At.X, w.At.Y, w.At.Side));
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
