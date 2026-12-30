using System.Collections.Generic;
using System.Linq;

namespace EstateEmpire.Core
{
    public enum FurnitureType { Bed, Sofa, Table, Toilet, Shower, Stove, Fridge, Junk, Chair, Bench, Coffee, // Coffee: a coffee machine
        DrumKit, StreamDesk, Speaker, Plants, // these belong to tenants; see Belongings
        TV, Counter, // the counter is for cafés
        Bookshelf, Wardrobe, Desk } // new kinds go at the end; the desk is for studios

    /// <summary>One placed item. Size is in whole squares; rotation is 0 to 3 quarter turns.</summary>
    public class Furniture
    {
        public FurnitureType Type { get; }
        public int X { get; }
        public int Y { get; }
        public int Rotation { get; }

        public Furniture(FurnitureType type, int x, int y, int rotation)
        {
            Type = type;
            X = x;
            Y = y;
            Rotation = rotation;
        }

        private int BaseWidth => Type == FurnitureType.Sofa || Type == FurnitureType.Bench
            || Type == FurnitureType.DrumKit || Type == FurnitureType.Counter
            || Type == FurnitureType.Wardrobe ? 2 : 1;
        private int BaseDepth => Type == FurnitureType.Bed ? 2 : 1;

        public int Width => Rotation % 2 == 0 ? BaseWidth : BaseDepth;
        public int Depth => Rotation % 2 == 0 ? BaseDepth : BaseWidth;

        /// <summary>Height in metres, for the later 3D view.</summary>
        public float Height =>
            Type == FurnitureType.Fridge || Type == FurnitureType.Shower
                || Type == FurnitureType.Bookshelf || Type == FurnitureType.Wardrobe ? 2f
            : Type == FurnitureType.Stove || Type == FurnitureType.Sofa
                || Type == FurnitureType.TV ? 0.9f
            : 0.6f;

        public static bool IsTenants(FurnitureType type) => type >= FurnitureType.DrumKit && type <= FurnitureType.Plants;

        public static string NameOf(FurnitureType type) =>
            type == FurnitureType.DrumKit ? "drum kit"
            : type == FurnitureType.StreamDesk ? "streaming desk"
            : type == FurnitureType.TV ? "TV"
            : type.ToString().ToLower();

        /// <summary>Shown when the mouse rests on an item. Lines are broken by hand.</summary>
        public static string DescriptionOf(FurnitureType type)
        {
            switch (type)
            {
                case FurnitureType.Bed: return "A bedroom needs one.\nSleep is judged here.";
                case FurnitureType.Sofa: return "A silent seat for TV and guests.\n+5 happiness.";
                case FurnitureType.Table: return "Somewhere to eat or work.\n+5 happiness.";
                case FurnitureType.Chair: return "A seat for a table, TV or guest.";
                case FurnitureType.Bench: return "A two-person seat,\nhandy for the common corner.";
                case FurnitureType.Coffee: return "A coffee machine.\nQuiet noise in the morning.";
                case FurnitureType.Toilet: return "A bathroom needs one.\nCan break.";
                case FurnitureType.Shower: return "A bathroom needs one.\nSome noise; can break.";
                case FurnitureType.Stove: return "A kitchen needs one.\nQuiet noise; can break.";
                case FurnitureType.Fridge: return "A kitchen needs one.\nSilent; can break.";
                case FurnitureType.Counter: return "A café needs one.\nNoisy while it is open.";
                case FurnitureType.Junk: return "Rubbish. Free to throw out.";
                case FurnitureType.Bookshelf: return "Books make a home.\n+3 happiness.";
                case FurnitureType.Wardrobe: return "Room for clothes.\n+3 happiness.";
                case FurnitureType.Desk: return "A design studio needs two.\nQuiet talk while open.";
                case FurnitureType.TV: return "+5 happiness with a seat in front.\nHeard in the evenings.";
                case FurnitureType.DrumKit: return "Very loud when played.";
                case FurnitureType.StreamDesk: return "Very loud while streaming.";
                case FurnitureType.Speaker: return "Very loud when in use.";
                default: return "A tenant's plants. Silent.";
            }
        }

        public bool Covers(int x, int y) => x >= X && x < X + Width && y >= Y && y < Y + Depth;

        /// <summary>What a room of this class must contain to be usable.</summary>
        public static FurnitureType[] RequiredFor(RoomClass roomClass)
        {
            switch (roomClass)
            {
                case RoomClass.Bedroom: return new[] { FurnitureType.Bed };
                case RoomClass.Bathroom: return new[] { FurnitureType.Toilet, FurnitureType.Shower };
                case RoomClass.Kitchen: return new[] { FurnitureType.Stove, FurnitureType.Fridge };
                default: return new FurnitureType[0];
            }
        }
    }

