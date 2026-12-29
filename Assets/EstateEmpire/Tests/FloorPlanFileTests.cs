using System;
using EstateEmpire.Core;
using NUnit.Framework;

namespace EstateEmpire.Tests
{
    public class FloorPlanFileTests
    {
        [Test]
        public void EverythingSurvivesSaveAndLoad()
        {
            var g = new FloorGrid(20, 20);
            g.SetHorizontalWall(19, 20, true);
            g.SetVerticalWall(20, 19, true);
            g.SetOpening(new Edge(true, 19, 20), Opening.Window);
            g.SetOpening(new Edge(false, 20, 19), Opening.Door);
            g.SetDiagonal(3, 4, Diagonal.Backslash);
            g.SetDiagonalOpening(3, 4, Opening.Door);
            g.SetZone(5, 6, Side.West, Zone.Dining);

            FloorGrid loaded = FloorPlanFile.Read(FloorPlanFile.Write(g));

            Assert.That(loaded.GetOpening(new Edge(true, 19, 20)), Is.EqualTo(Opening.Window));
            Assert.That(loaded.GetOpening(new Edge(false, 20, 19)), Is.EqualTo(Opening.Door));
            Assert.That(loaded.GetDiagonal(3, 4), Is.EqualTo(Diagonal.Backslash));
            Assert.That(loaded.GetDiagonalOpening(3, 4), Is.EqualTo(Opening.Door));
            Assert.That(loaded.GetZone(5, 6, Side.West), Is.EqualTo(Zone.Dining));
            Assert.That(FloorPlanFile.Write(loaded), Is.EqualTo(FloorPlanFile.Write(g)));
        }

        [TestCase("")]
        [TestCase("hello\nworld")]
        [TestCase("EstateEmpire 99\nsize 20 20")]
        [TestCase("EstateEmpire 1\nsize 20 20\nh 99 0 None")]
        [TestCase("EstateEmpire 1\nsize 20 20\nh 1 1")]
        [TestCase("EstateEmpire 1\nsize 20 20\nd 1 1 7 None")]
        public void DamagedFilesAreRejected(string text)
        {
            bool rejected = false;
            try { FloorPlanFile.Read(text); }
            catch (FormatException) { rejected = true; }
            Assert.That(rejected, Is.EqualTo(true));
        }
    }
}
