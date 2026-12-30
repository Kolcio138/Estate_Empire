using System.Collections.Generic;
using System.Linq;

namespace EstateEmpire.Core
{
    public enum Demand { None, Table, Sofa, SofaAndTable, Space }
    public enum Sound { Ordinary, Noisy, LightSleeper }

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

        public readonly Sound Sound; // noisy people pay more; see Noise
        public readonly int LoudFrom, LoudHours; // noisy people only; -1 means on getting up
        public readonly FurnitureType? Brings; // their own thing, if any; see Belongings

        public readonly int OpenFrom, CloseAt, Workers; // businesses only
        public bool IsBusiness => Workers > 0;
        public readonly bool IsStudio; // a design studio; also a business
        public readonly Topic? Needs; // only applies once this is researched
        public string Hours => OpenFrom.ToString("00") + ":00 to " + CloseAt.ToString("00") + ":00";

        private Person(string name, string job, Demand demand, int extra, Lifestyle lifestyle,
            string quote, int stayMonths = 0, bool fussy = false, Sound sound = Sound.Ordinary,
            int loudFrom = -1, int loudHours = 1, FurnitureType? brings = null,
            int openFrom = 0, int closeAt = 0, int workers = 0, bool studio = false,
            Topic? needs = null)
        {
            Name = name;
            Job = job;
            Demand = demand;
            Extra = extra;
            Lifestyle = lifestyle;
            Quote = quote;
            StayMonths = stayMonths;
            Fussy = fussy;
            Sound = sound;
            LoudFrom = loudFrom;
            LoudHours = loudHours;
            Brings = brings;
            OpenFrom = openFrom;
            CloseAt = closeAt;
            Workers = workers;
            IsStudio = studio;
            Needs = needs;
        }

        public const int SpaceWanted = 49; // square metres

        private static Person Cafe(string name, string kind, int extra, int from, int to,
            int workers, string quote) =>
            new Person(name, kind, Demand.None, extra, Lifestyle.Normal, quote,
                openFrom: from, closeAt: to, workers: workers);

        // Businesses that may lease a unit as a café.
        public static IReadOnlyList<Person> Businesses => new[]
        {
            Cafe("Ziarnko", "espresso bar", 500, 7, 15, 2, "Small counter, strong coffee."),
            Cafe("Poranek", "bakery café", 600, 6, 14, 3, "Fresh rolls before the trams run."),
            Cafe("Przystanek", "all-day café", 800, 8, 20, 4, "There is always someone at a table."),
            Cafe("Sowa", "late café", 750, 14, 23, 3, "We open when others wind down."),
            Cafe("Kostka", "board game café", 650, 12, 22, 2, "Dice on every table."),
            Cafe("Szpilka", "study café", 350, 9, 18, 1, "Laptops and low voices."),
        };

        private static Person Studio(string name, int extra, string quote) =>
            new Person(name, "design studio", Demand.None, extra, Lifestyle.Normal, quote,
                openFrom: 9, closeAt: 17, workers: 2, studio: true);

        public static IReadOnlyList<Person> Studios => new[]
        {
            Studio("Kreska", 200, "We draw, we test, we draw again."),
            Studio("Modul", 250, "Everything fits if you measure it."),
            Studio("Pion", 150, "Small team, long coffee."),
        };

