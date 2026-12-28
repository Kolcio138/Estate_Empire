using System.Collections.Generic;
using System.Linq;
using EstateEmpire.Core;
using NUnit.Framework;

namespace EstateEmpire.Tests
{
    public class RoutineTests
    {
        private static IEnumerable<Routine> Many() =>
            Enumerable.Range(1, 500).Select(day => Routine.For(4, day));

        [Test]
        public void EachClassKeepsItsHours()
        {
            foreach (Routine r in Many())
            {
                if (r.Lifestyle == Lifestyle.Nighter)
                {
                    Assert.That(r.LeaveHour, Is.EqualTo(20f));
                    Assert.That(r.HoursAway, Is.EqualTo(8f));
                }
                if (r.Lifestyle == Lifestyle.Normal)
                {
                    Assert.That(r.LeaveHour, Is.InRange(5f, 9f));
                    Assert.That(r.HoursAway, Is.EqualTo(8f));
                }
                if (r.Lifestyle == Lifestyle.Workaholic) Assert.That(r.HoursAway, Is.EqualTo(16f));
                if (r.Lifestyle == Lifestyle.Unemployed) Assert.That(r.HoursAway, Is.EqualTo(0f));
            }
        }

        [Test]
        public void AllFourClassesOccur()
        {
            Assert.That(Many().Select(r => r.Lifestyle).Distinct().Count(), Is.EqualTo(4));
        }

        [Test]
        public void ANighterIsOutOverMidnight()
        {
            var r = new Routine(Lifestyle.Nighter, 20f, 8f);
            Assert.That(r.IsAway(19.9f), Is.EqualTo(false));
            Assert.That(r.IsAway(20f), Is.EqualTo(true));
            Assert.That(r.IsAway(2f), Is.EqualTo(true));
            Assert.That(r.IsAway(4f), Is.EqualTo(false));
        }
    }
}
