using System.Linq;
using EstateEmpire.Core;
using NUnit.Framework;

namespace EstateEmpire.Tests
{
    public class CareerTests
    {
        private static readonly int[] Owned = { 4 };

        [Test]
        public void FurnishingAfterClearingTheJunkCompletesTheApartment()
        {
            FloorGrid g = Career.Building();
            RoomMap map = RoomDetector.Detect(g);
            Assert.That(Apartments.Problems(g, map, 4).Count > 0, Is.EqualTo(true));

            Career.MoveOut(g, 4);
            foreach (var item in new[]
            {
                new Furniture(FurnitureType.Toilet, 13, 10, 0), new Furniture(FurnitureType.Shower, 13, 11, 0),
                new Furniture(FurnitureType.Bed, 8, 10, 0), new Furniture(FurnitureType.Stove, 8, 13, 0),
                new Furniture(FurnitureType.Fridge, 8, 14, 0)
            })
            {
                Assert.That(FurnitureRules.WhyNot(g, map, item), Is.EqualTo(null));
                g.AddFurniture(item);
            }
            Assert.That(Apartments.Problems(g, map, 4), Is.Empty);
        }

        [Test]
        public void ASavedCareerLoadsTheSame()
        {
            FloorGrid g = Career.Building();
            var t = new Tenancy(Career.StartMoney);
            Person person = t.Applicants(g, 1)[0];
            Assert.That(t.Accept(g, 1, person, true), Is.EqualTo(true));
            for (int day = 0; day < 9; day++) t.NextDay(id => 60, out _, out _);
            var floors = new[] { g, Career.Floor(1), Career.Floor(2) };
            string text = CareerSave.Write(floors, t, new[] { 2, 1 });

            CareerSave.Read(text, out FloorGrid[] read, out Tenancy loaded, out var owned);
            Assert.That(CareerSave.Write(read, loaded, owned), Is.EqualTo(text));
            Assert.That(loaded.IsOccupied(1), Is.EqualTo(true));
            Assert.That(loaded.Money, Is.EqualTo(t.Money));
            Assert.That(loaded.Tenant(1).Name, Is.EqualTo(person.Name));
            Assert.That(loaded.Rent(1), Is.EqualTo(t.Rent(1)));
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
            foreach (int id in Apartments.Ids(g))
            {
                if (id == Career.FirstApartment) continue;
                Assert.That(Apartments.Problems(g, map, id), Is.Empty);
                Career.MoveOut(g, id);
            }
            Assert.That(g.Furniture.All(f => f.Type == FurnitureType.Junk), Is.EqualTo(true));
        }

        [Test]
        public void AllStartingFurnitureIsPlacedByTheRules()
        {
            FloorGrid g = Career.Building();
            Career.FurnishCorner(g);
            var items = g.Furniture.ToList();
            foreach (Furniture f in items) g.RemoveFurniture(f);
            RoomMap map = RoomDetector.Detect(g);
            foreach (Furniture f in items)
            {
                Assert.That(FurnitureRules.WhyNot(g, map, f), Is.EqualTo(null), f.Type + " " + f.X + " " + f.Y);
                g.AddFurniture(f);
            }
        }

        [Test]
        public void TheCommonCornerRaisesHappinessAndSurvivesSaving()
        {
            FloorGrid g = Career.Building();
            Person person = Person.Find("Kuba");
            int before = Happiness.Score(g, 2, person, true);
            Career.FurnishCorner(g);
            FloorGrid loaded = FloorPlanFile.Read(FloorPlanFile.Write(g));
            Assert.That(Career.HasCorner(loaded), Is.EqualTo(true));
            Assert.That(Happiness.Score(loaded, 2, person, true), Is.EqualTo(before + Happiness.CornerBonus));
        }

        [Test]
        public void TheHallCanBeFurnishedOnlyOnceTheCornerIsOwned()
        {
            FloorGrid before = Career.Building(), after = Career.Building();
            RoomMap map = RoomDetector.Detect(after);
            var bench = new Furniture(FurnitureType.Bench, 19, 17, 0);
            Assert.That(FurnitureRules.WhyNot(after, map, bench), Is.EqualTo(null));
            after.AddFurniture(bench);
            Assert.That(Career.OnlyOwnChanged(before, after, Owned), Is.EqualTo(false));
            Assert.That(Career.OnlyOwnChanged(before, after, Owned, true), Is.EqualTo(true));
        }

