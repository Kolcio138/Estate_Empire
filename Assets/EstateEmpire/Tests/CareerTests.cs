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
                new Furniture(FurnitureType.Toilet, 3, 4, 0), new Furniture(FurnitureType.Shower, 3, 6, 0),
                new Furniture(FurnitureType.Bed, 3, 7, 0), new Furniture(FurnitureType.Stove, 7, 4, 0),
                new Furniture(FurnitureType.Fridge, 8, 4, 0)
            })
            {
                Assert.That(FurnitureRules.WhyNot(g, map, item), Is.EqualTo(null));
                g.AddFurniture(item);
            }
            Assert.That(Apartments.Problems(g, map, 1), Is.Empty);
        }

        [Test]
        public void ASavedCareerLoadsTheSame()
        {
            FloorGrid g = Career.Building();
            var t = new Tenancy(Career.StartMoney);
            t.SetRent(1, 850);
            t.SetListed(2, false);
            for (int day = 0; day < 9; day++) t.NextDay(new[] { 1 }, id => 60, out _);
            string text = CareerSave.Write(g, t, new[] { 2, 1 });

            CareerSave.Read(text, out FloorGrid grid, out Tenancy loaded, out var owned);
            Assert.That(CareerSave.Write(grid, loaded, owned), Is.EqualTo(text));
            Assert.That(loaded.IsOccupied(1), Is.EqualTo(true));
            Assert.That(loaded.Money, Is.EqualTo(t.Money));
            Assert.That(loaded.IsListed(2), Is.EqualTo(false));
        }

        [Test]
        public void ADamagedCareerSaveIsRejected()
        {
            Assert.Throws<System.FormatException>(
                () => CareerSave.Read("nonsense", out _, out _, out _));
        }

        [Test]
        public void NeighboursAreFurnishedAndTakeEverythingWhenTheyLeave()
        {
            FloorGrid g = Career.Building();
            RoomMap map = RoomDetector.Detect(g);
            for (int id = 2; id <= 4; id++)
            {
                Assert.That(Apartments.Problems(g, map, id), Is.Empty);
                Career.MoveOut(g, id);
            }
            Assert.That(g.Furniture.All(f => f.Type == FurnitureType.Junk), Is.EqualTo(true));
        }

        [Test]
        public void TheCommonCornerRaisesHappinessAndSurvivesSaving()
        {
            FloorGrid g = Career.Building();
            int before = Happiness.Score(g, 2, 1100, true);
            Career.FurnishCorner(g);
            FloorGrid loaded = FloorPlanFile.Read(FloorPlanFile.Write(g));
            Assert.That(Career.HasCorner(loaded), Is.EqualTo(true));
            Assert.That(Happiness.Score(loaded, 2, 1100, true), Is.EqualTo(before + Happiness.CornerBonus));
        }

        [Test]
        public void EveryApartmentIsSixBySix()
        {
            FloorGrid g = Career.Building();
            for (int id = 1; id <= 4; id++)
                Assert.That(Happiness.Area(g, id), Is.EqualTo(36f));
        }

        [Test]
        public void TenantFurnitureCanBeMovedButNotSold()
        {
            FloorGrid Home(int tableX, bool table)
            {
                FloorGrid g = Career.Building();
                foreach (Furniture junk in g.Furniture.ToList()) g.RemoveFurniture(junk);
                g.AddFurniture(new Furniture(FurnitureType.Toilet, 3, 4, 0));
                g.AddFurniture(new Furniture(FurnitureType.Shower, 3, 6, 0));
                g.AddFurniture(new Furniture(FurnitureType.Bed, 3, 7, 0));
                g.AddFurniture(new Furniture(FurnitureType.Stove, 7, 4, 0));
                g.AddFurniture(new Furniture(FurnitureType.Fridge, 8, 4, 0));
                if (table) g.AddFurniture(new Furniture(FurnitureType.Table, tableX, 8, 0));
                return g;
            }
            bool Keeps(FloorGrid after) => FurnitureRules.TenantKeepsFurniture(
                Home(6, true), after, RoomDetector.Detect(after), 1);

            Assert.That(Keeps(Home(7, true)), Is.EqualTo(true));
            Assert.That(Keeps(Home(6, false)), Is.EqualTo(false));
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
