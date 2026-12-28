using EstateEmpire.Core;
using NUnit.Framework;

namespace EstateEmpire.Tests
{
    public class CostsTests
    {
        [Test]
        public void BuildingCostsAndRemovingRefundsHalf()
        {
            var empty = new FloorGrid(5, 5);
            var built = new FloorGrid(5, 5);
            built.SetHorizontalWall(1, 1, true);
            built.SetOpening(new Edge(true, 1, 1), Opening.Door);
            Assert.That(Costs.OfChange(empty, built), Is.EqualTo(120));
            Assert.That(Costs.OfChange(built, empty), Is.EqualTo(-60));
        }

        [Test]
        public void CannotSpendMoreThanYouHave()
        {
            var t = new Tenancy();
            Assert.That(t.TrySpend(Tenancy.StartMoney + 1), Is.EqualTo(false));
            Assert.That(t.TrySpend(100), Is.EqualTo(true));
            Assert.That(t.Money, Is.EqualTo(Tenancy.StartMoney - 100));
        }
    }
}