    public static class FurnitureRules
    {
        /// <summary>
        /// The rotation that turns a chair here towards a table beside it, or the given one if
        /// there is no table. Rotation says which side the back is on: north, east, south, west.
        /// </summary>
        public static int ChairRotation(FloorGrid grid, int x, int y, int otherwise)
        {
            bool Table(int tx, int ty) =>
                grid.Furniture.Any(f => f.Type == FurnitureType.Table && f.Covers(tx, ty));

            if (Table(x, y + 1)) return 2;
            if (Table(x + 1, y)) return 3;
            if (Table(x, y - 1)) return 0;
            if (Table(x - 1, y)) return 1;
            return otherwise;
        }

        public static Furniture At(FloorGrid grid, int x, int y) =>
            grid.Furniture.FirstOrDefault(f => f.Covers(x, y));

        /// <summary>Why the item cannot go there, or null if it can.</summary>
        public static string WhyNot(FloorGrid grid, RoomMap map, Furniture item)
        {
            if (item.X < 0 || item.Y < 0 || item.X + item.Width > grid.Width || item.Y + item.Depth > grid.Height)
                return "Outside the grid";

            int room = map.RoomIndexAt(item.X, item.Y, Side.North);
            if (room < 0) return "Furniture must be inside a room";

            for (int x = item.X; x < item.X + item.Width; x++)
                for (int y = item.Y; y < item.Y + item.Depth; y++)
                {
                    if (At(grid, x, y) != null) return "Something is already there";
                    if (grid.Stairs.Contains((x, y))) return "The stairs are there";
                    if (grid.GetDiagonal(x, y) != Diagonal.None) return "A diagonal wall is in the way";
                    if (map.RoomIndexAt(x, y, Side.North) != room) return "A wall is in the way";
                    if (Edges(x, y).Any(e => grid.GetOpening(e) == Opening.Door)) return "That would block a door";
                }

            return IsCrossed(grid, item) ? "A wall is in the way" : null;
        }

        /// <summary>
        /// False if an edit takes furniture out of an occupied apartment, or leaves it
        /// incomplete. Moving things inside the apartment and adding more is fine.
        /// </summary>
        public static bool TenantKeepsFurniture(FloorGrid before, FloorGrid after, RoomMap map, int id,
            bool cafe = false, bool studio = false)
        {
            int Count(FloorGrid g, FurnitureType type) =>
                g.Furniture.Count(f => f.Type == type && g.GetUnit(f.X, f.Y, Side.North) == id);

            return before.Furniture.Where(f => f.Type != FurnitureType.Junk)
                    .All(f => Count(after, f.Type) >= Count(before, f.Type))
                && Apartments.Problems(after, map, id, cafe, studio).Count == 0;
        }

        /// <summary>True if a door in this wall piece would open into furniture.</summary>
        public static bool BlocksDoor(FloorGrid grid, Edge e)
        {
            bool Taken(int x, int y) =>
                x >= 0 && y >= 0 && x < grid.Width && y < grid.Height && At(grid, x, y) != null;

            return Taken(e.X, e.Y) || (e.Horizontal ? Taken(e.X, e.Y - 1) : Taken(e.X - 1, e.Y));
        }

        /// <summary>Removes items that a wall now runs through. Returns how many.</summary>
        public static int RemoveCrossed(FloorGrid grid)
        {
            List<Furniture> crossed = grid.Furniture.Where(f => IsCrossed(grid, f)).ToList();
            foreach (Furniture f in crossed) grid.RemoveFurniture(f);
            return crossed.Count;
        }

        private static bool IsCrossed(FloorGrid grid, Furniture f)
        {
            for (int x = f.X; x < f.X + f.Width; x++)
                for (int y = f.Y; y < f.Y + f.Depth; y++)
                {
                    if (grid.GetDiagonal(x, y) != Diagonal.None) return true;
                    if (x > f.X && grid.HasVerticalWall(x, y)) return true;
                    if (y > f.Y && grid.HasHorizontalWall(x, y)) return true;
                }
            return false;
        }

        private static Edge[] Edges(int x, int y) => new[]
        {
            new Edge(true, x, y), new Edge(true, x, y + 1),
            new Edge(false, x, y), new Edge(false, x + 1, y)
        };
    }
}
