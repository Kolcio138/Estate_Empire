using EstateEmpire.Core;
using NUnit.Framework;

namespace EstateEmpire.Tests
{
    public class FurnitureTests
    {
        private static FloorGrid Room()
        {
            var g = new FloorGrid(20, 20);
            var walls = new[] { (2f, 2f, 6f, 2f), (6f, 2f, 6f, 6f), (6f, 6f, 2f, 6f), (2f, 6f, 2f, 2f) };
            foreach (var (x0, y0, x1, y1) in walls)
                new WallStroke(g, x0, y0, false).Extend(x1, y1);
            return g;
        }

        private static string WhyNot(FloorGrid g, FurnitureType type, int x, int y, int rotation = 0) =>
            FurnitureRules.WhyNot(g, RoomDetector.Detect(g), new Furniture(type, x, y, rotation)) ?? "ok";

        [Test]
        public void PlacementRules()
        {
            FloorGrid g = Room();
            Assert.That(WhyNot(g, FurnitureType.Bed, 3, 3), Is.EqualTo("ok"));
            Assert.That(WhyNot(g, FurnitureType.Bed, 3, 5), Is.EqualTo("A wall is in the way"));
            Assert.That(WhyNot(g, FurnitureType.Table, 10, 10), Is.EqualTo("Furniture must be inside a room"));

            g.AddFurniture(new Furniture(FurnitureType.Table, 3, 4, 0));
            Assert.That(WhyNot(g, FurnitureType.Bed, 3, 3), Is.EqualTo("Something is already there"));
        }

        [Test]
        public void DoorsStayClear()
        {
            FloorGrid g = Room();
            g.SetOpening(new Edge(true, 3, 2), Opening.Door);
            Assert.That(WhyNot(g, FurnitureType.Table, 3, 2), Is.EqualTo("That would block a door"));

            g.AddFurniture(new Furniture(FurnitureType.Table, 4, 2, 0));
            Assert.That(FurnitureRules.BlocksDoor(g, new Edge(true, 4, 2)), Is.EqualTo(true));
        }

        [Test]
        public void AWallThroughAnItemRemovesIt()
        {
            FloorGrid g = Room();
            g.AddFurniture(new Furniture(FurnitureType.Sofa, 3, 3, 0));
            g.SetVerticalWall(3, 3, true); // beside the sofa
            Assert.That(FurnitureRules.RemoveCrossed(g), Is.EqualTo(0));
            g.SetVerticalWall(4, 3, true); // through its middle
            Assert.That(FurnitureRules.RemoveCrossed(g), Is.EqualTo(1));
        }

        [Test]
        public void FurnitureSurvivesSaveAndLoad()
        {
            FloorGrid g = Room();
            g.AddFurniture(new Furniture(FurnitureType.Sofa, 3, 3, 1));
            FloorGrid loaded = FloorPlanFile.Read(FloorPlanFile.Write(g));
            Assert.That(loaded.Furniture.Count, Is.EqualTo(1));
            Assert.That(loaded.Furniture[0].Depth, Is.EqualTo(2));
        }
    }
}
