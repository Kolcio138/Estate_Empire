using EstateEmpire.Core;
using NUnit.Framework;

namespace EstateEmpire.Tests
{
    public class EdgePickerTests
    {
        [TestCase(2.5f, 3.1f, true, 2, 3)]
        [TestCase(2.5f, 3.9f, true, 2, 4)]
        [TestCase(2.1f, 3.5f, false, 2, 3)]
        [TestCase(2.9f, 3.5f, false, 3, 3)]
        [TestCase(20.2f, 5.5f, false, 20, 5)]
        [TestCase(5.5f, -0.2f, true, 5, 0)]
        public void PicksNearestEdge(float px, float py, bool horizontal, int x, int y)
        {
            Edge e = EdgePicker.Nearest(new FloorGrid(20, 20), px, py);
            Assert.That(e.Horizontal, Is.EqualTo(horizontal));
            Assert.That(e.X, Is.EqualTo(x));
            Assert.That(e.Y, Is.EqualTo(y));
        }
    }
}
