using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using EstateEmpire.Core;

namespace EstateEmpire.Tests
{
    public class TelevisionTests
    {
        private static FloorGrid Flat()
        {
            var g = new FloorGrid(12, 12);
            for (int x = 0; x < 6; x++)
                for (int y = 0; y < 6; y++)
                    for (int s = 0; s < 4; s++) g.SetUnit(x, y, (Side)s, 1);
            g.AddFurniture(new Furniture(FurnitureType.TV, 2, 5, 0)); // faces south
            return g;
        }

        private static Furniture Tv(FloorGrid g) => g.Furniture.First(f => f.Type == FurnitureType.TV);

        [Test]
        public void AreaIsThreeByThreeAndStopsAtWalls()
        {
            var g = Flat();
            Assert.That(Television.ViewArea(g, Tv(g)).Count, Is.EqualTo(9));
            for (int x = 0; x < 6; x++) g.SetHorizontalWall(x, 4, true); // between rows 3 and 4
            Assert.That(Television.ViewArea(g, Tv(g)).Count, Is.EqualTo(3));
        }

        [Test]
        public void ASeatInFrontIsNeededAndTurnsToFaceIt()
        {
            var g = Flat();
            Assert.That(Television.Watching(g, 1, out _, out _), Is.EqualTo(false));
            int facing = Television.SeatRotation(g, FurnitureType.Sofa, 2, 3, 1);
            Assert.That(facing, Is.EqualTo(2));
            g.AddFurniture(new Furniture(FurnitureType.Sofa, 2, 3, facing));
            Assert.That(Television.Watching(g, 1, out _, out _), Is.EqualTo(true));
            Assert.That(Television.SeatRotation(g, FurnitureType.Chair, 5, 0, 1), Is.EqualTo(1));
        }

        [Test]
        public void TheTvIsHeardButTheSofaIsNot()
        {
            var g = Flat();
            g.AddFurniture(new Furniture(FurnitureType.Sofa, 2, 3, 2));
            var floors = new[] { g };
            var who = Noise.Living(1, Person.Find("Zofia"), 1); // sleeps from 23:00
            var on = Noise.SourcesOf(floors, who, 21);
            Assert.That(on.Single().Y, Is.EqualTo(5)); // at the TV
            g.RemoveFurniture(Tv(g));
            Assert.That(Noise.SourcesOf(floors, who, 21).Count, Is.EqualTo(0));
        }

        [Test]
        public void TvBesideASeatIsForSaleNotATenantsThing()
        {
            Assert.That(Furniture.IsTenants(FurnitureType.TV), Is.EqualTo(false));
            Assert.That(Furniture.IsTenants(FurnitureType.Plants), Is.EqualTo(true));
        }
    }

    public class VisitTests
    {
        private static List<(int, Routine)> Both(int a, int b) => new List<(int, Routine)>
        {
            (a, Routine.Of(Lifestyle.Unemployed, a, 1)), (b, Routine.Of(Lifestyle.Unemployed, b, 1))
        };

        [Test]
        public void NeighboursVisitSomeDaysAndCanWalkThere()
        {
            var floors = Career.AllFloors();
            var days = Enumerable.Range(1, 40).Select(d => Visits.Plan(floors, Both(2, 3), d)).ToList();
            Assert.That(days.Any(v => v.Count == 1), Is.EqualTo(true));
            Assert.That(days.Any(v => v.Count == 0), Is.EqualTo(true));

            Visit visit = days.First(v => v.Count == 1)[0];
            FloorGrid g = floors[0];
            Furniture own = g.Furniture.First(f => g.GetUnit(f.X, f.Y, Side.North) == visit.Guest);
            Furniture seat = Visits.Seat(g, visit.Host);
            var from = new Spot(own.X, own.Y, Side.North);
            var to = new Spot(seat.X, seat.Y, Side.North);
            Assert.That(Walking.Path(g, visit.Guest, s => s.Equals(from), to) == null, Is.EqualTo(true));
            Assert.That(Walking.Path(g, visit.Guest, s => s.Equals(from), to, visit.Host) != null,
                Is.EqualTo(true));
        }

        [Test]
        public void SleepersAndAbsenteesStayIn()
        {
            var floors = Career.AllFloors();
            var people = new List<(int, Routine)>
            {
                (2, Routine.Of(Lifestyle.Nighter, 2, 1)), (3, Routine.Of(Lifestyle.Normal, 3, 1))
            };
            foreach (Visit v in Enumerable.Range(1, 40).SelectMany(d => Visits.Plan(floors, people, d)))
                for (int h = v.Start; h < v.Start + Visits.Hours; h++)
                    foreach (var (_, r) in people)
                        Assert.That(r.IsAway(h + 0.5f) || Noise.Asleep(r, h), Is.EqualTo(false));
        }
    }
}
