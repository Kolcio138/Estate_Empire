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
            Assert.That(cafe.Contains("Needs a counter"), Is.EqualTo(true));
            Assert.That(cafe.Any(p => p.Contains("bedroom") || p.Contains("kitchen")), Is.EqualTo(false));
            Assert.That(Apartments.Problems(g, map, 2).Count, Is.EqualTo(0));
        }
    }
}
