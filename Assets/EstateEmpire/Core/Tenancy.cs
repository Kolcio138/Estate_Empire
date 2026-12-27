using System;
using System.Collections.Generic;
using System.Linq;

namespace EstateEmpire.Core
{
    /// <summary>
    /// Rent, tenants and money. All tenants are identical. Not saved yet.
    /// All numbers are provisional.
    /// </summary>
    public class Tenancy
    {
        public const int DefaultRent = 800;
        public const int MaxRent = 1000; // the most any tenant will pay per month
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

        /// <summary>How long the current tenant has lived there.</summary>
        public int DaysLived(int id) => daysRented.TryGetValue(id, out int days) ? days : 0;

        /// <summary>Rent the current tenant has paid so far.</summary>
        public int TotalPaid(int id) => IsOccupied(id) && paid.TryGetValue(id, out int sum) ? sum : 0;

        /// <summary>The tenant's happiness, 0 to 100.</summary>
        public int Mood(int id) => moods.TryGetValue(id, out int mood) ? mood : 0;

        public int Day { get; private set; } = 1;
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
                if (++daysRented[id] % DaysPerMonth == 0)
                {
                    Money += Rent(id);
                    paid[id] = TotalPaid(id) + Rent(id);
                }

                moods[id] += Math.Max(-MoodStep, Math.Min(MoodStep, score(id) - moods[id]));
                unhappyDays.TryGetValue(id, out int days);
                unhappyDays[id] = moods[id] < UnhappyBelow ? days + 1 : 0;
                if (unhappyDays[id] >= UnhappyDaysBeforeLeaving) left.Add(id);
            }
            foreach (int id in left) daysRented.Remove(id);
            var gone = left;

            var movedIn = complete
                .Where(id => !IsOccupied(id) && !gone.Contains(id) && IsListed(id)
                    && Rent(id) <= MaxRent && score(id) >= MoveInScore)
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
