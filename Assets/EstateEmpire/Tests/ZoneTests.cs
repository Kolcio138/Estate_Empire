using EstateEmpire.Core;
using NUnit.Framework;

namespace EstateEmpire.Tests
{
    public class ZoneTests
    {
        private static FloorGrid TwoRooms()
        {
            var g = new FloorGrid(4, 2);
            for (int x = 0; x < 4; x++)
            {
                g.SetHorizontalWall(x, 0, true);
                g.SetHorizontalWall(x, 2, true);
            }
            for (int y = 0; y < 2; y++)
            {
                g.SetVerticalWall(0, y, true);
                g.SetVerticalWall(2, y, true);
                g.SetVerticalWall(4, y, true);
            }
            return g;
        }

        [Test]
        public void ZoneStaysInTheRoomWhereTheDragStarted()
        {
            FloorGrid g = TwoRooms();
            var stroke = new ZoneStroke(g, RoomDetector.Detect(g), 0.5f, 0.5f, Zone.Kitchen);
            stroke.Extend(3.5f, 1.5f);
            Assert.That(g.GetZone(1, 1, Side.North), Is.EqualTo(Zone.Kitchen));
            Assert.That(g.GetZone(2, 1, Side.North), Is.EqualTo(Zone.None));
        }

        [Test]
        public void NoZoneOutsideARoom()
        {
            var g = new FloorGrid(4, 4);
            new ZoneStroke(g, RoomDetector.Detect(g), 1.5f, 1.5f, Zone.Dining);
            Assert.That(g.GetZone(1, 1, Side.North), Is.EqualTo(Zone.None));
        }

        [Test]
        public void DraggingBackShrinksAndCancelRestores()
        {
            FloorGrid g = TwoRooms();
            var stroke = new ZoneStroke(g, RoomDetector.Detect(g), 0.5f, 0.5f, Zone.Living);
            stroke.Extend(1.5f, 1.5f);
            stroke.Extend(0.5f, 0.5f);
            Assert.That(g.GetZone(1, 1, Side.North), Is.EqualTo(Zone.None));
            stroke.Cancel();
            Assert.That(g.GetZone(0, 0, Side.North), Is.EqualTo(Zone.None));
        }
    }
}
