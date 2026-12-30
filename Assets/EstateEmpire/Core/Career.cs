using System;
using System.Collections.Generic;
using System.Linq;

namespace EstateEmpire.Core
{
    /// <summary>The starting building and what an owner may change. Numbers are provisional.</summary>
    public static class Career
    {
        public const int StartMoney = 1500;
        public const int PricePerSquareMetre = 100;
        public const int FirstApartment = 4; // inner left, bottom

        public const int Floors = 3;
        public const int ApartmentsPerFloor = 10;

        /// <summary>0 is the ground floor. Apartments 1 to 10 are there, 11 to 20 above, and so on.</summary>
        public static int FloorOf(int apartment) => (apartment - 1) / ApartmentsPerFloor;

        // The same two places on every floor.
        private static readonly (int x, int y)[] StairSquares = { (3, 17), (31, 17) };

        /// <summary>What it costs to buy an apartment.</summary>
        public static int Price(FloorGrid g, int id) =>
            (int)Math.Round(Happiness.Area(g, id) * PricePerSquareMetre);

        /// <summary>The whole building, ground floor first.</summary>
        public static FloorGrid[] AllFloors() =>
            Enumerable.Range(0, Floors).Select(Floor).ToArray();

        /// <summary>One floor of the building as the game starts.</summary>
        public static FloorGrid Floor(int level) => level == 0 ? Building() : Upper(level);

        // The same rooms as below, with no front doors and every apartment lived in.
        private static FloorGrid Upper(int level)
        {
            FloorGrid plan = FloorPlanFile.Read(CareerFloor.Plan);
            string text = string.Join("\n", FloorPlanFile.Write(plan).Split('\n').Select(line =>
            {
                string[] p = line.Split(' ');
                if (p[0] != "u") return line;
                p[4] = (int.Parse(p[4]) + level * ApartmentsPerFloor).ToString();
                return string.Join(" ", p);
            }));
            FloorGrid g = FloorPlanFile.Read(text);
            g.Stairs.AddRange(StairSquares);
            FurnishNeighbours(g);
            Furnish(g, InnerLayout, false, false); // the place the player starts in downstairs
            return g;
        }

        /// <summary>The ground floor. Your apartment is full of junk; the others are lived in.</summary>
        public static FloorGrid Building()
        {
            FloorGrid g = FloorPlanFile.Read(CareerFloor.Plan);
            g.Stairs.AddRange(StairSquares);

            // One front door at each end of the corridor.
            g.SetOpening(new Edge(false, 2, 16), Opening.Door);
            g.SetOpening(new Edge(false, 33, 16), Opening.Door);

            foreach (var (x, y) in new[] { (12, 10), (13, 11), (8, 10), (9, 12), (8, 13), (11, 14), (13, 13) })
                g.AddFurniture(new Furniture(FurnitureType.Junk, x, y, (x + y) % 4));

            FurnishNeighbours(g);
            return g;
        }

        // The floor is symmetrical, so three layouts furnish all neighbours.
        private static void FurnishNeighbours(FloorGrid g)
        {
            Furnish(g, FarLayout, false, false);  // apartment 1
            Furnish(g, FarLayout, false, true);   // 2
            Furnish(g, FarLayout, true, false);   // 6
            Furnish(g, FarLayout, true, true);    // 7
            Furnish(g, InnerLayout, false, true); // 3
            Furnish(g, InnerLayout, true, false); // 5
            Furnish(g, InnerLayout, true, true);  // 8
            Furnish(g, CentreLayout, false, false); // 9
            Furnish(g, CentreLayout, false, true);  // 10
        }

        // Toilet, shower, bed, stove, fridge, table and sofa for the lower left apartment of each size.
        private static readonly (int x, int y)[] FarLayout =
            { (2, 10), (2, 12), (7, 10), (2, 13), (2, 14), (4, 13), (6, 14) };
        private static readonly (int x, int y)[] InnerLayout =
            { (13, 10), (13, 11), (8, 10), (8, 13), (8, 14), (11, 14), (8, 15) };
        private static readonly (int x, int y)[] CentreLayout =
            { (14, 7), (14, 8), (20, 7), (14, 10), (14, 11), (17, 11), (19, 12) };

        private static readonly FurnitureType[] Belongings =
        {
            FurnitureType.Toilet, FurnitureType.Shower, FurnitureType.Bed, FurnitureType.Stove,
            FurnitureType.Fridge, FurnitureType.Table, FurnitureType.Sofa
        };

