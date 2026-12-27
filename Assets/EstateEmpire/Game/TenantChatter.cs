using System.Collections.Generic;
using System.Linq;
using EstateEmpire.Core;
using UnityEngine;

namespace EstateEmpire.Game
{
    /// <summary>Speech bubbles. Only for show. Add your own lines to the lists below.</summary>
    public class TenantChatter
    {
        private const float Showing = 3f;

        private static readonly string[] Random_ =
        {
            "What's for dinner?", "Where did I put my keys?", "I should water a plant. I need a plant.",
            "Is it Monday again?", "Hmm hm hmmm...", "Five more minutes."
        };
        private static readonly string[] Happy = { "I love it here!", "Home sweet home.", "Best flat I've had." };
        private static readonly string[] Unhappy = { "I'm not staying long...", "This isn't worth it.", "Time to look elsewhere?" };

        private readonly Dictionary<int, string> lines = new Dictionary<int, string>();
        private readonly Dictionary<int, float> timers = new Dictionary<int, float>();

        public string Line(int id) => lines.TryGetValue(id, out string line) ? line : null;

        public void Update(FloorGrid grid, Tenancy tenancy, ICollection<int> complete, float time)
        {
            foreach (int id in timers.Keys.Where(k => !tenancy.IsOccupied(k)).ToList())
            {
                timers.Remove(id);
                lines.Remove(id);
            }

            foreach (int id in tenancy.Occupied)
            {
                if (!timers.TryGetValue(id, out float left)) left = Random.Range(1f, 4f);
                left -= time;
                if (left <= 0f)
                {
                    if (lines.Remove(id)) left = Random.Range(5f, 12f); // quiet for a while
                    else
                    {
                        lines[id] = Pick(grid, tenancy, id, complete.Contains(id));
                        left = Showing;
                    }
                }
                timers[id] = left;
            }
        }

        // Half the time about their home, otherwise anything.
        private static string Pick(FloorGrid grid, Tenancy tenancy, int id, bool complete)
        {
            if (Random.value < 0.5f) return Any(Random_);

            var about = new List<string>();
            if (tenancy.Mood(id) >= 70) about.AddRange(Happy);
            if (tenancy.Mood(id) < Tenancy.UnhappyBelow) about.AddRange(Unhappy);
            foreach (string hint in Happiness.Hints(grid, id, tenancy.Rent(id), complete))
            {
                if (hint == "A sofa would help") about.Add("I wish I had a sofa.");
                else if (hint == "A table would help") about.Add("Eating on the floor again...");
                else if (hint == "Rent is high for this home") about.Add("This rent is steep.");
                else about.Add("Something's missing here!");
            }
            return about.Count > 0 ? Any(about) : Any(Random_);
        }

        private static string Any(IReadOnlyList<string> list) => list[Random.Range(0, list.Count)];
    }
}
