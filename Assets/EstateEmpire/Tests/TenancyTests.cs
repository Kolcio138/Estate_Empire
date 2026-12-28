using EstateEmpire.Core;
using NUnit.Framework;

namespace EstateEmpire.Tests
{
    public class TenancyTests
    {
        private static readonly int[] One = { 1 };

        private static System.Collections.Generic.List<int> Next(Tenancy t, int score = 70) =>
            t.NextDay(One, _ => score, out _);

        [Test]
        public void UnhappyTenantLeavesAfterAWhile()
        {
            var t = new Tenancy();
            Next(t);
            Next(t, 0);
            Next(t, 0);
            Next(t, 0);
            Assert.That(t.IsOccupied(1), Is.EqualTo(true));
            for (int i = 0; i < 4; i++) Next(t, 0);
            Assert.That(t.IsOccupied(1), Is.EqualTo(false));
        }

        [Test]
        public void CompleteApartmentFillsAndPaysADailyShareOfTheRent()
        {
            var t = new Tenancy();
            Assert.That(Next(t), Is.EqualTo(One));
            Assert.That(t.Money, Is.EqualTo(Tenancy.StartMoney)); // nothing on the day they move in
            Next(t);
            Assert.That(t.Money, Is.EqualTo(Tenancy.StartMoney + 114));
            for (int i = 0; i < 6; i++) Next(t);
            Assert.That(t.Money, Is.EqualTo(Tenancy.StartMoney + 800));
        }

        [Test]
        public void TooExpensiveStaysEmpty()
        {
            var t = new Tenancy();
            Assert.That(Next(t, Tenancy.MoveInScore - 1), Is.Empty);
        }

        [Test]
        public void AHighRentIsAcceptedIfTheHomeIsWorthIt()
        {
            var t = new Tenancy();
            t.SetRent(1, 1200);
            Assert.That(Next(t), Is.EqualTo(One));
        }

        [Test]
        public void EndedLeaseStaysEmptyAndRentIsFixedDuringLease()
        {
            var t = new Tenancy();
            Next(t);
            t.SetRent(1, 950);
            Assert.That(t.Rent(1), Is.EqualTo(800));
            t.EndLease(1);
            Assert.That(Next(t), Is.Empty);
        }

        [Test]
        public void WallsChangeTheFingerprintButZonesDoNot()
        {
            var g = new FloorGrid(5, 5);
            for (int i = 1; i < 3; i++)
            {
                g.SetHorizontalWall(i, 1, true);
                g.SetHorizontalWall(i, 3, true);
                g.SetVerticalWall(1, i, true);
                g.SetVerticalWall(3, i, true);
            }
            RoomMap map = RoomDetector.Detect(g);
            Apartments.SetRoom(g, map, 0, 1);
            string before = LayoutLock.Fingerprint(g, map, 1);

            g.SetZone(1, 1, Side.North, Zone.Kitchen);
            Assert.That(LayoutLock.Fingerprint(g, map, 1), Is.EqualTo(before));

            g.SetVerticalWall(2, 1, true);
            Assert.That(LayoutLock.Fingerprint(g, RoomDetector.Detect(g), 1), Is.Not.EqualTo(before));
        }
    }
}
