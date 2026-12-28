using System;
using System.Collections.Generic;
using System.Linq;

namespace EstateEmpire.Core
{
    /// <summary>
    /// Rent, tenants and money. All tenants are identical.
    /// All numbers are provisional.
    /// </summary>
    public partial class Tenancy
    {
        public const int DefaultRent = 800;
        public const int RentStep = 50;
        public const int DaysPerMonth = 7;
        public const int MoveInScore = 50;
        public const int UnhappyBelow = 40;
        public const int UnhappyDaysBeforeLeaving = 3;
        private const int MoodStep = 10; // happiness changes gradually

        private readonly Dictionary<int, int> rents = new Dictionary<int, int>();
        private readonly Dictionary<int, int> daysRented = new Dictionary<int, int>(); // occupied only
        private readonly HashSet<int> unlisted = new HashSet<int>();

        private readonly Dictionary<int, int> moods = new Dictionary<int, int>();
        private readonly Dictionary<int, int> unhappyDays = new Dictionary<int, int>();

        private readonly Dictionary<int, int> paid = new Dictionary<int, int>();

        /// <summary>One line for the day and money, then one per apartment with any state.</summary>
        public IEnumerable<string> SaveLines()
        {
            yield return $"money {Day} {Money}";
            if (CornerOwned) yield return "corner";
            foreach (int g in Groups) yield return $"group {g} {(AutoRepairOn(g) ? 1 : 0)}";
            foreach (var m in groupOf.OrderBy(m => m.Key)) yield return $"member {m.Key} {m.Value}";
            foreach (var b in broken.OrderBy(b => b.Key)) yield return $"broken {b.Key.id} {(int)b.Key.type} {b.Value}";
            foreach (int id in rents.Keys.Union(daysRented.Keys).Union(unlisted).OrderBy(i => i))
            {
                string line = $"apartment {id} {Rent(id)} {(IsListed(id) ? 1 : 0)}";
                if (IsOccupied(id))
                {
                    unhappyDays.TryGetValue(id, out int unhappy);
                    line += $" {DaysLived(id)} {Mood(id)} {unhappy} {TotalPaid(id)}";
                }
                yield return line;
            }
        }

        /// <summary>Rebuilds from SaveLines. Throws FormatException if damaged.</summary>
        public static Tenancy Load(IEnumerable<string> lines)
        {
            var t = new Tenancy();
            bool first = true;
            foreach (string line in lines)
            {
                string[] p = line.Split(' ');
                var n = new int[p.Length];
                for (int i = 1; i < p.Length; i++)
                    if (!int.TryParse(p[i], out n[i])) throw new FormatException("Bad number in save file.");

                if (first && p[0] == "money" && p.Length == 3)
                {
                    t.Day = n[1];
                    t.Money = n[2];
                }
                else if (!first && p[0] == "corner" && p.Length == 1) t.CornerOwned = true;
                else if (!first && p[0] == "group" && p.Length == 3) t.autoRepair[n[1]] = n[2] == 1;
                else if (!first && p[0] == "member" && p.Length == 3 && t.autoRepair.ContainsKey(n[2]))
                    t.groupOf[n[1]] = n[2];
                else if (!first && p[0] == "broken" && p.Length == 4
                    && Array.IndexOf(Breakable, (FurnitureType)n[2]) >= 0)
                    t.broken[(n[1], (FurnitureType)n[2])] = n[3];
                else if (!first && p[0] == "apartment" && (p.Length == 4 || p.Length == 8))
                {
                    t.rents[n[1]] = n[2];
                    if (n[3] == 0) t.unlisted.Add(n[1]);
                    if (p.Length == 8)
                    {
                        t.daysRented[n[1]] = n[4];
                        t.moods[n[1]] = n[5];
                        t.unhappyDays[n[1]] = n[6];
                        t.paid[n[1]] = n[7];
                    }
                }
                else throw new FormatException("Damaged line in save file.");
                first = false;
            }
            if (first) throw new FormatException("The save file has no money line.");
            return t;
        }

        /// <summary>How long the current tenant has lived there.</summary>
        public int DaysLived(int id) => daysRented.TryGetValue(id, out int days) ? days : 0;

        /// <summary>Rent the current tenant has paid so far.</summary>
        public int TotalPaid(int id) => IsOccupied(id) && paid.TryGetValue(id, out int sum) ? sum : 0;

        /// <summary>The tenant's happiness, 0 to 100.</summary>
        public int Mood(int id) => moods.TryGetValue(id, out int mood) ? mood : 0;

        public int Day { get; private set; } = 1;
        public bool CornerOwned { get; set; } // the player may furnish the central hall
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
        public bool IsListed(int id) => !unlisted.Contains(id);
        public int Rent(int id) => rents.TryGetValue(id, out int rent) ? rent : DefaultRent;

        /// <summary>The rent is fixed while a tenant lives there.</summary>
        public void SetRent(int id, int rent)
        {
            if (!IsOccupied(id)) rents[id] = rent < 0 ? 0 : rent;
        }

        public void SetListed(int id, bool listed)
        {
            if (listed) unlisted.Remove(id);
            else unlisted.Add(id);
        }

        /// <summary>The tenant leaves, and the apartment is not let again until listed.</summary>
        public void EndLease(int id)
        {
            daysRented.Remove(id);
            unlisted.Add(id);
        }

        /// <summary>Forgets a deleted apartment, so a new one with that number starts fresh.</summary>
        public void Forget(int id)
        {
            rents.Remove(id);
            daysRented.Remove(id);
            unlisted.Remove(id);
            SetGroup(id, 0);
            foreach (FurnitureType type in BrokenIn(id)) broken.Remove((id, type));
        }

        /// <summary>
        /// Collects rent, updates happiness, lets unhappy tenants leave and fills vacant
        /// apartments. score gives what an apartment deserves today. Returns who moved in.
        /// </summary>
        public List<int> NextDay(IEnumerable<int> complete, Func<int, int> score, out List<int> left)
        {
            Day++;
            left = new List<int>();
            foreach (int id in daysRented.Keys.ToList())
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
                if (unhappyDays[id] >= UnhappyDaysBeforeLeaving) left.Add(id);
            }
            foreach (int id in left) daysRented.Remove(id);
            var gone = left;

            var movedIn = complete
                .Where(id => !IsOccupied(id) && !gone.Contains(id) && IsListed(id)
                    && score(id) >= MoveInScore)
                .ToList();
            foreach (int id in movedIn)
            {
                daysRented[id] = 0;
                paid[id] = 0;
                moods[id] = score(id);
                unhappyDays[id] = 0;
            }
            return movedIn;
        }
    }
}
