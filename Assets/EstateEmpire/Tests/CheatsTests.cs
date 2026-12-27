using EstateEmpire.Core;
using NUnit.Framework;

namespace EstateEmpire.Tests
{
    public class CheatsTests
    {
        [Test]
        public void BigMoneyAddsMoneyWhateverTheCase()
        {
            var t = new Tenancy(10);
            Cheats.Run(" BigMoney ", t);
            Assert.That(t.Money, Is.EqualTo(10 + Cheats.BigMoney));
        }

        [Test]
        public void AnUnknownCodeChangesNothing()
        {
            var t = new Tenancy(10);
            Cheats.Run("money", t);
            Assert.That(t.Money, Is.EqualTo(10));
        }
    }
}
