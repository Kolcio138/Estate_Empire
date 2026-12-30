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
            var items = g.Furniture.ToList();
            foreach (Furniture f in items) g.RemoveFurniture(f);
            RoomMap map = RoomDetector.Detect(g);
            foreach (Furniture f in items)
            {
                Assert.That(FurnitureRules.WhyNot(g, map, f), Is.EqualTo(null), f.Type + " " + f.X + " " + f.Y);
                g.AddFurniture(f);
            }
        }

        // A common zone in the middle of the corridor, with two chairs at a table.
        private static void MakeCorner(FloorGrid g)
        {
            new ZoneStroke(g, RoomDetector.Detect(g), 15.5f, 15.5f, Zone.Common).Extend(20.5f, 18.5f);
            g.AddFurniture(new Furniture(FurnitureType.Chair, 17, 15, 2));
            g.AddFurniture(new Furniture(FurnitureType.Table, 17, 16, 0));
            g.AddFurniture(new Furniture(FurnitureType.Chair, 17, 17, 0));
        }

        [Test]
        public void ACommonZoneRaisesHappinessAndSurvivesSaving()
        {
            FloorGrid g = Career.Building();
            Person person = Person.Find("Kuba");
            int before = Happiness.Score(g, 2, person, true);
            MakeCorner(g);
            FloorGrid loaded = FloorPlanFile.Read(FloorPlanFile.Write(g));
            Assert.That(Career.HasCorner(loaded), Is.EqualTo(true));
            Assert.That(Happiness.Score(loaded, 2, person, true), Is.EqualTo(before + Happiness.CornerBonus));
        }

        [Test]
        public void TheCorridorCanBeFurnishedOnlyOnceItIsOwned()
        {
            FloorGrid before = Career.Building(), after = Career.Building();
            var bench = new Furniture(FurnitureType.Bench, 19, 17, 0);
            Assert.That(FurnitureRules.WhyNot(after, RoomDetector.Detect(after), bench), Is.EqualTo(null));
            after.AddFurniture(bench);
            Assert.That(Career.OnlyOwnChanged(before, after, Owned), Is.EqualTo(false));
            Assert.That(Career.OnlyOwnChanged(before, after, Owned, true), Is.EqualTo(true));
        }

        [Test]
        public void ACommonZoneNeverCoversAnApartment()
        {
            FloorGrid g = Career.Building();
            new ZoneStroke(g, RoomDetector.Detect(g), 8.5f, 12.5f, Zone.Common).Extend(10.5f, 13.5f);
            Assert.That(g.GetZone(9, 12, Side.North), Is.EqualTo(Zone.None));
        }

        [Test]
        public void PeopleMeetOnSeatsAndNeverOnTheTable()
        {
            FloorGrid g = Career.Building();
            MakeCorner(g);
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
        public void OwnedCorridorsAreSaved()
        {
            var t = new Tenancy(Career.StartMoney);
            t.OwnCorridor(2);
            string text = CareerSave.Write(Career.AllFloors(), t, new[] { 4 });
            CareerSave.Read(text, out _, out Tenancy loaded, out _);
            Assert.That(loaded.HasCorridor(2), Is.EqualTo(true));
            Assert.That(loaded.HasCorridor(0), Is.EqualTo(false));
        }

        [Test]
        public void AnOldCommonCornerBecomesACorridorWithACommonZone()
        {
            FloorGrid[] floors = Career.AllFloors();
            floors[0].AddFurniture(new Furniture(FurnitureType.Chair, 17, 15, 2));
            floors[0].AddFurniture(new Furniture(FurnitureType.Chair, 17, 17, 0));
            string text = CareerSave.Write(floors, new Tenancy(Career.StartMoney), new[] { 4 });
            text = text.Insert(text.IndexOf("\nplan"), "\ncorner");
            CareerSave.Read(text, out FloorGrid[] loaded, out Tenancy t, out _);
            Assert.That(t.HasCorridor(0), Is.EqualTo(true));
            Assert.That(Career.HasCorner(loaded[0]), Is.EqualTo(true));
        }

        [Test]
        public void NewApartmentsKeepTheirFloorWithoutALimit()
        {
            FloorGrid[] floors = Career.AllFloors();
            for (int f = 0; f < floors.Length; f++)
            {
                int id = Career.NewId(floors[f], f);
                Assert.That(Career.FloorOf(id), Is.EqualTo(f));
                floors[f].SetUnit(17, 16, Side.North, id);
                int next = Career.NewId(floors[f], f);
                Assert.That(Career.FloorOf(next), Is.EqualTo(f));
                Assert.That(next, Is.EqualTo(id + Career.Floors));
            }
        }

        [Test]
        public void SavingWorksWithNoApartmentsLeft()
        {
            string text = CareerSave.Write(Career.AllFloors(), new Tenancy(5), new int[0]);
            CareerSave.Read(text, out _, out _, out var owned);
            Assert.That(owned.Count, Is.EqualTo(0));
        }

        // Walls of a room hanging on the left side of the building, from x = 0 to the outer wall.
        private static void Annex(FloorGrid g)
        {
            for (int x = 0; x < 2; x++)
            {
                g.SetHorizontalWall(x, 10, true);
                g.SetHorizontalWall(x, 13, true);
            }
            for (int y = 10; y < 13; y++) g.SetVerticalWall(0, y, true);
        }

        [Test]
        public void NewSpaceCostsPerTileOnTheGroundAndMoreOverAir()
        {
            FloorGrid below = Career.Building(), before = Career.Floor(1), after = Career.Floor(1);
            Annex(after);
            Assert.That(Costs.Space(below, before, after), Is.EqualTo(6 * Costs.OverAirTile));
            Assert.That(Costs.Space(below, after, before), Is.EqualTo(-3 * Costs.OverAirTile));
            Assert.That(Costs.Space(null, before, after), Is.EqualTo(6 * Costs.LandTile));
            Annex(below);
            Assert.That(Costs.Space(below, before, after), Is.EqualTo(6 * Costs.OverFloorTile));
            Assert.That(Costs.Space(below, after, before), Is.EqualTo(-3 * Costs.OverFloorTile));
        }

        [Test]
        public void TheGroundUnderAnUpstairsRoomCannotBeRemoved()
        {
            FloorGrid ground = Career.Building(), without = Career.Building(), upper = Career.Floor(1);
            Annex(ground);
            Annex(upper);
            Assert.That(Career.WhyNotExtend(ground, without, upper) != null, Is.EqualTo(true));
            Assert.That(Career.WhyNotExtend(without, ground, upper), Is.EqualTo(null));
            Assert.That(Career.WhyNotExtend(ground, without, Career.Floor(1)), Is.EqualTo(null));
        }

        [Test]
        public void TheStairsStayInTheCorridor()
        {
            FloorGrid before = Career.Building(), after = Career.Building();
            var (x, y) = after.Stairs[0];
            after.SetUnit(x, y, Side.North, 31);
            Assert.That(Career.WhyNotExtend(before, after, null) != null, Is.EqualTo(true));
        }

        [Test]
        public void AFloorIsYoursWithEveryApartmentAndTheCorridor()
        {
            FloorGrid g = Career.Building();
            var all = Apartments.Ids(g);
            Assert.That(Career.OwnsFloor(g, true, all), Is.EqualTo(true));
            Assert.That(Career.OwnsFloor(g, false, all), Is.EqualTo(false));
            Assert.That(Career.OwnsFloor(g, true, Owned), Is.EqualTo(false));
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
