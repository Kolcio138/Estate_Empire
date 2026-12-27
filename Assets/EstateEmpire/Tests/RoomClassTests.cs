using System.Linq;
using EstateEmpire.Core;
using NUnit.Framework;

namespace EstateEmpire.Tests
{
    public class RoomClassTests
    {
        private static FloorGrid Bedroom()
        {
            var g = new FloorGrid(20, 20);
            var walls = new[] { (2f, 2f, 6f, 2f), (6f, 2f, 6f, 4f), (6f, 4f, 2f, 4f), (2f, 4f, 2f, 2f) };
            foreach (var (x0, y0, x1, y1) in walls)
                new WallStroke(g, x0, y0, false).Extend(x1, y1);
            g.Classes.Set(RoomDetector.Detect(g), 0, RoomClass.Bedroom);
            return g;
        }

        private static RoomClass First(FloorGrid g) => g.Classes.Get(RoomDetector.Detect(g), 0);

        [Test]
        public void ADoorDoesNotChangeTheClass()
        {
            FloorGrid g = Bedroom();
            g.SetOpening(new Edge(true, 3, 2), Opening.Door);
            g.Classes.Prune(RoomDetector.Detect(g));
            Assert.That(First(g), Is.EqualTo(RoomClass.Bedroom));
        }

        [Test]
        public void SplittingAndMergingLosesTheClass()
        {
            FloorGrid g = Bedroom();
            for (int y = 2; y < 4; y++) g.SetVerticalWall(4, y, true);
            g.Classes.Prune(RoomDetector.Detect(g));
            Assert.That(First(g), Is.EqualTo(RoomClass.None));

            for (int y = 2; y < 4; y++) g.SetVerticalWall(4, y, false);
            Assert.That(First(g), Is.EqualTo(RoomClass.None));
        }

        [Test]
        public void AnUnfinishedEditDoesNotLoseTheClass()
        {
            FloorGrid g = Bedroom();
            var stroke = new WallStroke(g, 4f, 2f, false);
            stroke.Extend(4f, 4f);
            Assert.That(First(g), Is.EqualTo(RoomClass.None));
            stroke.Cancel();
            Assert.That(First(g), Is.EqualTo(RoomClass.Bedroom));
        }

        [Test]
        public void ClassSurvivesSaveAndLoad()
        {
            FloorGrid loaded = FloorPlanFile.Read(FloorPlanFile.Write(Bedroom()));
            Assert.That(First(loaded), Is.EqualTo(RoomClass.Bedroom));
            Assert.That(loaded.Classes.Entries.Count(), Is.EqualTo(1));
        }

        [Test]
        public void VersionOneSavesStillLoad()
        {
            FloorGrid loaded = FloorPlanFile.Read("EstateEmpire 1\nsize 20 20\nh 1 1 None\n");
            Assert.That(loaded.HasWall(new Edge(true, 1, 1)), Is.EqualTo(true));
        }
    }
}
