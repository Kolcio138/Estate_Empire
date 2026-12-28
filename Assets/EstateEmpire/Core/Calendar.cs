namespace EstateEmpire.Core
{
    /// <summary>
    /// Turns the day number into a date. A week and a month are the same 7 days, and a year
    /// is 12 months. Day 1 is 01.01.2026. Nothing is saved: the day number is enough.
    /// </summary>
    public static class Calendar
    {
        public const int DaysPerMonth = 7;
        public const int MonthsPerYear = 12;
        public const int StartYear = 2026;

        /// <summary>Counts months from the start of the game, the first being 0.</summary>
        public static int MonthIndex(int day) => (day - 1) / DaysPerMonth;

        /// <summary>Day, month and year, for example 01.01.2026.</summary>
        public static string Date(int day)
        {
            int dayOfMonth = (day - 1) % DaysPerMonth + 1;
            int month = MonthIndex(day) % MonthsPerYear + 1;
            int year = StartYear + MonthIndex(day) / MonthsPerYear;
            return $"{dayOfMonth:00}.{month:00}.{year}";
        }
    }
}
