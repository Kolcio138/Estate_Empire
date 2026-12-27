using System.Linq;
using EstateEmpire.Core;
using NUnit.Framework;

namespace EstateEmpire.Tests
{
    public class RoomDetectorTests
    {
        // Walls around the rectangle from point (x0, y0) to point (x1, y1).
        private static void Outline(FloorGrid g, int x0, int y0, int x1, int y1)
        {
            for (int x = x0; x < x1; x++)
            {
                g.SetHorizontalWall(x, y0, true);
                g.SetHorizontalWall(x, y1, true);
            }
            for (int y = y0; y < y1; y++)
            {
                g.SetVerticalWall(x0, y, true);
                g.SetVerticalWall(x1, y, true);
            }
        }

        private static float[] Areas(FloorGrid g) =>
            RoomDetector.Detect(g).Rooms.Select(r => r.Area).OrderBy(a => a).ToArray();

        [Test]
        public void EmptyGridHasNoRooms()
        {
            Assert.That(Areas(new FloorGrid(20, 20)), Is.Empty);
        }

        [Test]
        public void ClosedOutlineIsOneRoom()
        {
            var g = new FloorGrid(20, 20);
            Outline(g, 2, 2, 6, 5);
            Assert.That(Areas(g), Is.EqualTo(new[] { 12f }));
        }

        [Test]
        public void DividingWallSplitsAndRemovingItMerges()
        {
            var g = new FloorGrid(20, 20);
            Outline(g, 2, 2, 6, 5);
            for (int y = 2; y < 5; y++) g.SetVerticalWall(3, y, true);
            Assert.That(Areas(g), Is.EqualTo(new[] { 3f, 9f }));

            for (int y = 2; y < 5; y++) g.SetVerticalWall(3, y, false);
            Assert.That(Areas(g), Is.EqualTo(new[] { 12f }));
        }

        [TestCase(Diagonal.Slash, Side.North, Side.South)]
        [TestCase(Diagonal.Backslash, Side.North, Side.South)]
        public void DiagonalPutsOneSquareInTwoRooms(Diagonal diagonal, Side first, Side second)
        {
            var g = new FloorGrid(20, 20);
            Outline(g, 2, 2, 3, 3);
            g.SetDiagonal(2, 2, diagonal);

            RoomMap map = RoomDetector.Detect(g);

            Assert.That(Areas(g), Is.EqualTo(new[] { 0.5f, 0.5f }));
            Assert.That(map.RoomIndexAt(2, 2, first), Is.Not.EqualTo(map.RoomIndexAt(2, 2, second)));
        }

        [Test]
        public void DiagonalWallAcrossARoomSplitsItInHalf()
        {
            var g = new FloorGrid(20, 20);
            Outline(g, 2, 2, 5, 5);
            for (int i = 0; i < 3; i++) g.SetDiagonal(2 + i, 2 + i, Diagonal.Slash);
            Assert.That(Areas(g), Is.EqualTo(new[] { 4.5f, 4.5f }));
        }

        [Test]
        public void FourDiagonalsFormADiamond()
        {
            var g = new FloorGrid(20, 20);
            g.SetDiagonal(2, 2, Diagonal.Backslash);
            g.SetDiagonal(3, 2, Diagonal.Slash);
            g.SetDiagonal(2, 3, Diagonal.Slash);
            g.SetDiagonal(3, 3, Diagonal.Backslash);
            Assert.That(Areas(g), Is.EqualTo(new[] { 2f }));
        }

        [Test]
        public void OutlineWithAGapIsNotARoom()
        {
            var g = new FloorGrid(20, 20);
            Outline(g, 2, 2, 6, 5);
            g.SetHorizontalWall(3, 2, false);
            Assert.That(Areas(g), Is.Empty);
        }

        [Test]
        public void GridBorderIsNotAWall()
        {
            var g = new FloorGrid(5, 5);
            for (int y = 0; y < 5; y++) g.SetVerticalWall(2, y, true);
            Assert.That(Areas(g), Is.Empty);
        }

        [Test]
        public void WallsOnTheGridBorderDoCount()
        {
            var g = new FloorGrid(20, 20);
            Outline(g, 0, 0, 20, 20);
            Assert.That(Areas(g), Is.EqualTo(new[] { 400f }));
        }

        [Test]
        public void LooseWallInsideARoomDoesNotSplitIt()
        {
            var g = new FloorGrid(20, 20);
            Outline(g, 2, 2, 6, 6);
            g.SetVerticalWall(4, 2, true);
            Assert.That(Areas(g), Is.EqualTo(new[] { 16f }));
        }

        [Test]
        public void RoomInsideARoomIsSubtractedFromTheOuterOne()
        {
            var g = new FloorGrid(20, 20);
            Outline(g, 2, 2, 8, 8);
            Outline(g, 4, 4, 6, 6);
            Assert.That(Areas(g), Is.EqualTo(new[] { 4f, 32f }));
        }
    }
}
