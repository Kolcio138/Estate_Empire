using System.Linq;
using EstateEmpire.Core;
using NUnit.Framework;

namespace EstateEmpire.Tests
{
    public class ResearchTests
    {
        // A tenancy with this much money and reputation, as a save would give it.
        private static Tenancy With(int money, int reputation, params string[] lines) =>
            Tenancy.Load(new[] { "money 1 " + money, "reputation " + reputation }.Concat(lines));

        [Test]
        public void MoneyResearchIsPaidAtOnceAndNeedsWhatComesFirst()
        {
            Tenancy t = With(1000, 0);
            Assert.That(t.Research(Topic.Wardrobes), Is.EqualTo(false));
            Assert.That(t.Research(Topic.Bookshelves), Is.EqualTo(true));
            Assert.That(t.Research(Topic.Wardrobes), Is.EqualTo(true));
            Assert.That(t.Money, Is.EqualTo(200));
            Assert.That(t.Research(Topic.Soundproofing), Is.EqualTo(false));
        }

        [Test]
        public void ReputationIsReachedNotSpent()
        {
            Tenancy t = With(0, 12);
            Assert.That(t.Research(Topic.DesignStudio), Is.EqualTo(false));
            Assert.That(t.Research(Topic.Professionals), Is.EqualTo(true));
            Assert.That(t.Reputation, Is.EqualTo(12));
        }

        [Test]
        public void StudioResearchNeedsALetStudioAndTakesDays()
        {
            Tenancy without = With(0, 0, "research DesignStudio");
            Assert.That(without.Research(Topic.Marketing), Is.EqualTo(false));

            Tenancy t = With(0, 0, "research DesignStudio", "tenant 2 Kreska 800 0 80 0 0");
            Assert.That(t.Research(Topic.Marketing), Is.EqualTo(true));
            Assert.That(t.Has(Topic.Marketing), Is.EqualTo(false));
            for (int day = 0; day < 10; day++) t.NextDay(_ => 80, out _, out _);
            Assert.That(t.Has(Topic.Marketing), Is.EqualTo(true));
            Assert.That(t.Studying == null, Is.EqualTo(true));
        }

        [Test]
        public void StudyWaitsWhileNoStudioIsLet()
        {
            Tenancy t = With(0, 0, "research DesignStudio", "studying Marketing 3");
            for (int day = 0; day < 5; day++) t.NextDay(_ => 80, out _, out _);
            Assert.That(t.DaysLeft, Is.EqualTo(3));
        }

        [Test]
        public void HappyMonthsEarnReputationAndUnhappyTenantsCostIt()
        {
            Tenancy happy = With(0, 3, "tenant 2 Kuba 600 0 80 0 0");
            for (int day = 0; day < 7; day++) happy.NextDay(_ => 80, out _, out _);
            Assert.That(happy.Reputation, Is.EqualTo(4));
            happy.Evict(2);
            Assert.That(happy.Reputation, Is.EqualTo(2));

            Tenancy sad = With(0, 10, "tenant 2 Kuba 600 0 10 0 0");
            for (int day = 0; day < 6 && sad.IsOccupied(2); day++) sad.NextDay(_ => 0, out _, out _);
            Assert.That(sad.IsOccupied(2), Is.EqualTo(false));
            Assert.That(sad.Reputation, Is.EqualTo(10 - Tenancy.LeftUnhappy));
        }

        [Test]
        public void ResearchIsSaved()
        {
            Tenancy t = With(5, 7, "research Soundproofing", "studying ComfortDesign 4");
            Tenancy loaded = Tenancy.Load(t.SaveLines().ToList());
            Assert.That(loaded.Reputation, Is.EqualTo(7));
            Assert.That(loaded.Has(Topic.Soundproofing), Is.EqualTo(true));
            Assert.That(loaded.DaysLeft, Is.EqualTo(4));
        }

        [Test]
        public void NewKindsOfTenantWaitForResearch()
        {
            FloorGrid g = Career.Building();
            Assert.That(With(0, 0).Applicants(g, 4).Any(p => p.Needs != null), Is.EqualTo(false));
            Tenancy t = With(0, 0, "research Professionals");
            Assert.That(t.Applicants(g, 9).Any(p => p.Needs == Topic.Professionals), Is.EqualTo(true));
        }

        [Test]
        public void SoundproofingIsSavedCostsMoneyAndFallsWithTheWall()
        {
            var before = new FloorGrid(5, 5);
            before.SetVerticalWall(2, 2, true);
            FloorGrid after = FloorPlanFile.Read(FloorPlanFile.Write(before));
            var wall = new Edge(false, 2, 2);
            after.SetSoundproof(wall, true);
            Assert.That(Costs.OfChange(before, after), Is.EqualTo(Costs.Soundproof));
            Assert.That(FloorPlanFile.Read(FloorPlanFile.Write(after)).IsSoundproof(wall), Is.EqualTo(true));
            after.SetVerticalWall(2, 2, false);
            after.SetVerticalWall(2, 2, true);
            Assert.That(after.IsSoundproof(wall), Is.EqualTo(false));
        }

        [Test]
        public void YourSideOfASharedWallCanBeSoundproofed()
        {
            FloorGrid before = Career.Building(), after = Career.Building();
            Edge shared = Enumerable.Range(0, 35).SelectMany(x => Enumerable.Range(0, 34)
                    .Select(y => new Edge(false, x, y)))
                .First(e => e.X > 0 && before.HasWall(e)
                    && before.GetUnit(e.X, e.Y, Side.West) == 4 && before.GetUnit(e.X - 1, e.Y, Side.East) > 0
                    && before.GetUnit(e.X - 1, e.Y, Side.East) != 4);
            after.SetSoundproof(shared, true);
            Assert.That(Career.OnlyOwnChanged(before, after, new[] { 4 }), Is.EqualTo(true));
            Assert.That(Career.OnlyOwnChanged(before, after, new int[0]), Is.EqualTo(false));
        }

        [Test]
        public void AStudioNeedsItsOwnRoomNotAHome()
        {
            FloorGrid g = Career.Building();
            var problems = Apartments.Problems(g, RoomDetector.Detect(g), 4, false, true);
            Assert.That(problems.Contains("Needs a studio room"), Is.EqualTo(true));
            Assert.That(problems.Contains("Needs a bedroom"), Is.EqualTo(false));
        }

        [Test]
        public void CheaperBuildingLowersWallPrices()
        {
            var empty = new FloorGrid(5, 5);
            var walled = new FloorGrid(5, 5);
            walled.SetVerticalWall(2, 2, true);
            Assert.That(Costs.OfChange(empty, walled, Tenancy.BuildingDiscount), Is.EqualTo(15));
        }
    }
}
