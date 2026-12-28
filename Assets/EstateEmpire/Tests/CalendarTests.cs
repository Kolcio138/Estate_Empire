using EstateEmpire.Core;
using NUnit.Framework;

namespace EstateEmpire.Tests
{
    public class CalendarTests
    {
        [TestCase(1, "01.01.2026")]
        [TestCase(7, "07.01.2026")]
        [TestCase(8, "01.02.2026")]
        [TestCase(84, "07.12.2026")]
        [TestCase(85, "01.01.2027")]
        public void DaysBecomeDates(int day, string date) =>
            Assert.That(Calendar.Date(day), Is.EqualTo(date));
    }
}
