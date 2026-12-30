using System;
using System.Collections.Generic;
using System.Linq;

namespace EstateEmpire.Core
{
    /// <summary>
    /// Rent, tenants and money. The player picks each tenant from the month's applicants.
    /// All numbers are provisional.
    /// </summary>
    public partial class Tenancy
    {
        public const int RentStep = 50; // offers are whole steps
        public const int DaysPerMonth = Calendar.DaysPerMonth;
        public const int UnhappyBelow = 40;
        public const int UnhappyDaysBeforeLeaving = 3;
        public const int ApplicantsShown = 3;
        private const int MoodStep = 10; // happiness changes gradually

        private readonly Dictionary<int, int> rents = new Dictionary<int, int>(); // occupied only
        private readonly Dictionary<int, int> daysRented = new Dictionary<int, int>(); // occupied only
        private readonly Dictionary<int, Person> tenants = new Dictionary<int, Person>();

        private readonly Dictionary<int, int> moods = new Dictionary<int, int>();
        private readonly Dictionary<int, int> unhappyDays = new Dictionary<int, int>();

        private readonly Dictionary<int, int> paid = new Dictionary<int, int>();

        /// <summary>One line for the day and money, then one per thing that has any state.</summary>
        public IEnumerable<string> SaveLines()
        {
            yield return $"money {Day} {Money}";
            foreach (int f in corridors.OrderBy(f => f)) yield return $"corridor {f}";
            foreach (string line in ResearchLines()) yield return line;
            foreach (int g in Groups) yield return $"group {g} {(AutoRepairOn(g) ? 1 : 0)}";
            foreach (var m in groupOf.OrderBy(m => m.Key)) yield return $"member {m.Key} {m.Value}";
            foreach (var b in broken.OrderBy(b => b.Key)) yield return $"broken {b.Key.id} {(int)b.Key.type} {b.Value}";
            foreach (int id in daysRented.Keys.OrderBy(i => i))
            {
                unhappyDays.TryGetValue(id, out int unhappy);
                yield return $"tenant {id} {tenants[id].Name} {Rent(id)} {DaysLived(id)} {Mood(id)} {unhappy} {TotalPaid(id)}";
            }
        }

        /// <summary>Rebuilds from SaveLines. Throws FormatException if damaged.</summary>
        public static Tenancy Load(IEnumerable<string> lines)
        {
            var t = new Tenancy();
            var unnamed = new List<int>(); // occupied in a save made before tenants had names
            bool first = true;
            foreach (string line in lines)
            {
                string[] p = line.Split(' ');
                bool named = p[0] == "tenant" && p.Length == 8;
                // These lines hold names as well as numbers.
                if (!first && t.LoadResearch(p)) continue;
                var n = new int[p.Length];
                for (int i = 1; i < p.Length; i++)
                    if (!(named && i == 2) && !int.TryParse(p[i], out n[i]))
                        throw new FormatException("Bad number in save file.");

                if (first && p[0] == "money" && p.Length == 3)
                {
                    t.Day = n[1];
                    t.Money = n[2];
                }
                else if (!first && p[0] == "corner" && p.Length == 1) t.HadCorner = true;
                else if (!first && p[0] == "corridor" && p.Length == 2) t.corridors.Add(n[1]);
                else if (!first && p[0] == "group" && p.Length == 3) t.autoRepair[n[1]] = n[2] == 1;
                else if (!first && p[0] == "member" && p.Length == 3 && t.autoRepair.ContainsKey(n[2]))
                    t.groupOf[n[1]] = n[2];
                else if (!first && p[0] == "broken" && p.Length == 4
                    && Array.IndexOf(Breakable, (FurnitureType)n[2]) >= 0)
                    t.broken[(n[1], (FurnitureType)n[2])] = n[3];
                else if (!first && named && Person.Find(p[2]) != null)
                    t.Restore(n[1], Person.Find(p[2]), n[3], n[4], n[5], n[6], n[7]);
                // Older saves: "apartment id rent listed", with four more numbers if occupied.
                else if (!first && p[0] == "apartment" && p.Length == 4) { }
                else if (!first && p[0] == "apartment" && p.Length == 8)
                {
                    t.Restore(n[1], null, n[2], n[4], n[5], n[6], n[7]);
                    unnamed.Add(n[1]);
                }
                else throw new FormatException("Damaged line in save file.");
                first = false;
            }
            if (first) throw new FormatException("The save file has no money line.");
            foreach (int id in unnamed)
                t.tenants[id] = Person.All.First(x =>
                    x.Demand == Demand.None && x.StayMonths == 0 && !t.tenants.Values.Contains(x));
            return t;
        }

