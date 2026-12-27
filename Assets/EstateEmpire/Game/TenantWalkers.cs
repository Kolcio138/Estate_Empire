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
        }

        private readonly Dictionary<int, Walker> walkers = new Dictionary<int, Walker>();

        public IEnumerable<Vector2> Positions => walkers.Values.Select(w => w.Position);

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

        public void Update(FloorGrid grid, RoomMap rooms, Tenancy tenancy, float time)
        {
            foreach (int id in walkers.Keys.Where(k => !tenancy.IsOccupied(k)).ToList())
                walkers.Remove(id);

            foreach (int id in tenancy.Occupied)
            {
                if (!walkers.TryGetValue(id, out Walker w))
                {
                    if (!Goal(grid, id, out Spot first)) continue;
                    // A new tenant arrives from outside, if there is a way in.
                    List<Spot> way = Walking.Path(grid, id,
                        s => rooms.RoomIndexAt(s.X, s.Y, s.Side) < 0, first);
                    w = walkers[id] = new Walker { At = way != null ? way[0] : first };
                    w.Position = Point(grid, w.At);
                    if (way != null) foreach (Spot s in way) w.Path.Enqueue(s);
                }

                if (w.Path.Count > 0)
                {
                    Vector2 target = Point(grid, w.Path.Peek());
                    w.Position = Vector2.MoveTowards(w.Position, target, Speed * time);
                    if ((w.Position - target).sqrMagnitude < 0.0001f) w.At = w.Path.Dequeue();
                    if (w.Path.Count == 0) w.Wait = Rest;
                }
                else if ((w.Wait -= time) <= 0f && Goal(grid, id, out Spot goal))
                {
                    Spot here = w.At;
                    List<Spot> way = Walking.Path(grid, id, s => s.Equals(here), goal);
                    if (way != null) foreach (Spot s in way) w.Path.Enqueue(s);
                    else w.Wait = Rest;
                }
            }
        }

        // A random piece of the tenant's furniture, or any of their floor if there is none.
        private static bool Goal(FloorGrid grid, int id, out Spot goal)
        {
            var spots = grid.Furniture
                .Where(f => grid.GetUnit(f.X, f.Y, Side.North) == id)
                .Select(f => new Spot(f.X, f.Y, Side.North))
                .ToList();

            if (spots.Count == 0)
                for (int x = 0; x < grid.Width; x++)
                    for (int y = 0; y < grid.Height; y++)
                        if (grid.GetUnit(x, y, Side.North) == id)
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
