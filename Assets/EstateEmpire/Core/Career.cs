using System;
using System.Collections.Generic;
using System.Linq;

namespace EstateEmpire.Core
{
    /// <summary>The starting building and what an owner may change. Numbers are provisional.</summary>
    public static class Career
    {
        public const int StartMoney = 1500;
        public const int ApartmentPrice = 4000;
        public const int FirstApartment = 1;

        /// <summary>Four 6 x 6 m apartments around a corridor. Apartment 1 is full of junk.</summary>
        public static FloorGrid Building()
        {
            var g = new FloorGrid(35, 35);

            void Across(int x0, int x1, int y) { for (int x = x0; x < x1; x++) g.SetHorizontalWall(x, y, true); }
            void Up(int x, int y0, int y1) { for (int y = y0; y < y1; y++) g.SetVerticalWall(x, y, true); }
            void DoorUp(int x, int y) => g.SetOpening(new Edge(false, x, y), Opening.Door);

            foreach (int y in new[] { 4, 10, 16 }) Across(3, 17, y);
            foreach (int x in new[] { 3, 9, 11, 17 }) Up(x, 4, 16);
            // The corridor is one long room with a front door.
            g.SetHorizontalWall(9, 10, false);
            g.SetHorizontalWall(10, 10, false);
            g.SetOpening(new Edge(true, 9, 4), Opening.Door);

            foreach (int y in new[] { 4, 10 })
                foreach (bool left in new[] { true, false })
                {
                    int entrance = left ? 9 : 11;
                    int inner = left ? 5 : 15; // wall between the kitchen and the small rooms
                    Up(inner, y, y + 6);
                    Across(left ? 3 : 15, left ? 5 : 17, y + 3);
                    DoorUp(entrance, y + 2);
                    DoorUp(inner, y + 1);
                    DoorUp(inner, y + 4);
                    g.SetOpening(new Edge(false, left ? 3 : 17, y + 4), Opening.Window);
                }

            RoomMap map = RoomDetector.Detect(g);
            int number = FirstApartment;
            foreach (int y in new[] { 4, 10 })
                foreach (bool left in new[] { true, false })
                {
                    var rooms = new[]
                    {
                        (map.RoomIndexAt(left ? 7 : 12, y, Side.North), RoomClass.Kitchen),
                        (map.RoomIndexAt(left ? 3 : 16, y, Side.North), RoomClass.Bathroom),
                        (map.RoomIndexAt(left ? 3 : 16, y + 4, Side.North), RoomClass.Bedroom)
                    };
                    foreach (var (room, roomClass) in rooms)
                    {
                        g.Classes.Set(map, room, roomClass);
                        Apartments.SetRoom(g, map, room, number);
                    }
                    number++;
                }

            foreach (var (x, y) in new[] { (3, 4), (3, 5), (3, 8), (3, 9), (7, 4), (8, 8), (7, 9) })
                g.AddFurniture(new Furniture(FurnitureType.Junk, x, y, (x + y) % 4));

            foreach (int id in new[] { 2, 3, 4 }) Furnish(g, id);
            return g;
        }

        // A neighbour's belongings. Apartments on the left mirror those on the right.
        private static void Furnish(FloorGrid g, int id)
        {
            bool left = id % 2 == 1;
            int y = id <= 2 ? 4 : 10;

            void Put(FurnitureType type, int x, int dy) =>
                g.AddFurniture(new Furniture(type, left ? 20 - x - (type == FurnitureType.Sofa ? 2 : 1) : x, y + dy, 0));

            Put(FurnitureType.Toilet, 16, 0);
            Put(FurnitureType.Shower, 16, 2);
            Put(FurnitureType.Bed, 16, 3);
            Put(FurnitureType.Stove, 11, 0);
            Put(FurnitureType.Fridge, 12, 0);
            Put(FurnitureType.Table, 12, 4);
            Put(FurnitureType.Sofa, 11, 5);
        }

        // The common corner: a table and two chairs in the corridor, between the front doors.
        public const int CornerPrice = 400;
        public const int CornerNeedsApartments = 2; // stands in for the other owners agreeing

        public static bool HasCorner(FloorGrid g) => g.Furniture.Any(f => f.Type == FurnitureType.Chair);

        public static void FurnishCorner(FloorGrid g)
        {
            g.AddFurniture(new Furniture(FurnitureType.Chair, 9, 8, 0));
            g.AddFurniture(new Furniture(FurnitureType.Table, 9, 9, 0));
            g.AddFurniture(new Furniture(FurnitureType.Chair, 9, 10, 0));
        }

        /// <summary>The neighbour takes everything when the apartment is sold.</summary>
        public static void MoveOut(FloorGrid g, int id)
        {
            foreach (Furniture f in g.Furniture.Where(f => g.GetUnit(f.X, f.Y, Side.North) == id).ToList())
                g.RemoveFurniture(f);
        }

        /// <summary>True if the edit changed nothing outside the owned apartments.</summary>
        public static bool OnlyOwnChanged(FloorGrid before, FloorGrid after, ICollection<int> owned)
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
                    Enumerable.Range(f.Y, f.Depth).All(y => Square(x, y))));
        }
    }

    /// <summary>A whole career as text: money and tenants, owned apartments, floor plan.</summary>
    public static class CareerSave
    {
        private const string Header = "EstateEmpireCareer 1";

        public static string Write(FloorGrid grid, Tenancy tenancy, IEnumerable<int> owned) =>
            Header + "\n"
            + "owned " + string.Join(",", owned.OrderBy(i => i)) + "\n"
            + string.Join("\n", tenancy.SaveLines()) + "\n"
            + "plan\n" + FloorPlanFile.Write(grid);

        /// <summary>Throws FormatException if the text is not a valid career save.</summary>
        public static void Read(string text, out FloorGrid grid, out Tenancy tenancy, out List<int> owned)
        {
            string[] lines = text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            int plan = Array.IndexOf(lines, "plan");
            if (plan < 3 || lines[0] != Header || !lines[1].StartsWith("owned "))
                throw new FormatException("Not a career save, or made by a different version.");

            owned = new List<int>();
            foreach (string part in lines[1].Substring(6).Split(','))
            {
                if (!int.TryParse(part, out int id)) throw new FormatException("Bad apartment number.");
                owned.Add(id);
            }
            tenancy = Tenancy.Load(lines.Skip(2).Take(plan - 2));
            grid = FloorPlanFile.Read(string.Join("\n", lines.Skip(plan + 1)));
        }
    }
}
