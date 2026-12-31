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

        private static readonly string[] Neighbourly =
        {
            "Lovely day, isn't it?", "Did someone move in next door?", "The pipes are noisy tonight.",
            "I should call my mum.", "Who left junk in the hall?"
        };
        private static readonly string[] Barista =
        {
            "One flat white!", "We're out of oat milk.", "Next, please!", "Lovely regulars here."
        };
        private static readonly string[] Designer =
        {
            "Move it two pixels left.", "Who took the good ruler?", "Sketch number forty.", "It needs more air."
        };
        private const int MostBubbles = 2;
        private static readonly string[][] Conversations =
        {
            new[] { "Hi, neighbour!", "Oh, hello!", "Sleeping well here?", "Mostly. You?" },
            new[] { "Coffee?", "Always.", "I'll bring it next time.", "Deal." },
            new[] { "Seen the landlord?", "Busy moving furniture.", "Again?", "Again." }
        };
        private int talk = -1; // which conversation is running

        /// <summary>Two residents take turns; everyone else stays quiet.</summary>
        public void Converse(int a, int b, float seconds)
        {
            if (talk < 0) talk = Random.Range(0, Conversations.Length);
            int turn = Mathf.Min((int)(seconds / 2.5f), 3);
            lines.Clear();
            lines[turn % 2 == 0 ? a : b] = Conversations[talk][turn];
        }

        public void EndConversation()
        {
            if (talk < 0) return;
            talk = -1;
            lines.Clear();
        }

        private readonly Dictionary<int, string> lines = new Dictionary<int, string>();
        private readonly Dictionary<int, float> timers = new Dictionary<int, float>();

        public string Line(int id) => lines.TryGetValue(id, out string line) ? line : null;

        public void Update(FloorGrid grid, Tenancy tenancy, ICollection<int> home,
            ICollection<int> complete, float time, System.Func<int, int> keptAwakeBy = null)
        {
            foreach (int id in timers.Keys.Where(k => !home.Contains(k)).ToList())
            {
                timers.Remove(id);
                lines.Remove(id);
            }

            foreach (int id in home)
            {
                if (!timers.TryGetValue(id, out float left)) left = Random.Range(1f, 4f);
                left -= time;
                if (left <= 0f)
                {
                    if (lines.Remove(id)) left = Random.Range(5f, 12f); // quiet for a while
                    else if (lines.Count >= MostBubbles) left = Random.Range(1f, 3f); // wait for a turn
                    else
                    {
                        // Someone kept awake complains about it, by name, half the time.
                        int noisy = keptAwakeBy == null ? 0 : keptAwakeBy(id);
                        lines[id] = noisy != 0 && Random.value < 0.5f
                                ? (tenancy.Tenant(noisy)?.Name ?? "That studio") + " again! I can't sleep."
                            : tenancy.IsOccupied(id) || tenancy.IsStudio(id) ? Pick(grid, tenancy, id, complete.Contains(id))
                            : Any(Random.value < 0.5f ? Random_ : Neighbourly);
                        left = Showing;
                    }
                }
                timers[id] = left;
            }
        }

        // Half the time about their home, otherwise anything.
        private static string Pick(FloorGrid grid, Tenancy tenancy, int id, bool complete)
        {
            if (tenancy.IsStudio(id)) return Any(Designer);
            if (tenancy.IsBusiness(id)) return Any(Barista);
            if (Random.value < 0.5f) return Any(Random_);

            var about = new List<string>();
            if (tenancy.Mood(id) >= 70) about.AddRange(Happy);
            if (tenancy.Mood(id) < Tenancy.UnhappyBelow) about.AddRange(Unhappy);
            Person person = tenancy.Tenant(id);
            about.Add(person.Quote);
            foreach (string hint in Happiness.Hints(grid, id, person, complete))
            {
                if (hint == "A sofa would help") about.Add("I wish I had a sofa.");
                else if (hint == "A table would help") about.Add("Eating on the floor again...");
                else if (hint == "A TV would help") about.Add("The evenings drag without a TV.");
                else if (hint == "The TV needs a seat in front of it") about.Add("Am I meant to watch standing up?");
                else about.Add("Something's missing here!");
            }
            return about.Count > 0 ? Any(about) : Any(Random_);
        }

        private static string Any(IReadOnlyList<string> list) => list[Random.Range(0, list.Count)];
    }
}