        [Test]
        public void TheHallDoesNotIncludeTheCorridorOrApartments()
        {
            FloorGrid g = Career.Building();
            Assert.That(Career.InHall(g, 17, 16), Is.EqualTo(true));
            Assert.That(Career.InHall(g, 11, 16), Is.EqualTo(false));
            Assert.That(Career.InHall(g, 23, 16), Is.EqualTo(false));
            Assert.That(Career.InHall(g, 12, 14), Is.EqualTo(false));
        }

        [Test]
        public void PeopleMeetOnSeatsAndNeverOnTheTable()
        {
            FloorGrid g = Career.Building();
            Career.FurnishCorner(g);
            var spots = Career.MeetingSpots(g);
            Assert.That(spots.Count, Is.EqualTo(2));
            Assert.That(spots.Contains((17, 16)), Is.EqualTo(false));
        }

        [Test]
        public void ChairsInAnApartmentAreNotACommonCorner()
        {
            FloorGrid g = Career.Building();
            g.AddFurniture(new Furniture(FurnitureType.Chair, 10, 14, 0));
            g.AddFurniture(new Furniture(FurnitureType.Chair, 11, 15, 0));
            Assert.That(Career.HasCorner(g), Is.EqualTo(false));
        }

        [Test]
        public void AChairTurnsToFaceTheTableBesideIt()
        {
            FloorGrid g = Career.Building();
            g.AddFurniture(new Furniture(FurnitureType.Table, 17, 16, 0));
            Assert.That(FurnitureRules.ChairRotation(g, 17, 15, 1), Is.EqualTo(2));
            Assert.That(FurnitureRules.ChairRotation(g, 16, 16, 0), Is.EqualTo(3));
            Assert.That(FurnitureRules.ChairRotation(g, 20, 18, 1), Is.EqualTo(1));
        }

        [Test]
        public void OwningTheCornerIsSaved()
        {
            var t = new Tenancy(Career.StartMoney) { CornerOwned = true };
            string text = CareerSave.Write(Career.AllFloors(), t, new[] { 4 });
            CareerSave.Read(text, out _, out Tenancy loaded, out _);
            Assert.That(loaded.CornerOwned, Is.EqualTo(true));
        }

        [Test]
        public void TenApartmentsArePricedByArea()
        {
            FloorGrid g = Career.Building();
            float[] areas = { 36, 36, 34, 34, 34, 36, 36, 34, 49, 49 };
            Assert.That(Apartments.Ids(g).Count, Is.EqualTo(areas.Length));
            for (int id = 1; id <= areas.Length; id++)
                Assert.That(Happiness.Area(g, id), Is.EqualTo(areas[id - 1]));
            Assert.That(Career.Price(g, 4), Is.EqualTo(3400));
            Assert.That(Career.Price(g, 9), Is.EqualTo(4900));
        }

        [Test]
        public void TenantFurnitureCanBeMovedButNotSold()
        {
            FloorGrid Home(int tableX, bool table)
            {
                FloorGrid g = Career.Building();
                Career.MoveOut(g, 4);
                g.AddFurniture(new Furniture(FurnitureType.Toilet, 13, 10, 0));
                g.AddFurniture(new Furniture(FurnitureType.Shower, 13, 11, 0));
                g.AddFurniture(new Furniture(FurnitureType.Bed, 8, 10, 0));
                g.AddFurniture(new Furniture(FurnitureType.Stove, 8, 13, 0));
                g.AddFurniture(new Furniture(FurnitureType.Fridge, 8, 14, 0));
                if (table) g.AddFurniture(new Furniture(FurnitureType.Table, tableX, 14, 0));
                return g;
            }
            bool Keeps(FloorGrid after) => FurnitureRules.TenantKeepsFurniture(
                Home(10, true), after, RoomDetector.Detect(after), 4);

            Assert.That(Keeps(Home(11, true)), Is.EqualTo(true));
            Assert.That(Keeps(Home(10, false)), Is.EqualTo(false));
        }

        [Test]
        public void OnlyYourOwnApartmentCanBeChanged()
        {
            FloorGrid before = Career.Building();

            FloorGrid inside = Career.Building();
            inside.SetVerticalWall(10, 14, true);
            Assert.That(Career.OnlyOwnChanged(before, inside, Owned), Is.EqualTo(true));

            FloorGrid corridor = Career.Building();
            corridor.SetVerticalWall(2, 17, false);
            Assert.That(Career.OnlyOwnChanged(before, corridor, Owned), Is.EqualTo(false));

            FloorGrid neighbour = Career.Building();
            neighbour.AddFurniture(new Furniture(FurnitureType.Table, 5, 14, 0));
            Assert.That(Career.OnlyOwnChanged(before, neighbour, Owned), Is.EqualTo(false));
        }
    }
}