        private void Restore(int id, Person person, int rent, int days, int mood, int unhappy, int sum)
        {
            rents[id] = rent;
            daysRented[id] = days;
            tenants[id] = person;
            moods[id] = mood;
            unhappyDays[id] = unhappy;
            paid[id] = sum;
        }

        /// <summary>
        /// Who is asking for this apartment this month. The same month always gives the same
        /// people, so closing and reopening the list changes nothing. The first is easy to please.
        /// </summary>
        public List<Person> Applicants(FloorGrid grid, int id)
        {
            int month = Calendar.MonthIndex(Day);
            float area = Happiness.Area(grid, id);
            List<Person> free = Enumerable.Range(0, Person.All.Count)
                .OrderBy(i => Scramble(Scramble(unchecked((uint)(id * 7919 + month * 104729))) + (uint)i))
                .Select(i => Person.All[i])
                .Where(p => !tenants.Values.Contains(p)
                    && (p.Needs == null || Has(p.Needs.Value))
                    && (p.Demand != Demand.Space || area >= Person.SpaceWanted))
                .ToList();
            Person easy = free.FirstOrDefault(p => p.Demand == Demand.None && p.StayMonths == 0);
            var list = new List<Person>();
            if (easy != null) list.Add(easy);
            // One of the kind that was unlocked, so research is noticed.
            Person special = free.FirstOrDefault(p => p.Needs != null);
            if (special != null) list.Add(special);
            list.AddRange(free.Where(p => p != easy && p != special).Take(ApplicantsShown - list.Count));
            return list;
        }

        /// <summary>Cafés asking for this unit this month.</summary>
        public List<Person> BusinessApplicants(int id)
        {
            int month = Calendar.MonthIndex(Day);
            return Enumerable.Range(0, Person.Businesses.Count)
                .OrderBy(i => Scramble(Scramble(unchecked((uint)(id * 7919 + month * 104729))) + (uint)i))
                .Select(i => Person.Businesses[i])
                .Where(p => !tenants.Values.Contains(p))
                .Take(ApplicantsShown).ToList();
        }

        public bool IsBusiness(int id) => Tenant(id)?.IsBusiness == true;
        public bool IsStudio(int id) => Tenant(id)?.IsStudio == true;
        public bool IsCafe(int id) => IsBusiness(id) && !IsStudio(id);

        /// <summary>Design studios asking for this unit. None until they are researched.</summary>
        public List<Person> StudioApplicants() => !Has(Topic.DesignStudio) ? new List<Person>()
            : Person.Studios.Where(p => !tenants.Values.Contains(p)).ToList();

        /// <summary>What this person offers today.</summary>
        public int Asking(FloorGrid grid, int id, Person person) =>
            Offer(grid, id, person) * (Has(Topic.Marketing) ? 100 + MarketingBonus : 100) / 100
                / RentStep * RentStep;

        /// <summary>The monthly rent this person offers for this apartment.</summary>
        public static int Offer(FloorGrid grid, int id, Person person) =>
            (Happiness.BaseRent(grid, id) + person.Extra) / RentStep * RentStep;

        /// <summary>Why this person cannot move in now, or null if they can.</summary>
        public string WhyNotAccept(FloorGrid grid, int id, Person person, bool complete) =>
            IsOccupied(id) ? "Someone lives there"
            : !complete ? (person.IsStudio ? "Finish the studio first"
                : person.IsBusiness ? "Finish the café first" : "Finish the apartment first")
            : BrokenIn(id).Count > 0 ? "Repair what is broken first"
            : !Happiness.Meets(grid, id, person) ? "Needs " + person.Wants
            : person.Brings is FurnitureType thing && Belongings.FindSpot(grid, id, thing) == null
                ? "No free spot for their " + Furniture.NameOf(thing)
            : null;

