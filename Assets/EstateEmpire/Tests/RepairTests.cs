using System.Linq;
using EstateEmpire.Core;
using NUnit.Framework;

namespace EstateEmpire.Tests
{
    public class RepairTests
    {
        private static readonly int[] One = { 1 };

        // Apartment 1 of the career floor is fully furnished. Runs until something breaks.
        private static Tenancy Broken(FloorGrid g, out FurnitureType type, bool automatic = false)
        {
            var t = new Tenancy();
            t.Accept(g, 1, t.Applicants(g, 1)[0], true); // easy going, never fussy
            if (automatic)
            {
                t.NewGroup(1);
                t.SetAutoRepair(1, true);
            }
            for (int day = 0; day < 500; day++)
            {
                t.NextDay(_ => 80, out _, out _);
                t.UpdateRepairs(g, One, out var broke, out _);
                if (broke.Count == 0) continue;
                Assert.That(t.DaysLived(1) > Tenancy.DaysBeforeBreakdowns, Is.EqualTo(true));
                type = broke[0].type;
                return t;
            }
            throw new System.Exception("Nothing broke");
        }

        [Test]
        public void ABreakdownLowersHappinessMoreEachDayUntilRepaired()
        {
            FloorGrid g = Career.Building();
            Tenancy t = Broken(g, out FurnitureType type);
            Assert.That(t.RepairPenalty(1), Is.EqualTo(Tenancy.BrokenPenalty));
            t.NextDay(_ => 80, out _, out _);
            t.UpdateRepairs(g, One, out _, out _);
            Assert.That(t.RepairPenalty(1), Is.EqualTo(Tenancy.BrokenPenalty + Tenancy.PenaltyPerDay));

            int money = t.Money;
            Assert.That(t.TryRepair(1, type), Is.EqualTo(true));
            Assert.That(t.Money, Is.EqualTo(money - Tenancy.RepairCost(type)));
            Assert.That(t.RepairPenalty(1), Is.EqualTo(0));
            Assert.That(t.TryRepair(1, type), Is.EqualTo(false));
        }

        [Test]
        public void AnIgnoredBreakdownMakesTheTenantLeave()
        {
            FloorGrid g = Career.Building();
            Tenancy t = Broken(g, out _);
            for (int day = 0; day < 20 && t.IsOccupied(1); day++)
            {
                t.NextDay(id => 80 - t.RepairPenalty(id), out _, out _);
                t.UpdateRepairs(g, One, out _, out _);
            }
            Assert.That(t.IsOccupied(1), Is.EqualTo(false));
        }

        [Test]
        public void AGroupWithAutomaticRepairsFixesAtOnce()
        {
            Tenancy t = Broken(Career.Building(), out FurnitureType type, true);
            Assert.That(t.IsBroken(1, type), Is.EqualTo(false));
        }

        [Test]
        public void SoldThingsAreNoLongerBroken()
        {
            FloorGrid g = Career.Building();
            Tenancy t = Broken(g, out FurnitureType type);
            Career.MoveOut(g, 1);
            t.PruneBroken(g);
            Assert.That(t.IsBroken(1, type), Is.EqualTo(false));
        }

        [Test]
        public void GroupsAndBreakdownsAreSaved()
        {
            FloorGrid g = Career.Building();
            Tenancy t = Broken(g, out FurnitureType type);
            t.NewGroup(1);
            t.SetGroup(2, 1);
            t.SetAutoRepair(1, true);
            string text = CareerSave.Write(new[] { g, Career.Floor(1), Career.Floor(2) }, t, new[] { 1, 2 });
            CareerSave.Read(text, out FloorGrid[] floors, out Tenancy loaded, out var owned);
            Assert.That(CareerSave.Write(floors, loaded, owned), Is.EqualTo(text));
            Assert.That(loaded.IsBroken(1, type), Is.EqualTo(true));
            Assert.That(loaded.Members(1).Count, Is.EqualTo(2));
            Assert.That(loaded.AutoRepairs(2), Is.EqualTo(true));
        }

        [Test]
        public void ANewGroupStaysWhileItIsBeingFilled()
        {
            var t = new Tenancy();
            int group = t.NewGroup();
            t.Forget(3);
            t.SetGroup(1, 0);
            Assert.That(t.Groups.Count, Is.EqualTo(1));
            t.SetGroup(1, group);
            t.DeleteGroup(group);
            Assert.That(t.GroupOf(1), Is.EqualTo(0));
            Assert.That(t.Groups, Is.Empty);
        }

        [Test]
        public void TidyingUpKeepsTheGroupBeingFilled()
        {
            var t = new Tenancy();
            int left = t.NewGroup(), filling = t.NewGroup();
            t.RemoveEmptyGroups(filling);
            Assert.That(t.Groups.Contains(left), Is.EqualTo(false));
            t.SetGroup(1, filling);
            Assert.That(t.GroupOf(1), Is.EqualTo(filling));
        }

        [Test]
        public void DraggingOverRoomsMakesOneUnitOfTheFreeOnes()
        {
            var g = new FloorGrid(6, 4);
            for (int x = 0; x < 6; x++)
            {
                g.SetHorizontalWall(x, 0, true);
                g.SetHorizontalWall(x, 4, true);
            }
            for (int y = 0; y < 4; y++)
                foreach (int x in new[] { 0, 2, 4, 6 })
                    g.SetVerticalWall(x, y, true);
            RoomMap map = RoomDetector.Detect(g);

            // Just clipping the second room is enough.
            var touched = Apartments.FreeRoomsTouching(g, map, 2.2f, 2f, 1f, 1f);
            Assert.That(touched.Count, Is.EqualTo(2));
            Assert.That(Apartments.Create(g, map, touched), Is.EqualTo(1));
            Assert.That(Happiness.Area(g, 1), Is.EqualTo(16f));

            // Rooms that already belong to a unit are left alone.
            var next = Apartments.FreeRoomsTouching(g, map, 0.5f, 0.5f, 5.5f, 3.5f);
            Assert.That(next.Count, Is.EqualTo(1));
            Assert.That(Apartments.Create(g, map, next), Is.EqualTo(2));
        }

        [Test]
        public void AnEmptyGroupDisappears()
        {
            var t = new Tenancy();
            t.NewGroup(1);
            t.NewGroup(2);
            t.SetGroup(1, 2);
            Assert.That(t.Groups.Count, Is.EqualTo(1));
            t.SetGroup(1, 0);
            t.Forget(2);
            Assert.That(t.Groups, Is.Empty);
        }
    }
}
