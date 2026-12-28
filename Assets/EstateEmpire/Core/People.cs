using System.Collections.Generic;
using System.Linq;

namespace EstateEmpire.Core
{
    public enum Demand { None, Table, Sofa, SofaAndTable, Space }

    /// <summary>Someone who may rent an apartment. Add people to the list below.</summary>
    public sealed class Person
    {
        public readonly string Name; // also the key in save files: one word, never reused
        public readonly string Job, Quote;
        public readonly Demand Demand;
        public readonly int Extra; // added to the monthly rent the apartment's size is worth
        public readonly Lifestyle Lifestyle;
        public readonly int StayMonths; // 0 means no end date
        public readonly bool Fussy; // breakdowns upset them twice as much

        private Person(string name, string job, Demand demand, int extra, Lifestyle lifestyle,
            string quote, int stayMonths = 0, bool fussy = false)
        {
            Name = name;
            Job = job;
            Demand = demand;
            Extra = extra;
            Lifestyle = lifestyle;
            Quote = quote;
            StayMonths = stayMonths;
            Fussy = fussy;
        }

        public const int SpaceWanted = 49; // square metres

        // Built anew on each request, so nothing is kept between presses of Play.
        public static IReadOnlyList<Person> All => new[]
        {
            // Easy going: nothing beyond a working home. There must be more of these than apartments.
            new Person("Marta", "night-shift nurse", Demand.None, 50, Lifestyle.Nighter, "I sleep while everyone else is up."),
            new Person("Kuba", "student", Demand.None, 0, Lifestyle.Normal, "A bed and a fridge. I'm happy."),
            new Person("Ola", "barista", Demand.None, 0, Lifestyle.Normal, "I start early, so I turn in early too."),
            new Person("Piotr", "long-haul driver", Demand.None, 50, Lifestyle.Workaholic, "I'm barely ever home."),
            new Person("Zofia", "retired teacher", Demand.None, 50, Lifestyle.Unemployed, "Quiet days suit me."),
            new Person("Adam", "courier", Demand.None, 0, Lifestyle.Normal, "As long as the shower runs, we're fine."),
            new Person("Nina", "freelance illustrator", Demand.None, 0, Lifestyle.Unemployed, "I draw on the floor anyway."),
            new Person("Bartek", "bartender", Demand.None, 50, Lifestyle.Nighter, "I get home when the birds wake up."),
            new Person("Ewa", "junior lawyer", Demand.None, 50, Lifestyle.Workaholic, "I only need somewhere to crash."),
            new Person("Michal", "warehouse worker", Demand.None, 0, Lifestyle.Normal, "Nothing fancy, please."),
            new Person("Lena", "job seeker", Demand.None, 0, Lifestyle.Unemployed, "I'll look after the place, promise."),

            new Person("Tomek", "remote programmer", Demand.Table, 150, Lifestyle.Unemployed, "I need a proper table, I basically live at it."),
            new Person("Hania", "baker", Demand.Table, 150, Lifestyle.Nighter, "I need a table to knead on."),
            new Person("Olek", "accountant", Demand.Table, 250, Lifestyle.Normal, "A table, and things that work. Please.", fussy: true),
            new Person("Iga", "streamer", Demand.Sofa, 150, Lifestyle.Unemployed, "My sofa time is sacred."),
            new Person("Franek", "paramedic", Demand.Sofa, 150, Lifestyle.Workaholic, "After a shift I want to collapse on a sofa."),

            new Person("Julia", "architect", Demand.SofaAndTable, 350, Lifestyle.Normal, "A home should feel finished.", fussy: true),
            new Person("Krzysztof", "sales manager", Demand.SofaAndTable, 250, Lifestyle.Workaholic, "I sometimes have clients over."),
            new Person("Agata", "translator", Demand.SofaAndTable, 250, Lifestyle.Unemployed, "Work at the table, read on the sofa."),

            new Person("Wojtek", "drummer", Demand.Space, 150, Lifestyle.Nighter, "The drum kit needs its own corner."),
            new Person("Dorota", "plant collector", Demand.Space, 150, Lifestyle.Normal, "I own sixty plants. Possibly more."),

            // Only here for a while, and pay more for it.
            new Person("Elena", "visiting researcher", Demand.Table, 250, Lifestyle.Normal, "My project runs for five months.", stayMonths: 5),
            new Person("Marek", "bridge engineer", Demand.None, 150, Lifestyle.Workaholic, "I'm here until the bridge is done.", stayMonths: 4),
            new Person("Sofia", "exchange student", Demand.None, 100, Lifestyle.Normal, "Just for the semester!", stayMonths: 5),
        };

        // Two copies of the same person are equal, because the list is rebuilt each time.
        public override bool Equals(object other) => other is Person p && p.Name == Name;
        public override int GetHashCode() => Name.GetHashCode();
        public static bool operator ==(Person a, Person b) => ReferenceEquals(a, null)
            ? ReferenceEquals(b, null) : a.Equals(b);
        public static bool operator !=(Person a, Person b) => !(a == b);

        public static Person Find(string name) => All.FirstOrDefault(p => p.Name == name);

        public string Wants => Demand == Demand.Table ? "a table"
            : Demand == Demand.Sofa ? "a sofa"
            : Demand == Demand.SofaAndTable ? "a sofa and a table"
            : Demand == Demand.Space ? "at least " + SpaceWanted + " m²"
            : "nothing special";

        public string Stay => StayMonths == 0 ? "no end date" : StayMonths + " months";
    }
}
