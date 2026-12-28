using System.Linq;
using EstateEmpire.Core;
using NUnit.Framework;

namespace EstateEmpire.Tests
{
    public class TenancyTests
    {
        // Apartment 1 of the career floor is fully furnished, 36 m².
        private static FloorGrid Home => Career.Building();

        private static Person Accept(Tenancy t, int id = 1)
        {
            Person person = t.Applicants(Home, id)[0];
            Assert.That(t.Accept(Home, id, person, true), Is.EqualTo(true));
            return person;
        }

        private static void Days(Tenancy t, int days, int score = 70)
        {
            for (int i = 0; i < days; i++) t.NextDay(_ => score, out _, out _);
        }

        [Test]
        public void NobodyMovesInUntilAccepted()
        {
            var t = new Tenancy();
            Days(t, 10);
            Assert.That(t.IsOccupied(1), Is.EqualTo(false));
            Assert.That(t.Money, Is.EqualTo(Tenancy.StartMoney));
        }

        [Test]
        public void ATenantPaysADailyShareOfTheAgreedRent()
        {
            var t = new Tenancy();
            Person person = Accept(t);
            int rent = Tenancy.Offer(Home, 1, person);
            Assert.That(t.Rent(1), Is.EqualTo(rent));
            Days(t, Tenancy.DaysPerMonth);
            Assert.That(t.Money, Is.EqualTo(Tenancy.StartMoney + rent));
        }

        [Test]
        public void UnhappyTenantLeavesAfterAWhile()
        {
            var t = new Tenancy();
            Accept(t);
            Days(t, 3, 0);
            Assert.That(t.IsOccupied(1), Is.EqualTo(true));
            Days(t, 4, 0);
            Assert.That(t.IsOccupied(1), Is.EqualTo(false));
        }

        [Test]
        public void ApplicantsStayTheSameForAMonthThenChange()
        {
            var t = new Tenancy();
            string Names() => string.Join(",", t.Applicants(Home, 1).Select(p => p.Name));
            string first = Names();
            Days(t, Tenancy.DaysPerMonth - 1);
            Assert.That(Names(), Is.EqualTo(first));
            var seen = new System.Collections.Generic.HashSet<string> { first };
            for (int month = 0; month < 5; month++)
            {
                Days(t, Tenancy.DaysPerMonth);
                seen.Add(Names());
            }
            Assert.That(seen.Count > 1, Is.EqualTo(true));
        }

        [Test]
        public void EveryMonthOffersThreeAndOneIsEasyEvenWithNineNeighboursLet()
        {
            var t = new Tenancy();
            foreach (int id in new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9 })
            {
                var list = t.Applicants(Home, id);
                Assert.That(list.Count, Is.EqualTo(Tenancy.ApplicantsShown));
                Assert.That(list[0].Demand == Demand.None && list[0].StayMonths == 0, Is.EqualTo(true));
                Assert.That(t.Accept(Home, id, list[0], true), Is.EqualTo(true));
            }
            var last = t.Applicants(Home, 10);
            Assert.That(last[0].Demand == Demand.None, Is.EqualTo(true));
            Assert.That(last.Any(p => t.Occupied.Any(id => t.Tenant(id) == p)), Is.EqualTo(false));
        }

        [Test]
        public void SmallApartmentsGetNobodyWhoWantsSpace()
        {
            var t = new Tenancy();
            for (int month = 0; month < 30; month++)
            {
                Assert.That(t.Applicants(Home, 1).Any(p => p.Demand == Demand.Space), Is.EqualTo(false));
                Days(t, Tenancy.DaysPerMonth);
            }
        }

        [Test]
        public void ADemandMustBeMet()
        {
            FloorGrid bare = Career.Building();
            Career.MoveOut(bare, 1);
            var t = new Tenancy();
            Assert.That(t.WhyNotAccept(bare, 1, Person.Find("Tomek"), true), Is.EqualTo("Needs a table"));
            Assert.That(t.WhyNotAccept(Home, 1, Person.Find("Tomek"), true), Is.Null);
            Assert.That(t.WhyNotAccept(Home, 1, Person.Find("Tomek"), false), Is.EqualTo("Finish the apartment first"));
        }

        [Test]
        public void AFixedStayEndsOnTime()
        {
            var t = Tenancy.Load(new[] { "money 1 0", "tenant 1 Elena 1100 0 80 0 0" });
            Days(t, 34, 80);
            Assert.That(t.IsOccupied(1), Is.EqualTo(true));
            t.NextDay(_ => 80, out var unhappy, out var finished);
            Assert.That(finished.Count, Is.EqualTo(1));
            Assert.That(unhappy, Is.Empty);
            Assert.That(t.Money, Is.EqualTo(5 * 1100));
        }

        [Test]
        public void OlderSavesStillLoad()
        {
            var t = Tenancy.Load(new[] { "money 9 100", "apartment 1 850 1 8 60 0 971", "apartment 2 800 0" });
            Assert.That(t.Rent(1), Is.EqualTo(850));
            Assert.That(t.Tenant(1).Demand == Demand.None, Is.EqualTo(true));
            Assert.That(t.IsOccupied(2), Is.EqualTo(false));
        }

        [Test]
        public void AnUnknownNameIsRejected() =>
            Assert.Throws<System.FormatException>(
                () => Tenancy.Load(new[] { "money 1 0", "tenant 1 Nobody 800 0 80 0 0" }));

        [Test]
        public void NamesAreSingleWordsAndUnique() =>
            Assert.That(Person.All.Select(p => p.Name).Where(n => !n.Contains(" ")).Distinct().Count(),
                Is.EqualTo(Person.All.Count));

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
