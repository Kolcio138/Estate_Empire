using System;
using System.Collections.Generic;
using System.Linq;

namespace EstateEmpire.Core
{
    /// <summary>Someone the player can employ. Lighter than a tenant: skill, wage and a line.</summary>
    public sealed class Designer
    {
        public readonly string Name, Quote; // the name is the key in save files: never reuse one
        public readonly int Skill, Wage; // skill 1 to 3 is work done a day; wage is per month

        private Designer(string name, int skill, string quote)
        {
            Name = name;
            Skill = skill;
            Wage = skill == 1 ? 250 : skill == 2 ? 400 : 600;
            Quote = quote;
        }

        public string Level => Skill == 1 ? "junior" : Skill == 2 ? "designer" : "senior";

        public static IReadOnlyList<Designer> All => new[]
        {
            new Designer("Ada", 2, "I sketch on napkins."),
            new Designer("Borys", 1, "Is this the right ruler?"),
            new Designer("Celina", 3, "Measure twice, argue once."),
            new Designer("Dawid", 1, "I learn fast. Mostly."),
            new Designer("Elena", 2, "Light first, walls second."),
            new Designer("Filip", 2, "Coffee, then ideas."),
            new Designer("Gosia", 3, "I've drawn a hundred kitchens."),
            new Designer("Henryk", 3, "We did it by hand in my day."),
            new Designer("Iga", 1, "First job. Very excited."),
            new Designer("Jonas", 2, "Everything needs a plant."),
            new Designer("Kaja", 1, "Can I try the big desk?"),
            new Designer("Ludwik", 2, "Straight lines calm me."),
        };

        public static Designer Find(string name) => All.FirstOrDefault(d => d.Name == name);
    }

    /// <summary>One employed designer and the studio they sit in.</summary>
    public sealed class Employee
    {
        public Designer Who;
        public int Unit, Days, Unpaid; // unpaid: wages missed in a row
    }

    /// <summary>
    /// Studios are the player's own units, not let to anyone. Designers are hired into them,
    /// one to a desk with a chair, and do the research. All numbers are provisional.
    /// </summary>
    public partial class Tenancy
    {
        public const int ApplicantsForWork = 3, MissedWagesBeforeLeaving = 2;

        private readonly SortedSet<int> studios = new SortedSet<int>();
        private readonly List<Employee> staff = new List<Employee>();

        /// <summary>How many can work in a studio today. Unset means any number.</summary>
        public Func<int, int> Seats { get; set; }

        public IEnumerable<int> Studios => studios;
        public bool IsStudio(int id) => studios.Contains(id);
        public List<Employee> StaffOf(int id) => staff.Where(e => e.Unit == id).ToList();
        private int SeatsIn(int id) => Seats == null ? int.MaxValue : Seats(id);

        /// <summary>Those who are paid up and have somewhere to sit.</summary>
        public List<Employee> Working(int id) =>
            staff.Where(e => e.Unit == id && e.Unpaid == 0).Take(SeatsIn(id)).ToList();

        /// <summary>Research work done a day by all studios together.</summary>
        public int ResearchPower => studios.Sum(id => Working(id).Sum(e => e.Who.Skill));

        public bool OpenStudio(int id)
        {
            if (!Has(Topic.DesignStudio) || IsOccupied(id)) return false;
            return studios.Add(id);
        }

        public void CloseStudio(int id)
        {
            studios.Remove(id);
            staff.RemoveAll(e => e.Unit == id);
        }

        /// <summary>Who is looking for work this month.</summary>
        public List<Designer> Candidates() => Designer.All
            .Where(d => staff.All(e => e.Who.Name != d.Name))
            .OrderBy(d => Scramble(unchecked((uint)(Day / DaysPerMonth * 7919 + d.Name[0] * 131 + d.Name[1]))))
            .Take(ApplicantsForWork).ToList();

        public string WhyNotHire(int id, Designer who) =>
            !IsStudio(id) ? "Not a studio"
            : staff.Any(e => e.Who.Name == who.Name) ? "Already hired"
            : StaffOf(id).Count >= SeatsIn(id) ? "No free desk with a chair"
            : null;

        public bool Hire(int id, Designer who)
        {
            if (WhyNotHire(id, who) != null) return false;
            staff.Add(new Employee { Who = who, Unit = id });
            return true;
        }

        public void Dismiss(string name) => staff.RemoveAll(e => e.Who.Name == name);

        /// <summary>Names of those who left on the last day for want of pay.</summary>
        public List<string> Quit { get; private set; } = new List<string>();

        /// <summary>Names of those not paid on the last day.</summary>
        public List<string> NotPaid { get; private set; } = new List<string>();

        private void PayStaff()
        {
            Quit = new List<string>();
            NotPaid = new List<string>();
            foreach (Employee e in staff.ToList())
            {
                if (++e.Days % DaysPerMonth != 0) continue;
                if (TrySpend(e.Who.Wage)) e.Unpaid = 0;
                else if (++e.Unpaid >= MissedWagesBeforeLeaving)
                {
                    staff.Remove(e);
                    Quit.Add(e.Who.Name);
                }
                else NotPaid.Add(e.Who.Name);
            }
        }

        private IEnumerable<string> StaffLines()
        {
            foreach (int id in studios) yield return "studio " + id;
            foreach (Employee e in staff) yield return $"staff {e.Who.Name} {e.Unit} {e.Days} {e.Unpaid}";
        }

        private bool LoadStaff(string[] p)
        {
            // Studios were first let to a business; those become the player's own.
            if (p[0] == "tenant" && p.Length == 8 && (p[2] == "Kreska" || p[2] == "Modul" || p[2] == "Pion")
                && int.TryParse(p[1], out int let)) studios.Add(let);
            else if (p[0] == "studio" && p.Length == 2 && int.TryParse(p[1], out int id)) studios.Add(id);
            else if (p[0] == "staff" && p.Length == 5 && Designer.Find(p[1]) is Designer who
                && int.TryParse(p[2], out int unit) && int.TryParse(p[3], out int days)
                && int.TryParse(p[4], out int unpaid))
                staff.Add(new Employee { Who = who, Unit = unit, Days = days, Unpaid = unpaid });
            else return false;
            return true;
        }
    }
}
