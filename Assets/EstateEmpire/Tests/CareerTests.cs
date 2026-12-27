using System.Linq;
using EstateEmpire.Core;
using NUnit.Framework;

namespace EstateEmpire.Tests
{
    public class CareerTests
    {
        private static readonly int[] Owned = { 1 };

        [Test]
        public void FurnishingAfterClearingTheJunkCompletesTheApartment()
        {
            FloorGrid g = Career.Building();
            RoomMap map = RoomDetector.Detect(g);
            Assert.That(Apartments.Problems(g, map, 1).Count > 0, Is.EqualTo(true));

            foreach (Furniture junk in g.Furniture.ToList()) g.RemoveFurniture(junk);
            foreach (var item in new[]
            {
                new Furniture(FurnitureType.Toilet, 4, 4, 0), new Furniture(FurnitureType.Shower, 4, 6, 0),
                new Furniture(FurnitureType.Bed, 4, 7, 0), new Furniture(FurnitureType.Stove, 7, 4, 0),
                new Furniture(FurnitureType.Fridge, 8, 4, 0)
            })
            {
                Assert.That(FurnitureRules.WhyNot(g, map, item), Is.EqualTo(null));
                g.AddFurniture(item);
            }
            Assert.That(Apartments.Problems(g, map, 1), Is.Empty);
        }

        [Test]
        public void OnlyYourOwnApartmentCanBeChanged()
        {
            FloorGrid before = Career.Building();

            FloorGrid inside = Career.Building();
            inside.SetVerticalWall(7, 5, true);
            Assert.That(Career.OnlyOwnChanged(before, inside, Owned), Is.EqualTo(true));

            FloorGrid corridor = Career.Building();
            corridor.SetVerticalWall(9, 7, false);
            Assert.That(Career.OnlyOwnChanged(before, corridor, Owned), Is.EqualTo(false));

            FloorGrid neighbour = Career.Building();
            neighbour.AddFurniture(new Furniture(FurnitureType.Table, 12, 5, 0));
            Assert.That(Career.OnlyOwnChanged(before, neighbour, Owned), Is.EqualTo(false));
        }
    }
}
