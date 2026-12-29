using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using EstateEmpire.Core;

namespace EstateEmpire.Tests
{
    public class NoiseTests
    {
        private static FloorGrid[] Empty(int floors) =>
            Enumerable.Range(0, floors).Select(_ => new FloorGrid(20, 20)).ToArray();

        private static int[][,] From(FloorGrid[] floors, int level) =>
            Noise.Spread(floors, new[] { new NoiseSource(0, 5, 5, level, 1) });

        [Test]
        public void FallsByOnePerTile()
        {
            var map = From(Empty(1), 16);
            Assert.That(map[0][5, 5], Is.EqualTo(16));
            Assert.That(map[0][8, 5], Is.EqualTo(13));
        }

        [Test]
        public void WallsDoorsAndFloorsTakeMore()
        {
            var floors = Empty(2);
            for (int y = 0; y < 20; y++) floors[0].SetVerticalWall(6, y, true);
            Assert.That(From(floors, 16)[0][6, 5], Is.EqualTo(11));
            floors[0].SetOpening(new Edge(false, 6, 5), Opening.Door);
            Assert.That(From(floors, 16)[0][6, 5], Is.EqualTo(13));
            Assert.That(From(floors, 16)[1][5, 5], Is.EqualTo(10));
        }

        // Two apartments side by side with a wall between: beds against it.
        private static FloorGrid[] Pair(int bedX)
        {
            var floors = Empty(1);
            var g = floors[0];
            for (int y = 0; y < 10; y++) g.SetVerticalWall(5, y, true);
            for (int x = 0; x < 10; x++)
                for (int y = 0; y < 10; y++)
                    for (int s = 0; s < 4; s++) g.SetUnit(x, y, (Side)s, x < 5 ? 1 : 2);
            g.AddFurniture(new Furniture(FurnitureType.Sofa, 3, 0, 0));
            g.AddFurniture(new Furniture(FurnitureType.Shower, 4, 2, 0));
            g.AddFurniture(new Furniture(FurnitureType.Bed, bedX, 0, 0));
            return floors;
        }

        private static int Lost(FloorGrid[] floors, string noisy, string sleeper) =>
            Noise.Evaluate(floors, new List<Resident>
            {
                Noise.Living(1, Person.Find(noisy), 1),
                Noise.Living(2, Person.Find(sleeper), 1)
            })[2].Hours;

        [Test]
        public void EverydayNoiseIsAccepted()
        {
            foreach (string sleeper in new[] { "Marta", "Zofia", "Kuba" })
                Assert.That(Lost(Pair(5), "Ola", sleeper), Is.EqualTo(0));
        }

        [Test]
        public void ALoudNeighbourDisturbsAndDistanceHelps()
        {
            // Wojtek drums 05:00 to 07:00; Zofia sleeps until 07:00.
            Assert.That(Lost(Pair(5), "Wojtek", "Zofia"), Is.EqualTo(2));
            Assert.That(Lost(Pair(9), "Wojtek", "Zofia"), Is.EqualTo(2)); // 16 carries 4 tiles further
            var far = Pair(9);
            for (int y = 0; y < 10; y++) far[0].SetVerticalWall(7, y, true);
            for (int y = 0; y < 10; y++) far[0].SetVerticalWall(8, y, true);
            for (int y = 0; y < 10; y++) far[0].SetVerticalWall(9, y, true);
            Assert.That(Lost(far, "Wojtek", "Zofia"), Is.EqualTo(0)); // three more walls
        }

        [Test]
        public void SleepersAreSilentAndSoAreTheAbsent()
        {
            var floors = Pair(5);
            var who = Noise.Living(1, Person.Find("Wojtek"), 1);
            Assert.That(Noise.SourcesOf(floors, who, 10).Count, Is.EqualTo(0)); // asleep
            Assert.That(Noise.SourcesOf(floors, who, 23).Count, Is.EqualTo(0)); // at work
            Assert.That(Noise.SourcesOf(floors, who, 5).Any(s => s.Level == Noise.Loud), Is.EqualTo(true));
        }
    }
}
