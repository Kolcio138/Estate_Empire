using EstateEmpire.Core;
using NUnit.Framework;

namespace EstateEmpire.Tests
{
    public class GameClockTests
    {
        [Test]
        public void HalfADayIsNoon()
        {
            Assert.That(GameClock.Hour(GameClock.SecondsPerDay / 2f), Is.EqualTo(12f));
            Assert.That(GameClock.Hour(GameClock.SecondsAt(18f)), Is.EqualTo(18f).Within(0.001f));
        }

        [TestCase(0f, 0f)]
        [TestCase(6f, 0.5f)]
        [TestCase(12f, 1f)]
        [TestCase(20f, 0.5f)]
        [TestCase(23f, 0f)]
        public void DaylightFollowsTheHour(float hour, float light)
        {
            Assert.That(GameClock.Daylight(hour), Is.EqualTo(light));
        }
    }
}