        // Mirrored left to right about x = 17.5, and top to bottom about y = 17.
        private static void Furnish(FloorGrid g, (int x, int y)[] layout, bool right, bool top)
        {
            for (int i = 0; i < Belongings.Length; i++)
            {
                var item = new Furniture(Belongings[i], layout[i].x, layout[i].y, 0);
                g.AddFurniture(new Furniture(item.Type,
                    right ? 35 - item.X - item.Width : item.X,
                    top ? 34 - item.Y - item.Depth : item.Y, 0));
            }
        }

        // The common corner: the central hall, furnished by the player once it is bought.
        public const int CornerPrice = 400;
        public const int CornerNeedsApartments = 2; // stands in for the other owners agreeing

        /// <summary>True for a whole square of the central hall, where common furniture can go.</summary>
        public static bool InHall(FloorGrid g, int x, int y) =>
            x >= 12 && x < 23 && y >= 14 && y < 20 && x < g.Width && y < g.Height
            && Enumerable.Range(0, 4).All(s => g.GetUnit(x, y, (Side)s) == 0);

        /// <summary>The same for one quarter, so that squares cut by a diagonal count too.</summary>
        public static bool InHallQuarter(FloorGrid g, int x, int y, Side side) =>
            x >= 12 && x < 23 && y >= 14 && y < 20 && x < g.Width && y < g.Height
            && g.GetUnit(x, y, side) == 0;

        /// <summary>
        /// Squares where people meet: each seat in the hall, and the free squares beside a
        /// coffee machine there. Tables are never one.
        /// </summary>
        public static List<(int x, int y)> MeetingSpots(FloorGrid g)
        {
            var spots = new List<(int x, int y)>();
            foreach (Furniture f in g.Furniture)
            {
                if (!InHall(g, f.X, f.Y)) continue;
                if (f.Type == FurnitureType.Chair || f.Type == FurnitureType.Sofa || f.Type == FurnitureType.Bench)
                    for (int x = f.X; x < f.X + f.Width; x++)
                        for (int y = f.Y; y < f.Y + f.Depth; y++)
                            spots.Add((x, y));
                else if (f.Type == FurnitureType.Coffee)
                    foreach (var (x, y) in new[] { (f.X + 1, f.Y), (f.X - 1, f.Y), (f.X, f.Y + 1), (f.X, f.Y - 1) })
                        if (InHall(g, x, y) && FurnitureRules.At(g, x, y) == null) spots.Add((x, y));
            }
            return spots.Distinct().ToList();
        }

        /// <summary>Tenants are happier when two people have somewhere to meet.</summary>
        public static bool HasCorner(FloorGrid g) => MeetingSpots(g).Count >= 2;

        /// <summary>The furniture that comes with buying the corner.</summary>
        public static void FurnishCorner(FloorGrid g)
        {
            g.AddFurniture(new Furniture(FurnitureType.Chair, 17, 15, 2));
            g.AddFurniture(new Furniture(FurnitureType.Table, 17, 16, 0));
            g.AddFurniture(new Furniture(FurnitureType.Chair, 17, 17, 0));
        }

        /// <summary>The neighbour takes everything when the apartment is sold.</summary>
        public static void MoveOut(FloorGrid g, int id)
        {
            foreach (Furniture f in g.Furniture.Where(f => g.GetUnit(f.X, f.Y, Side.North) == id).ToList())
                g.RemoveFurniture(f);
        }

