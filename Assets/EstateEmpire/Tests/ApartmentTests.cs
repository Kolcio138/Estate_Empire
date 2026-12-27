using EstateEmpire.Core;
using NUnit.Framework;

namespace EstateEmpire.Tests
{
    public class ApartmentTests
    {
        // Three 3x3 rooms side by side: bedroom, bathroom, kitchen.
        // Doors: outside - bedroom - bathroom - kitchen.
        private static FloorGrid Flat()
        {
            var g = new FloorGrid(20, 20);
            for (int x = 2; x < 11; x++)
            {
                g.SetHorizontalWall(x, 2, true);
                g.SetHorizontalWall(x, 5, true);
            }
            for (int y = 2; y < 5; y++)
                foreach (int x in new[] { 2, 5, 8, 11 })
                    g.SetVerticalWall(x, y, true);
            foreach (int x in new[] { 2, 5, 8 })
                g.SetOpening(new Edge(false, x, 3), Opening.Door);

            RoomMap map = RoomDetector.Detect(g);
            var classes = new[] { RoomClass.Bedroom, RoomClass.Bathroom, RoomClass.Kitchen };
            for (int i = 0; i < 3; i++)
            {
                g.Classes.Set(map, i, classes[i]);
                Apartments.SetRoom(g, map, i, 1);
            }

            g.AddFurniture(new Furniture(FurnitureType.Bed, 3, 2, 0));
            g.AddFurniture(new Furniture(FurnitureType.Toilet, 6, 2, 0));
            g.AddFurniture(new Furniture(FurnitureType.Shower, 6, 4, 0));
            g.AddFurniture(new Furniture(FurnitureType.Stove, 9, 2, 0));
            g.AddFurniture(new Furniture(FurnitureType.Fridge, 10, 2, 0));
            return g;
        }

        private static string Check(FloorGrid g, int id = 1) =>
            string.Join("; ", Apartments.Problems(g, RoomDetector.Detect(g), id));

        [Test]
        public void CompleteApartmentHasNoProblems()
        {
            Assert.That(Check(Flat()), Is.EqualTo(""));
        }

        [Test]
        public void ReportsAMissingClass()
        {
            FloorGrid g = Flat();
            g.Classes.Set(RoomDetector.Detect(g), 1, RoomClass.None);
            Assert.That(Check(g), Is.EqualTo("Needs a bathroom"));
        }

        [Test]
        public void ReportsNoEntranceAndUnreachableRooms()
        {
            FloorGrid g = Flat();
            g.SetOpening(new Edge(false, 2, 3), Opening.None);
            Assert.That(Check(g), Is.EqualTo("Needs an entrance door"));

            g.SetOpening(new Edge(false, 2, 3), Opening.Door);
            g.SetOpening(new Edge(false, 8, 3), Opening.Window);
            Assert.That(Check(g), Is.EqualTo("Rooms not reachable by door: 1"));
        }

        [Test]
        public void EntranceMayUseACorridorButNotAnotherApartment()
        {
            FloorGrid g = Flat();
            g.SetOpening(new Edge(false, 2, 3), Opening.None);
            // A fourth room on the left with a door to outside.
            for (int x = 0; x < 2; x++)
            {
                g.SetHorizontalWall(x, 2, true);
                g.SetHorizontalWall(x, 5, true);
            }
            for (int y = 2; y < 5; y++) g.SetVerticalWall(0, y, true);
            g.SetOpening(new Edge(false, 0, 3), Opening.Door);
            g.SetOpening(new Edge(false, 2, 3), Opening.Door);
            Assert.That(Check(g), Is.EqualTo(""));

            Apartments.SetRoom(g, RoomDetector.Detect(g), 0, 2);
            Assert.That(Check(g), Is.EqualTo("Needs an entrance door"));
        }

        [Test]
        public void SplittingARoomKeepsBothHalvesInTheApartment()
        {
            FloorGrid g = Flat();
            for (int x = 2; x < 5; x++) g.SetHorizontalWall(x, 3, true);
            RoomMap map = RoomDetector.Detect(g);
            Apartments.Normalize(g, map);
            Assert.That(g.GetUnit(3, 2, Side.North), Is.EqualTo(1));
            Assert.That(g.GetUnit(3, 4, Side.North), Is.EqualTo(1));
        }

        [Test]
        public void MergingTwoApartmentsIsReportedNotHidden()
        {
            FloorGrid g = Flat();
            Apartments.SetRoom(g, RoomDetector.Detect(g), 2, 2);
            for (int y = 2; y < 5; y++) g.SetVerticalWall(8, y, false);
            Apartments.Normalize(g, RoomDetector.Detect(g));
            Assert.That(Check(g).Contains("Shares a room with apartment 2"), Is.EqualTo(true));
        }

        [Test]
        public void ApartmentsSurviveSaveAndLoad()
        {
            FloorGrid loaded = FloorPlanFile.Read(FloorPlanFile.Write(Flat()));
            Assert.That(Check(loaded), Is.EqualTo(""));
        }
    }
}
