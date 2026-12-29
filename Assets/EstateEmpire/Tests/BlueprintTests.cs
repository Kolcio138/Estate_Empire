using System.Linq;
using EstateEmpire.Core;
using NUnit.Framework;

namespace EstateEmpire.Tests
{
    public class BlueprintTests
    {
        // Apartment 1 of the career floor, furnished, with its outer walls.
        private static FloorGrid Flat(out int x0, out int y0, out int w, out int h)
        {
            FloorGrid g = Career.Building();
            var squares = (from x in Enumerable.Range(0, g.Width)
                           from y in Enumerable.Range(0, g.Height)
                           where g.GetUnit(x, y, Side.North) == 1
                           select (x, y)).ToList();
            x0 = squares.Min(s => s.x);
            y0 = squares.Min(s => s.y);
            w = squares.Max(s => s.x) - x0 + 1;
            h = squares.Max(s => s.y) - y0 + 1;
            return Blueprints.Capture(g, x0, y0, w, h);
        }

        private static string Text(FloorGrid g) =>
            string.Join("\n", FloorPlanFile.Write(g).Split('\n').OrderBy(l => l));

        private static int Classed(FloorGrid g) => g.Classes.Entries.Count();

        [Test]
        public void ACopyKeepsWallsFurnitureAndRoomTypes()
        {
            FloorGrid bp = Flat(out _, out _, out _, out _);
            Assert.That(bp.Furniture.Count, Is.EqualTo(7));
            Assert.That(Classed(bp) > 0, Is.EqualTo(true));
        }

        [Test]
        public void FourTurnsAndTwoMirrorsChangeNothing()
        {
            FloorGrid bp = Flat(out _, out _, out _, out _);
            FloorGrid turned = Blueprints.Turn(Blueprints.Turn(Blueprints.Turn(Blueprints.Turn(bp))));
            Assert.That(Text(turned), Is.EqualTo(Text(bp)));
            Assert.That(Text(Blueprints.Mirror(Blueprints.Mirror(bp))), Is.EqualTo(Text(bp)));
        }

        [Test]
        public void TurnedAndMirroredCopiesBuildWithEverythingFitting()
        {
            FloorGrid bp = Flat(out _, out _, out _, out _);
            FloorGrid turned = bp;
            for (int turn = 0; turn < 4; turn++)
            {
                foreach (FloorGrid version in new[] { turned, Blueprints.Mirror(turned) })
                {
                    var empty = new FloorGrid(35, 35);
                    Assert.That(Blueprints.Stamp(empty, version, 3, 4), Is.EqualTo(0));
                    Assert.That(empty.Furniture.Count, Is.EqualTo(bp.Furniture.Count));
                    Assert.That(Classed(empty), Is.EqualTo(Classed(bp)));
                }
                turned = Blueprints.Turn(turned);
            }
        }

        [Test]
        public void ItCanRebuildAnEmptiedApartmentWithoutTouchingTheNeighbours()
        {
            FloorGrid bp = Flat(out int x0, out int y0, out _, out _);
            FloorGrid before = Career.Building(), after = Career.Building();
            Career.MoveOut(before, 1);
            Career.MoveOut(after, 1);
            Assert.That(Blueprints.Stamp(after, bp, x0, y0), Is.EqualTo(0));
            Assert.That(Career.OnlyOwnChanged(before, after, new[] { 1 }), Is.EqualTo(true));
            RoomMap map = RoomDetector.Detect(after);
            Assert.That(Apartments.Problems(after, map, 1), Is.Empty);
        }

        [Test]
        public void BlueprintsSurviveSaving()
        {
            FloorGrid bp = Flat(out _, out _, out _, out _);
            var list = Blueprints.Read(Blueprints.Write(new[] { bp, Blueprints.Turn(bp) }));
            Assert.That(list.Count, Is.EqualTo(2));
            Assert.That(Text(list[0]), Is.EqualTo(Text(bp)));
        }
    }
}