        // Built anew on each request, so nothing is kept between presses of Play.
        public static IReadOnlyList<Person> All => new[]
        {
            // Easy going: nothing beyond a working home. There must be more of these than apartments.
            new Person("Marta", "night-shift nurse", Demand.None, 50, Lifestyle.Nighter, "I sleep while everyone else is up.", sound: Sound.LightSleeper),
            new Person("Kuba", "student", Demand.None, 0, Lifestyle.Normal, "A bed and a fridge. I'm happy."),
            new Person("Ola", "barista", Demand.None, 0, Lifestyle.Normal, "I start early, so I turn in early too."),
            new Person("Piotr", "long-haul driver", Demand.None, 50, Lifestyle.Workaholic, "I'm barely ever home."),
            new Person("Zofia", "retired teacher", Demand.None, 50, Lifestyle.Unemployed, "Quiet days suit me.", sound: Sound.LightSleeper),
            new Person("Adam", "courier", Demand.None, 0, Lifestyle.Normal, "As long as the shower runs, we're fine."),
            new Person("Nina", "freelance illustrator", Demand.None, 0, Lifestyle.Unemployed, "I draw on the floor anyway."),
            new Person("Bartek", "bartender", Demand.None, 50, Lifestyle.Nighter, "I get home when the birds wake up."),
            new Person("Ewa", "junior lawyer", Demand.None, 50, Lifestyle.Workaholic, "I only need somewhere to crash."),
            new Person("Michal", "warehouse worker", Demand.None, 0, Lifestyle.Normal, "Nothing fancy, please."),
            new Person("Lena", "job seeker", Demand.None, 0, Lifestyle.Unemployed, "I'll look after the place, promise."),

            new Person("Tomek", "remote programmer", Demand.Table, 150, Lifestyle.Unemployed, "I need a proper table, I basically live at it."),
            new Person("Hania", "baker", Demand.Table, 150, Lifestyle.Nighter, "I need a table to knead on."),
            new Person("Olek", "accountant", Demand.Table, 250, Lifestyle.Normal, "A table, and things that work. Please.", fussy: true, sound: Sound.LightSleeper),
            new Person("Iga", "streamer", Demand.Sofa, 250, Lifestyle.Unemployed, "My sofa time is sacred.", sound: Sound.Noisy, loudFrom: 21, loudHours: 2, brings: FurnitureType.StreamDesk),
            new Person("Franek", "paramedic", Demand.Sofa, 150, Lifestyle.Workaholic, "After a shift I want to collapse on a sofa."),

            new Person("Julia", "architect", Demand.SofaAndTable, 350, Lifestyle.Normal, "A home should feel finished.", fussy: true),
            new Person("Krzysztof", "sales manager", Demand.SofaAndTable, 350, Lifestyle.Workaholic, "I sometimes have clients over.", sound: Sound.Noisy),
            new Person("Agata", "translator", Demand.SofaAndTable, 250, Lifestyle.Unemployed, "Work at the table, read on the sofa."),

            new Person("Wojtek", "drummer", Demand.Space, 250, Lifestyle.Nighter, "The drum kit needs its own corner.", sound: Sound.Noisy, loudFrom: 5, loudHours: 2, brings: FurnitureType.DrumKit),
            new Person("Dorota", "plant collector", Demand.Space, 150, Lifestyle.Normal, "I own sixty plants. Possibly more.", brings: FurnitureType.Plants),

            new Person("Kasia", "florist", Demand.None, 50, Lifestyle.Normal, "I'll keep something alive on the windowsill."),
            new Person("Damian", "security guard", Demand.None, 0, Lifestyle.Nighter, "Days are for sleeping.", sound: Sound.LightSleeper),
            new Person("Paulina", "intern", Demand.None, 0, Lifestyle.Workaholic, "First job. First flat!"),
            new Person("Rafal", "plumber", Demand.None, 50, Lifestyle.Normal, "Small leaks don't scare me."),
            new Person("Weronika", "dancer", Demand.None, 100, Lifestyle.Nighter, "I just need floor to stretch on.", sound: Sound.Noisy, loudFrom: 6, loudHours: 2, brings: FurnitureType.Speaker),
            new Person("Jan", "pensioner", Demand.None, 50, Lifestyle.Unemployed, "I've had worse landlords.", sound: Sound.LightSleeper),
            new Person("Monika", "pharmacist", Demand.None, 50, Lifestyle.Normal, "Clean and quiet is enough.", sound: Sound.LightSleeper),
            new Person("Hubert", "game tester", Demand.None, 0, Lifestyle.Unemployed, "Is the internet any good?"),
            new Person("Alicja", "chef", Demand.None, 50, Lifestyle.Workaholic, "I cook all day, not at home."),
            new Person("Patryk", "mechanic", Demand.None, 0, Lifestyle.Normal, "Where do I put my bike?"),
            new Person("Sylwia", "librarian", Demand.None, 0, Lifestyle.Normal, "Me and three boxes of books."),
            new Person("Dominik", "radio host", Demand.None, 50, Lifestyle.Nighter, "You may have heard me at 3 a.m."),
            new Person("Gosia", "cleaner", Demand.None, 0, Lifestyle.Normal, "You'll get it back spotless."),
            new Person("Sebastian", "pilot", Demand.None, 50, Lifestyle.Workaholic, "Half my nights are elsewhere."),
            new Person("Karolina", "PhD student", Demand.None, 0, Lifestyle.Unemployed, "My thesis and I need a corner."),
            new Person("Filip", "street musician", Demand.None, 100, Lifestyle.Unemployed, "Rent comes before strings. Usually.", sound: Sound.Noisy, loudFrom: 19, loudHours: 3, brings: FurnitureType.Speaker),
            new Person("Natalia", "midwife", Demand.None, 50, Lifestyle.Nighter, "Babies don't keep office hours."),
            new Person("Leon", "gardener", Demand.None, 0, Lifestyle.Normal, "Nice trees out front."),
            new Person("Maja", "call centre agent", Demand.None, 0, Lifestyle.Normal, "After talking all day, silence."),
            new Person("Igor", "night baker", Demand.None, 0, Lifestyle.Nighter, "I leave when you go to bed."),

            // Only here for a while, and pay more for it.
            new Person("Elena", "visiting researcher", Demand.Table, 250, Lifestyle.Normal, "My project runs for five months.", stayMonths: 5),
            new Person("Marek", "bridge engineer", Demand.None, 150, Lifestyle.Workaholic, "I'm here until the bridge is done.", stayMonths: 4),
            new Person("Sofia", "exchange student", Demand.None, 100, Lifestyle.Normal, "Just for the semester!", stayMonths: 5),

            // Researched: professionals.
            new Person("Tadeusz", "surgeon", Demand.SofaAndTable, 600, Lifestyle.Workaholic, "I expect everything to work.", fussy: true, sound: Sound.LightSleeper, needs: Topic.Professionals),
            new Person("Izabela", "consultant", Demand.SofaAndTable, 550, Lifestyle.Workaholic, "Good address, good furniture.", needs: Topic.Professionals),
            new Person("Mateusz", "data scientist", Demand.Table, 500, Lifestyle.Normal, "A big table and some calm.", needs: Topic.Professionals),
            new Person("Helena", "notary", Demand.Space, 650, Lifestyle.Normal, "I need room to breathe.", fussy: true, needs: Topic.Professionals),

            // Researched: musicians.
            new Person("Antoni", "jazz drummer", Demand.Space, 550, Lifestyle.Nighter, "I'll try to keep it soft. No promises.", sound: Sound.Noisy, loudFrom: 16, loudHours: 3, brings: FurnitureType.DrumKit, needs: Topic.Musicians),
            new Person("Klara", "singer", Demand.Sofa, 500, Lifestyle.Unemployed, "Scales every morning.", sound: Sound.Noisy, loudFrom: 10, loudHours: 2, brings: FurnitureType.Speaker, needs: Topic.Musicians),
            new Person("Oskar", "music producer", Demand.Table, 550, Lifestyle.Nighter, "The bass is the point.", sound: Sound.Noisy, loudFrom: 17, loudHours: 3, brings: FurnitureType.StreamDesk, needs: Topic.Musicians),
        };

        // Two copies of the same person are equal, because the list is rebuilt each time.
        public override bool Equals(object other) => other is Person p && p.Name == Name;
        public override int GetHashCode() => Name.GetHashCode();
        public static bool operator ==(Person a, Person b) => ReferenceEquals(a, null)
            ? ReferenceEquals(b, null) : a.Equals(b);
        public static bool operator !=(Person a, Person b) => !(a == b);

        public static Person Find(string name) => All.Concat(Businesses).Concat(Studios).FirstOrDefault(p => p.Name == name);

        public string Wants => Demand == Demand.Table ? "a table"
            : Demand == Demand.Sofa ? "a sofa"
            : Demand == Demand.SofaAndTable ? "a sofa and a table"
            : Demand == Demand.Space ? "at least " + SpaceWanted + " m²"
            : "nothing special";

        /// <summary>A short tag for the interface, empty for most people.</summary>
        public string SoundTag => Sound == Sound.Noisy ? "  ·  NOISY"
            : Sound == Sound.LightSleeper ? "  ·  LIGHT SLEEPER" : "";

        public string Stay => StayMonths == 0 ? "no end date" : StayMonths + " months";
    }
}
