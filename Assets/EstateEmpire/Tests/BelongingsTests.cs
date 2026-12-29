using System.Linq;
using NUnit.Framework;
using EstateEmpire.Core;

namespace EstateEmpire.Tests
{
    public class BelongingsTests
    {
        private static FloorGrid Flat(int size)
        {
            var g = new FloorGrid(10, 10);
            for (int i = 0; i < size; i++)
            {
                g.SetHorizontalWall(i, 0, true);
                g.SetHorizontalWall(i, size, true);
                g.SetVerticalWall(0, i, true);
                g.SetVerticalWall(size, i, true);
            }
            for (int x = 0; x < size; x++)
                for (int y = 0; y < size; y++)
                    for (int s = 0; s < 4; s++) g.SetUnit(x, y, (Side)s, 1);
            return g;
        }

        [Test]
        public void GoesInsideTheApartmentAgainstAWall()
        {
            var g = Flat(4);
            Furniture kit = Belongings.FindSpot(g, 1, FurnitureType.DrumKit);
            Assert.That(kit != null, Is.EqualTo(true));
            Assert.That(g.GetUnit(kit.X, kit.Y, Side.North), Is.EqualTo(1));
            Assert.That(Belongings.FindSpot(g, 2, FurnitureType.DrumKit) == null, Is.EqualTo(true));
        }

        [Test]
        public void NoSpotWhenFull()
        {
            var g = Flat(2);
            for (int x = 0; x < 2; x++)
                for (int y = 0; y < 2; y++) g.AddFurniture(new Furniture(FurnitureType.Chair, x, y, 0));
            Assert.That(Belongings.FindSpot(g, 1, FurnitureType.Speaker) == null, Is.EqualTo(true));
        }

        [Test]
        public void SweptWhenTheOwnerIsGoneAndNotBeforehand()
        {
            var g = Flat(4);
            var floors = new[] { g };
            var t = Tenancy.Load(new[] { "money 1 1000", "tenant 1 Wojtek 500 0 80 0 0" });
            g.AddFurniture(Belongings.FindSpot(g, 1, FurnitureType.DrumKit));
            Belongings.Sweep(floors, t);
            Assert.That(g.Furniture.Count, Is.EqualTo(1));
            t.EndLease(1);
            Belongings.Sweep(floors, t);
            Assert.That(g.Furniture.Count, Is.EqualTo(0));
        }

        [Test]
        public void SurvivesSavingAndStaysOutOfPrices()
        {
            var g = Flat(4);
            string before = FloorPlanFile.Write(g);
            g.AddFurniture(new Furniture(FurnitureType.Plants, 1, 1, 0));
            var back = FloorPlanFile.Read(FloorPlanFile.Write(g));
            Assert.That(back.Furniture.Single().Type, Is.EqualTo(FurnitureType.Plants));
            Assert.That(Costs.OfChange(FloorPlanFile.Read(before), back), Is.EqualTo(0));
        }
    }
}
