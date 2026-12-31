using System.Collections.Generic;
using System.Linq;

namespace EstateEmpire.Core
{
    // The names are written into save files: never rename or reuse one.
    public enum Topic
    {
        Bookshelves, Wardrobes, Soundproofing, SturdyAppliances,
        Professionals, DesignStudio, Musicians,
        EfficientBuilding, Marketing, ComfortDesign
    }

    /// <summary>What it takes: money or reputation at once, or time in a design studio.</summary>
    public enum Price { Money, Reputation, Studio }

    public sealed class ResearchItem
    {
        public readonly Topic Topic;
        public readonly string Name, Effect;
        public readonly Price Price;
        public readonly int Amount; // money, reputation needed, or days in the studio
        public readonly Topic? After; // must be researched first

        private ResearchItem(Topic topic, string name, Price price, int amount, string effect,
            Topic? after = null)
        {
            Topic = topic;
            Name = name;
            Price = price;
            Amount = amount;
            Effect = effect;
            After = after;
        }

        /// <summary>All numbers are provisional. In the order the window shows them.</summary>
        public static IReadOnlyList<ResearchItem> All => new[]
        {
            new ResearchItem(Topic.Bookshelves, "Bookshelves", Price.Money, 300, "Furniture: +3 happiness"),
            new ResearchItem(Topic.Wardrobes, "Wardrobes", Price.Money, 500, "Furniture: +3 happiness", Topic.Bookshelves),
            new ResearchItem(Topic.Soundproofing, "Soundproof walls", Price.Money, 600, "Walls that stop more noise"),
            new ResearchItem(Topic.SturdyAppliances, "Sturdy appliances", Price.Money, 800, "Half as many breakdowns"),

            new ResearchItem(Topic.Professionals, "Professionals", Price.Reputation, 10, "Tenants who pay more"),
            new ResearchItem(Topic.DesignStudio, "Design studios", Price.Reputation, 15, "Lease a unit to a studio; it researches"),
            new ResearchItem(Topic.Musicians, "Musicians", Price.Reputation, 25, "Loud tenants who pay well", Topic.Soundproofing),

            new ResearchItem(Topic.EfficientBuilding, "Efficient building", Price.Studio, 7, "Walls, doors, windows 25% cheaper", Topic.DesignStudio),
            new ResearchItem(Topic.Marketing, "Marketing", Price.Studio, 10, "New tenants offer 10% more", Topic.DesignStudio),
            new ResearchItem(Topic.ComfortDesign, "Comfort design", Price.Studio, 14, "All tenants +5 happiness", Topic.DesignStudio),
        };

        public static ResearchItem Of(Topic topic) => All.First(i => i.Topic == topic);
    }

    /// <summary>Reputation and research. Reputation is a level reached, never spent.</summary>
    public partial class Tenancy
    {
        public const int HappyMood = 70; // a month this happy earns reputation
        public const int LeftUnhappy = 5, Evicted = 2; // reputation lost
        public const int BuildingDiscount = 25, MarketingBonus = 10, ComfortBonus = 5; // percent, percent, points

        private readonly HashSet<Topic> researched = new HashSet<Topic>();

        public int Reputation { get; private set; }
        public Topic? Studying { get; private set; }
        public const int WorkPerDay = 2; // what one ordinary designer does, which sets a topic's size
        public double WorkLeft { get; private set; }

        /// <summary>Work done per day. Grows with the logarithm of the designers' total skill, so every
        /// further designer adds less. One ordinary designer (skill 2) does exactly WorkPerDay.</summary>
        public double ResearchSpeed =>
            WorkPerDay * System.Math.Log(1 + ResearchPower) / System.Math.Log(1 + WorkPerDay);

        /// <summary>Days this much work takes at today's pace; 0 if nobody is working.</summary>
        public int DaysFor(double work) => ResearchPower == 0
            ? 0 : (int)System.Math.Ceiling(work / ResearchSpeed - 1e-6);

        /// <summary>Days still needed at today's pace; 0 if nobody is working.</summary>
        public int DaysLeft => DaysFor(WorkLeft);

        /// <summary>The topic the studio finished on the last day, if any.</summary>
        public Topic? JustFinished { get; private set; }

        /// <summary>Free Build has everything from the start. Not saved.</summary>
        public bool EverythingUnlocked { get; set; }

        public bool Has(Topic topic) => EverythingUnlocked || researched.Contains(topic);

        public void ChangeReputation(int by) => Reputation = System.Math.Max(0, Reputation + by);

        /// <summary>Why it cannot be researched or started now, or null if it can.</summary>
        public string WhyNotResearch(Topic topic)
        {
            ResearchItem item = ResearchItem.Of(topic);
            if (Has(topic)) return "Done";
            if (item.After is Topic first && !Has(first)) return "Needs " + ResearchItem.Of(first).Name.ToLower();
            switch (item.Price)
            {
                case Price.Money: return Money < item.Amount ? "Costs " + item.Amount : null;
                case Price.Reputation: return Reputation < item.Amount ? "Needs reputation " + item.Amount : null;
                default:
                    return Studying == topic ? "In progress"
                        : ResearchPower == 0 ? "Needs a working designer"
                        : Studying != null ? "Designers are busy" : null;
            }
        }

        /// <summary>Money and reputation topics are done at once; studio topics begin.</summary>
        public bool Research(Topic topic)
        {
            if (WhyNotResearch(topic) != null) return false;
            ResearchItem item = ResearchItem.Of(topic);
            if (item.Price == Price.Studio)
            {
                Studying = topic;
                WorkLeft = item.Amount * WorkPerDay;
                return true;
            }
            if (item.Price == Price.Money && !TrySpend(item.Amount)) return false;
            researched.Add(topic);
            return true;
        }

        // One day of work; with nobody working, the topic waits.
        private void Study()
        {
            JustFinished = null;
            if (!(Studying is Topic topic) || ResearchPower == 0) return;
            WorkLeft -= ResearchSpeed;
            if (WorkLeft > 1e-6) return; // rounding leftovers do not cost a day
            researched.Add(topic);
            JustFinished = topic;
            Studying = null;
        }

        /// <summary>The owner ends a lease, which costs some reputation.</summary>
        public void Evict(int id)
        {
            if (!IsOccupied(id)) return;
            ChangeReputation(-Evicted);
            EndLease(id);
        }

        private IEnumerable<string> ResearchLines()
        {
            if (Reputation != 0) yield return "reputation " + Reputation;
            foreach (Topic t in researched.OrderBy(t => t)) yield return "research " + t;
            if (Studying is Topic topic) yield return $"project {topic} {WorkLeft.ToString("R", System.Globalization.CultureInfo.InvariantCulture)}";
        }

        private bool LoadResearch(string[] p)
        {
            bool Named(string s, out Topic topic) =>
                System.Enum.TryParse(s, out topic) && System.Enum.IsDefined(typeof(Topic), topic);

            if (p[0] == "reputation" && p.Length == 2 && int.TryParse(p[1], out int rep)) Reputation = rep;
            else if (p[0] == "research" && p.Length == 2 && Named(p[1], out Topic done)) researched.Add(done);
            // "studying" counted days, before designers were hired one by one.
            else if ((p[0] == "project" || p[0] == "studying") && p.Length == 3 && Named(p[1], out Topic now)
                && double.TryParse(p[2], System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out double left))
            {
                Studying = now;
                WorkLeft = p[0] == "project" ? left : left * WorkPerDay;
            }
            else return false;
            return true;
        }
    }
}
