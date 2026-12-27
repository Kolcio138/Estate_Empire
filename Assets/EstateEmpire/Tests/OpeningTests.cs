using EstateEmpire.Core;
using NUnit.Framework;

namespace EstateEmpire.Tests
{
    public class OpeningTests
    {
        [TestCase(Opening.Door)]
        [TestCase(Opening.Window)]
        public void OpeningStillSeparatesRooms(Opening opening)
        {
            var g = new FloorGrid(2, 1);
            for (int x = 0; x < 2; x++)
            {
                g.SetHorizontalWall(x, 0, true);
                g.SetHorizontalWall(x, 1, true);
            }
            for (int x = 0; x <= 2; x++) g.SetVerticalWall(x, 0, true);
            g.SetOpening(new Edge(false, 1, 0), opening);
            Assert.That(RoomDetector.Detect(g).Rooms.Count, Is.EqualTo(2));
        }

        [Test]
        public void NoOpeningWithoutAWall()
        {
            var g = new FloorGrid(5, 5);
            var e = new Edge(true, 1, 1);
            Assert.That(g.SetOpening(e, Opening.Door), Is.EqualTo(false));
            Assert.That(g.GetOpening(e), Is.EqualTo(Opening.None));
        }

        [Test]
        public void CancellingAnEraseBringsTheDoorBack()
        {
            var g = new FloorGrid(5, 5);
            var e = new Edge(true, 1, 1);
            g.SetHorizontalWall(1, 1, true);
            g.SetOpening(e, Opening.Door);
            var stroke = new WallStroke(g, 1.5f, 1.05f, true);
            Assert.That(g.GetOpening(e), Is.EqualTo(Opening.None));
            stroke.Cancel();
            Assert.That(g.GetOpening(e), Is.EqualTo(Opening.Door));
        }

        [Test]
        public void DiagonalWallCanHaveADoorAndCancelRestoresIt()
        {
            var g = new FloorGrid(5, 5);
            Assert.That(g.SetDiagonalOpening(1, 1, Opening.Door), Is.EqualTo(false));
            g.SetDiagonal(1, 1, Diagonal.Slash);
            g.SetDiagonalOpening(1, 1, Opening.Door);
            var stroke = new WallStroke(g, 1.5f, 1.5f, true);
            Assert.That(g.GetDiagonalOpening(1, 1), Is.EqualTo(Opening.None));
            stroke.Cancel();
            Assert.That(g.GetDiagonalOpening(1, 1), Is.EqualTo(Opening.Door));
        }

        [Test]
        public void PickerChoosesBetweenDiagonalAndStraightWall()
        {
            var g = new FloorGrid(5, 5);
            g.SetDiagonal(1, 1, Diagonal.Slash);
            g.SetHorizontalWall(1, 1, true);
            Assert.That(EdgePicker.PrefersDiagonal(g, 1.5f, 1.5f), Is.EqualTo(true));
            Assert.That(EdgePicker.PrefersDiagonal(g, 1.5f, 1.05f), Is.EqualTo(false));
        }
    }
}
