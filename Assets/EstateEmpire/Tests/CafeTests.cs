using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using EstateEmpire.Core;

namespace EstateEmpire.Tests
{
    public class CafeTests
    {
        [Test]
        public void BusinessesCanBeFoundByTheNameInASave()
        {
            foreach (Person cafe in Person.Businesses)
                Assert.That(Person.Find(cafe.Name).IsBusiness, Is.EqualTo(true));
            var t = Tenancy.Load(new[] { "money 1 0", "tenant 2 Sowa 1500 0 80 0 0" });
            Assert.That(t.IsBusiness(2), Is.EqualTo(true));
            Assert.That(Tenancy.Load(t.SaveLines().ToList()).Tenant(2).Workers, Is.EqualTo(3));
        }

        [Test]
        public void NoisyOnlyWhileOpenAndNeverAsleep()
        {
            var g = new FloorGrid(10, 10);
            for (int x = 0; x < 10; x++)
                for (int y = 0; y < 10; y++)
                    for (int s = 0; s < 4; s++) g.SetUnit(x, y, (Side)s, 1);
            g.AddFurniture(new Furniture(FurnitureType.Counter, 0, 0, 0));
            g.AddFurniture(new Furniture(FurnitureType.Table, 4, 4, 0));
            var floors = new[] { g };
            Resident sowa = Noise.Living(1, Person.Find("Sowa"), 1);
            Assert.That(Noise.SourcesOf(floors, sowa, 13).Count, Is.EqualTo(0));
            Assert.That(Noise.SourcesOf(floors, sowa, 14).Count, Is.EqualTo(2));
            Assert.That(Noise.SourcesOf(floors, sowa, 22).Max(s => s.Level), Is.EqualTo(11));
            Assert.That(Noise.SourcesOf(floors, sowa, 23).Count, Is.EqualTo(0));
            Assert.That(Noise.Evaluate(floors, new List<Resident> { sowa })[1].Hours, Is.EqualTo(0));
        }

        [Test]
        public void ACafeNeedsItsOwnThingsInsteadOfABedroom()
        {
            var floors = Career.AllFloors();
            var g = floors[0];
            var map = RoomDetector.Detect(g);
            List<string> cafe = Apartments.Problems(g, map, 2, true);
            Assert.That(cafe.Contains("Needs a café room"), Is.EqualTo(true));
            Assert.That(cafe.Any(p => p.Contains("bedroom") || p.Contains("kitchen")), Is.EqualTo(false));
            Assert.That(Apartments.Problems(g, map, 2).Count, Is.EqualTo(0));
        }

        [Test]
        public void CafeFurnitureMustStandInTheCafeRoom()
        {
            var g = new FloorGrid(10, 10);
            for (int i = 0; i < 5; i++)
            {
                g.SetHorizontalWall(i, 0, true);
                g.SetHorizontalWall(i, 5, true);
                g.SetVerticalWall(0, i, true);
                g.SetVerticalWall(5, i, true);
            }
            for (int x = 0; x < 5; x++)
                for (int y = 0; y < 5; y++)
                    for (int s = 0; s < 4; s++) g.SetUnit(x, y, (Side)s, 1);
            g.AddFurniture(new Furniture(FurnitureType.Counter, 0, 4, 0));
            var map = RoomDetector.Detect(g);
            int room = map.RoomIndexAt(1, 1, Side.North);
            g.Classes.Set(map, room, RoomClass.Bathroom);
            Assert.That(Apartments.Problems(g, map, 1, true).Contains("Needs a café room"), Is.EqualTo(true));
            g.Classes.Set(map, room, RoomClass.Cafe);
            List<string> problems = Apartments.Problems(g, map, 1, true);
            Assert.That(problems.Contains("Café room needs a counter"), Is.EqualTo(false));
            Assert.That(problems.Contains("Café room needs 2 tables"), Is.EqualTo(true));
        }

        [Test]
        public void ResidentsFromAnyFloorDropInWhileTheCafeIsOpen()
        {
            var floors = Career.AllFloors();
            var people = new List<(int, Routine)>
            {
                (3, Routine.Of(Lifestyle.Unemployed, 3, 1)), (13, Routine.Of(Lifestyle.Unemployed, 13, 1))
            };
            var cafes = new List<(int, Routine)> { (2, Routine.Business(7, 15)) };
            List<Visit> all = Enumerable.Range(1, 30)
                .SelectMany(d => Visits.Plan(floors, people, d, cafes)).ToList();
            Assert.That(all.Count > 5, Is.EqualTo(true));
            Assert.That(all.Any(v => v.Guest == 13), Is.EqualTo(true)); // from upstairs
            foreach (Visit v in all)
            {
                Assert.That(v.Start >= 7 && v.Start + Visits.Hours <= 15, Is.EqualTo(true));
            }
        }
    }
}
