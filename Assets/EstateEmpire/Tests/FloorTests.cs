using System.Linq;
using EstateEmpire.Core;
using NUnit.Framework;

namespace EstateEmpire.Tests
{
    public class FloorTests
    {
        [TestCase(1, 11)]
        [TestCase(2, 21)]
        public void UpperFloorsHaveTenFinishedApartmentsOfTheirOwn(int level, int first)
        {
            FloorGrid g = Career.Floor(level);
            RoomMap map = RoomDetector.Detect(g);
            var ids = Apartments.Ids(g);
            Assert.That(ids, Is.EqualTo(Enumerable.Range(first, 10).ToList()));
            foreach (int id in ids)
            {
                Assert.That(Career.FloorOf(id), Is.EqualTo(level));
                Assert.That(Apartments.Problems(g, map, id), Is.Empty);
            }
        }

        [TestCase(1)]
        [TestCase(2)]
        public void EveryUpstairsTenantCanWalkToTheStairs(int level)
        {
            FloorGrid g = Career.Floor(level);
            foreach (int id in Apartments.Ids(g))
            {
                Furniture bed = g.Furniture.First(f => f.Type == FurnitureType.Bed
                    && g.GetUnit(f.X, f.Y, Side.North) == id);
                var path = Walking.Path(g, id, s => g.Stairs.Contains((s.X, s.Y)),
                    new Spot(bed.X, bed.Y, Side.North));
                Assert.That(path, Is.Not.Null);
            }
        }

        [Test]
        public void ASaveFromTheOneFloorBuildingStillLoads()
        {
            string plan = FloorPlanFile.Write(Career.Building());
            plan = string.Join("\n", plan.Split('\n').Where(l => !l.StartsWith("s ")))
                .Replace("EstateEmpire 5", "EstateEmpire 4");
            CareerSave.Read("EstateEmpireCareer 1\nowned 4\nmoney 3 700\nplan\n" + plan,
                out FloorGrid[] floors, out Tenancy t, out _);
            Assert.That(floors.Length, Is.EqualTo(Career.Floors));
            Assert.That(floors[0].Stairs.Count, Is.EqualTo(2));
            Assert.That(Apartments.Ids(floors[2]).Count, Is.EqualTo(10));
            Assert.That(t.Money, Is.EqualTo(700));
        }

        [Test]
        public void CheckingOneFloorKeepsBreakdownsOnAnother()
        {
            var t = Tenancy.Load(new[] { "money 1 0", "broken 11 " + (int)FurnitureType.Toilet + " 0" });
            t.PruneBroken(Career.Floor(0));
            Assert.That(t.IsBroken(11, FurnitureType.Toilet), Is.EqualTo(true));
        }

        [Test]
        public void BreakdownsAgeOnceADayOnAnyFloor()
        {
            FloorGrid[] floors = Career.AllFloors();
            var t = Tenancy.Load(new[]
            {
                "money 1 0", "broken 11 " + (int)FurnitureType.Toilet + " 0", "tenant 11 Kuba 850 0 80 0 0"
            });
            t.UpdateRepairs(id => floors[Career.FloorOf(id)], new[] { 1, 11 }, out _, out _);
            Assert.That(t.RepairPenalty(11), Is.EqualTo(Tenancy.BrokenPenalty + Tenancy.PenaltyPerDay));
        }

        [Test]
        public void EveryApartmentCanFindAnEasyTenantWhenAllOthersAreLet()
        {
            FloorGrid[] floors = Career.AllFloors();
            var t = new Tenancy();
            for (int id = 1; id <= Career.Floors * Career.ApartmentsPerFloor; id++)
            {
                if (id == Career.FirstApartment) continue; // full of junk
                FloorGrid g = floors[Career.FloorOf(id)];
                Person easy = t.Applicants(g, id)[0];
                Assert.That(easy.Demand == Demand.None, Is.EqualTo(true));
                Assert.That(t.Accept(g, id, easy, true), Is.EqualTo(true));
            }
        }
    }
}
