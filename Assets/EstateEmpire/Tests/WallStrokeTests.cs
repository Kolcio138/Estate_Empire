using EstateEmpire.Core;
using NUnit.Framework;

namespace EstateEmpire.Tests
{
    public class WallStrokeTests
    {
        [Test]
        public void DragDirectionDecidesNotTheEdgeThatWasClicked()
        {
            var g = new FloorGrid(20, 20);
            var stroke = new WallStroke(g, 3.2f, 3.05f, false); // near a horizontal edge
            stroke.Extend(3.1f, 6f);                            // but dragged upwards
            Assert.That(g.HasVerticalWall(3, 3), Is.EqualTo(true));
            Assert.That(g.HasVerticalWall(3, 5), Is.EqualTo(true));
            Assert.That(g.HasHorizontalWall(3, 3), Is.EqualTo(false));

            stroke.Extend(6f, 3f);                              // then changed to the right
            Assert.That(g.HasHorizontalWall(5, 3), Is.EqualTo(true));
            Assert.That(g.HasVerticalWall(3, 3), Is.EqualTo(false));
        }

        [TestCase(7f, 7f, 6, 6, Diagonal.Slash)]
        [TestCase(1f, 1f, 2, 2, Diagonal.Slash)]
        [TestCase(1f, 7f, 2, 5, Diagonal.Backslash)]
        [TestCase(7f, 1f, 6, 1, Diagonal.Backslash)]
        public void DiagonalDragGivesDiagonals(float px, float py, int x, int y, Diagonal expected)
        {
            var g = new FloorGrid(20, 20);
            var stroke = new WallStroke(g, 4f, 4f, false);
            stroke.Extend(px, py);
            Assert.That(g.GetDiagonal(x, y), Is.EqualTo(expected));
        }

        [Test]
        public void EraseRemovesAndCancelRestores()
        {
            var g = new FloorGrid(20, 20);
            g.SetVerticalWall(2, 2, true);
            var stroke = new WallStroke(g, 2.05f, 2.5f, true);
            Assert.That(g.HasVerticalWall(2, 2), Is.EqualTo(false));
            stroke.Cancel();
            Assert.That(g.HasVerticalWall(2, 2), Is.EqualTo(true));
        }

        [Test]
        public void ClickInTheMiddlePlacesThenFlipsADiagonal()
        {
            var g = new FloorGrid(20, 20);
            new WallStroke(g, 4.5f, 4.5f, false);
            Assert.That(g.GetDiagonal(4, 4), Is.EqualTo(Diagonal.Slash));
            new WallStroke(g, 4.5f, 4.5f, false);
            Assert.That(g.GetDiagonal(4, 4), Is.EqualTo(Diagonal.Backslash));
        }

        [Test]
        public void DragStopsAtTheGridBorder()
        {
            var g = new FloorGrid(5, 5);
            var stroke = new WallStroke(g, 3f, 3f, false);
            stroke.Extend(30f, 3f);
            Assert.That(g.HasHorizontalWall(4, 3), Is.EqualTo(true));
        }

        [TestCase(2.5f, 6f, 2)]   // dragged right from the middle of a piece
        [TestCase(2.5f, 0f, 2)]   // dragged left from the middle of a piece
        [TestCase(2.8f, 6f, 3)]   // pressed next to a corner: starts at that corner
        public void DragIncludesThePressedPiece(float startX, float endX, int firstPiece)
        {
            var g = new FloorGrid(20, 20);
            var stroke = new WallStroke(g, startX, 3f, false);
            stroke.Extend(endX, 3f);
            Assert.That(g.HasHorizontalWall(firstPiece, 3), Is.EqualTo(true));
        }

        [Test]
        public void NothingDisappearsWhenADragBegins()
        {
            var g = new FloorGrid(20, 20);
            var stroke = new WallStroke(g, 2.1f, 3f, false);
            stroke.Extend(2.55f, 3f);
            Assert.That(g.HasHorizontalWall(2, 3), Is.EqualTo(true));
        }
    }
}
