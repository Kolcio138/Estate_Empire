using EstateEmpire.Core;
using NUnit.Framework;

namespace EstateEmpire.Tests
{
    public class WalkingTests
    {
        private static FloorGrid Box()
        {
            var g = new FloorGrid(5, 5);
            for (int i = 1; i < 4; i++)
            {
                g.SetHorizontalWall(i, 1, true);
                g.SetHorizontalWall(i, 4, true);
                g.SetVerticalWall(1, i, true);
                g.SetVerticalWall(4, i, true);
            }
            return g;
        }

        private static bool Corner(Spot s) => s.X == 0 && s.Y == 0;

        [Test]
        public void WallsBlockAndADoorLetsYouIn()
        {
            FloorGrid g = Box();
            var goal = new Spot(2, 2, Side.North);
            Assert.That(Walking.Path(g, 1, Corner, goal), Is.Null);

            g.SetOpening(new Edge(true, 2, 1), Opening.Door);
            Assert.That(Walking.Path(g, 1, Corner, goal), Is.Not.Null);
        }

        [Test]
        public void DiagonalsBlockWithoutADoor()
        {
            var g = new FloorGrid(1, 1);
            g.SetDiagonal(0, 0, Diagonal.Slash);
            var goal = new Spot(0, 0, Side.North);
            Assert.That(Walking.Path(g, 1, s => s.Side == Side.West, goal), Is.Not.Null);
            Assert.That(Walking.Path(g, 1, s => s.Side == Side.South, goal), Is.Null);
        }
    }
}