        /// <summary>Lets the apartment to an applicant. Rent is paid from the next day.</summary>
        public bool Accept(FloorGrid grid, int id, Person person, bool complete)
        {
            if (WhyNotAccept(grid, id, person, complete) != null || !(person.IsStudio ? StudioApplicants()
                    : person.IsBusiness ? BusinessApplicants(id) : Applicants(grid, id)).Contains(person))
                return false;
            Restore(id, person, Asking(grid, id, person), 0, Happiness.Score(grid, id, person, complete), 0, 0);
            if (person.Brings is FurnitureType thing)
                grid.AddFurniture(Belongings.FindSpot(grid, id, thing));
            return true;
        }

        public Person Tenant(int id) => tenants.TryGetValue(id, out Person person) ? person : null;

        /// <summary>How long the current tenant has lived there.</summary>
        public int DaysLived(int id) => daysRented.TryGetValue(id, out int days) ? days : 0;

        /// <summary>Rent the current tenant has paid so far.</summary>
        public int TotalPaid(int id) => IsOccupied(id) && paid.TryGetValue(id, out int sum) ? sum : 0;

        /// <summary>The tenant's happiness, 0 to 100.</summary>
        public int Mood(int id) => moods.TryGetValue(id, out int mood) ? mood : 0;

        public int Day { get; private set; } = 1;
        private readonly HashSet<int> corridors = new HashSet<int>(); // floors whose corridor is owned
        public bool HasCorridor(int floor) => corridors.Contains(floor);
        public void OwnCorridor(int floor) => corridors.Add(floor);
        public bool HadCorner { get; private set; } // read from a save made before corridors
        public const int StartMoney = 3000;
        public int Money { get; private set; }

        public Tenancy(int money = StartMoney)
        {
            Money = money;
        }

        /// <summary>Pays if there is enough. A negative amount is a refund.</summary>
        public bool TrySpend(int amount)
        {
            if (amount > 0 && amount > Money) return false;
            Money -= amount;
            return true;
        }

        public IEnumerable<int> Occupied => daysRented.Keys;
        public bool IsOccupied(int id) => daysRented.ContainsKey(id);

        /// <summary>The agreed monthly rent, or 0 if nobody lives there.</summary>
        public int Rent(int id) => rents.TryGetValue(id, out int rent) ? rent : 0;

        /// <summary>The tenant leaves and the apartment is vacant.</summary>
        public void EndLease(int id)
        {
            daysRented.Remove(id);
            rents.Remove(id);
            tenants.Remove(id);
        }

        /// <summary>Forgets a deleted apartment, so a new one with that number starts fresh.</summary>
        public void Forget(int id)
        {
            EndLease(id);
            SetGroup(id, 0);
            foreach (FurnitureType type in BrokenIn(id)) broken.Remove((id, type));
        }

        /// <summary>
        /// Collects rent, updates happiness, and lets tenants leave: the unhappy ones, and
        /// those whose stay is over. score gives what an apartment deserves today.
        /// </summary>
        public void NextDay(Func<int, int> score, out List<int> unhappy, out List<int> finished)
        {
            Day++;
            unhappy = new List<int>();
            finished = new List<int>();
            foreach (int id in daysRented.Keys.OrderBy(i => i).ToList())
            {
                // A share of the monthly rent each day. The shares add up to exactly one rent.
                int day = ++daysRented[id] % DaysPerMonth;
                if (day == 0) day = DaysPerMonth;
                int due = Rent(id) * day / DaysPerMonth - Rent(id) * (day - 1) / DaysPerMonth;
                Money += due;
                paid[id] = TotalPaid(id) + due;

                moods[id] += Math.Max(-MoodStep, Math.Min(MoodStep, score(id) - moods[id]));
                unhappyDays.TryGetValue(id, out int days);
                unhappyDays[id] = moods[id] < UnhappyBelow ? days + 1 : 0;

                int stay = tenants[id].StayMonths * DaysPerMonth;
                if (stay > 0 && daysRented[id] >= stay) finished.Add(id);
                else if (unhappyDays[id] >= UnhappyDaysBeforeLeaving) unhappy.Add(id);
                // Each month lived is judged once.
                if (daysRented[id] % DaysPerMonth == 0)
                    ChangeReputation(moods[id] >= HappyMood ? 1 : moods[id] < UnhappyBelow ? -1 : 0);
            }
            ChangeReputation(-LeftUnhappy * unhappy.Count);
            Study();
            foreach (int id in unhappy.Concat(finished).ToList()) EndLease(id);
        }
    }
}
