namespace EstateEmpire.Core
{
    /// <summary>Turns the time passed within a day into an hour and an amount of daylight.</summary>
    public static class GameClock
    {
        public const float SecondsPerDay = 100f; // at 1x speed; test value
        public const float StartHour = 8f; // a new or loaded game begins in the morning

        public static float SecondsAt(float hour) => hour / 24f * SecondsPerDay;

        public static float Hour(float seconds) => seconds / SecondsPerDay * 24f % 24f;

        /// <summary>0 is night, 1 is day. Dawn is 05:00 to 07:00, dusk 19:00 to 21:00.</summary>
        public static float Daylight(float hour)
        {
            float light = hour < 12f ? (hour - 5f) / 2f : (21f - hour) / 2f;
            return light < 0f ? 0f : light > 1f ? 1f : light;
        }
    }
}