        /// <summary>True if the edit changed nothing outside what the player owns.</summary>
        public static bool OnlyOwnChanged(FloorGrid before, FloorGrid after, ICollection<int> owned,
            bool cornerOwned = false)
        {
            bool Mine(int x, int y, Side side) =>
                x >= 0 && y >= 0 && x < before.Width && y < before.Height
                && owned.Contains(before.GetUnit(x, y, side));
            bool Square(int x, int y) => Enumerable.Range(0, 4).All(s => Mine(x, y, (Side)s));
            bool SameEdge(Edge e) =>
                before.HasWall(e) == after.HasWall(e) && before.GetOpening(e) == after.GetOpening(e);

            for (int x = 0; x <= before.Width; x++)
                for (int y = 0; y <= before.Height; y++)
                {
                    if (x < before.Width && !(Mine(x, y - 1, Side.North) && Mine(x, y, Side.South))
                        && !SameEdge(new Edge(true, x, y))) return false;
                    if (y < before.Height && !(Mine(x - 1, y, Side.East) && Mine(x, y, Side.West))
                        && !SameEdge(new Edge(false, x, y))) return false;
                }

            RoomMap oldRooms = RoomDetector.Detect(before), newRooms = RoomDetector.Detect(after);
            for (int x = 0; x < before.Width; x++)
                for (int y = 0; y < before.Height; y++)
                {
                    if (!Square(x, y) && (before.GetDiagonal(x, y) != after.GetDiagonal(x, y)
                        || before.GetDiagonalOpening(x, y) != after.GetDiagonalOpening(x, y))) return false;

                    for (int s = 0; s < 4; s++)
                    {
                        var side = (Side)s;
                        if (before.GetUnit(x, y, side) != after.GetUnit(x, y, side)) return false;
                        if (Mine(x, y, side)) continue;
                        int a = oldRooms.RoomIndexAt(x, y, side), b = newRooms.RoomIndexAt(x, y, side);
                        if ((a < 0 ? RoomClass.None : before.Classes.Get(oldRooms, a))
                            != (b < 0 ? RoomClass.None : after.Classes.Get(newRooms, b))) return false;
                    }
                }

            string Name(Furniture f) => f.Type + " " + f.X + " " + f.Y + " " + f.Rotation;
            var old = before.Furniture.Select(Name).ToList();
            var now = after.Furniture.Select(Name).ToList();
            return before.Furniture.Where(f => !now.Contains(Name(f)))
                .Concat(after.Furniture.Where(f => !old.Contains(Name(f))))
                .All(f => Enumerable.Range(f.X, f.Width).All(x =>
                    Enumerable.Range(f.Y, f.Depth).All(y =>
                        Square(x, y) || (cornerOwned && InHall(before, x, y)))));
        }
    }

    /// <summary>A whole career as text: money and tenants, owned apartments, floor plan.</summary>
    public static class CareerSave
    {
        private const string Header = "EstateEmpireCareer 2"; // one plan per floor
        private const string OneFloorHeader = "EstateEmpireCareer 1";

        public static string Write(FloorGrid[] floors, Tenancy tenancy, IEnumerable<int> owned) =>
            Header + "\n"
            + "owned " + string.Join(",", owned.OrderBy(i => i)) + "\n"
            + string.Join("\n", tenancy.SaveLines()) + "\n"
            + string.Concat(floors.Select(f => "plan\n" + FloorPlanFile.Write(f)));

        /// <summary>Throws FormatException if the text is not a valid career save.</summary>
        public static void Read(string text, out FloorGrid[] floors, out Tenancy tenancy, out List<int> owned)
        {
            string[] lines = text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            int plan = Array.IndexOf(lines, "plan");
            bool oneFloor = lines.Length > 0 && lines[0] == OneFloorHeader;
            if (plan < 3 || (lines[0] != Header && !oneFloor) || !lines[1].StartsWith("owned "))
                throw new FormatException("Not a career save, or made by a different version.");

            owned = new List<int>();
            foreach (string part in lines[1].Substring(6).Split(','))
            {
                if (!int.TryParse(part, out int id)) throw new FormatException("Bad apartment number.");
                owned.Add(id);
            }
            tenancy = Tenancy.Load(lines.Skip(2).Take(plan - 2));

            var starts = Enumerable.Range(0, lines.Length).Where(i => lines[i] == "plan").ToList();
            if (starts.Count != (oneFloor ? 1 : Career.Floors))
                throw new FormatException("The save file has the wrong number of floors.");
            starts.Add(lines.Length);
            floors = new FloorGrid[Career.Floors];
            for (int i = 0; i + 1 < starts.Count; i++)
                floors[i] = FloorPlanFile.Read(string.Join("\n",
                    lines.Skip(starts[i] + 1).Take(starts[i + 1] - starts[i] - 1)));
            // A save from when there was one floor: the others start new, and stairs are added.
            if (oneFloor)
            {
                foreach (var square in Career.Floor(0).Stairs) floors[0].Stairs.Add(square);
                for (int i = 1; i < Career.Floors; i++) floors[i] = Career.Floor(i);
            }
            // Saves from before the corner was recorded: its furniture shows it was bought.
            if (Career.HasCorner(floors[0])) tenancy.CornerOwned = true;
        }
    }
}
