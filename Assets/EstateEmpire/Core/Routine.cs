namespace EstateEmpire.Core
{
    public enum Lifestyle { Nighter, Normal, Workaholic, Unemployed }

    /// <summary>
    /// When a resident is away from the building. Only for show: rent and happiness do not
    /// depend on it. Nothing is saved, because the same apartment and move-in day always give
    /// the same routine.
    /// </summary>
    public readonly struct Routine
    {
        public readonly Lifestyle Lifestyle;
        public readonly float LeaveHour; // when they set off
        public readonly float HoursAway;

        public Routine(Lifestyle lifestyle, float leaveHour, float hoursAway)
        {
            Lifestyle = lifestyle;
            LeaveHour = leaveHour;
            HoursAway = hoursAway;
        }

        /// <summary>The resident of an apartment. Neighbours moved in on day 0.</summary>
        public static Routine For(int apartment, int movedInDay)
        {
            uint n = unchecked((uint)(apartment * 1000003 + movedInDay));
            n = Mix(n);
            return Of((Lifestyle)(n % 4), apartment, movedInDay);
        }

        /// <summary>The routine of someone whose lifestyle is known.</summary>
        public static Routine Of(Lifestyle lifestyle, int apartment, int movedInDay)
        {
            uint n = Mix(unchecked((uint)(apartment * 1000003 + movedInDay)));
            uint quarter = Mix(n); // picks the leaving time, in quarter hours

            switch (lifestyle)
            {
                case Lifestyle.Nighter: return new Routine(lifestyle, 20f, 8f);
                case Lifestyle.Normal: return new Routine(lifestyle, 5f + quarter % 17 * 0.25f, 8f);
                case Lifestyle.Workaholic: return new Routine(lifestyle, quarter % 96 * 0.25f, 16f);
                default: return new Routine(lifestyle, 0f, 0f);
            }
        }

        /// <summary>A business is "away" whenever it is closed.</summary>
        public static Routine Business(int openFrom, int closeAt) =>
            new Routine(Lifestyle.Normal, closeAt % 24, 24 - (closeAt - openFrom));

        public bool IsAway(float hour) => (hour - LeaveHour + 24f) % 24f < HoursAway;

        public override string ToString() => HoursAway <= 0f
            ? Lifestyle + ", stays home"
            : Lifestyle + ", out " + Clock(LeaveHour) + " to " + Clock((LeaveHour + HoursAway) % 24f);

        private static string Clock(float hour) =>
            ((int)hour).ToString("00") + ":" + ((int)(hour % 1f * 60f)).ToString("00");

        private static uint Mix(uint n)
        {
            unchecked
            {
                n = (n ^ (n >> 16)) * 0x45d9f3bu;
                n = (n ^ (n >> 16)) * 0x45d9f3bu;
                return n ^ (n >> 16);
            }
        }
    }
}
