using System;
using System.Linq;
using System.Text;

namespace EstateEmpire.Core
{
    /// <summary>
    /// Turns a FloorGrid into text and back. One item per line:
    ///   EstateEmpire 4            header and format version
    ///   size width height
    ///   h x y opening             horizontal wall
    ///   v x y opening             vertical wall
    ///   d x y diagonal opening    diagonal wall
    ///   z x y side zone           one zoned quarter of a square
    ///   c class q,q,q             a room's class and the quarters it covers (since version 2)
    ///   u x y side number         apartment of one quarter (since version 3)
    ///   f type x y rotation       furniture (since version 4)
    ///   s x y                     stairs (since version 5)
    /// Rooms are not saved; they are detected again from the walls.
    /// </summary>
    public static class FloorPlanFile
    {
        public const int Version = 5;
        private const int MaxSize = 1000;

        public static string Write(FloorGrid grid)
        {
            var text = new StringBuilder();
            text.Append($"EstateEmpire {Version}\n");
            text.Append($"size {grid.Width} {grid.Height}\n");

            for (int x = 0; x < grid.Width; x++)
                for (int y = 0; y <= grid.Height; y++)
                    if (grid.HasHorizontalWall(x, y))
                        text.Append($"h {x} {y} {grid.GetOpening(new Edge(true, x, y))}\n");

            for (int x = 0; x <= grid.Width; x++)
                for (int y = 0; y < grid.Height; y++)
                    if (grid.HasVerticalWall(x, y))
                        text.Append($"v {x} {y} {grid.GetOpening(new Edge(false, x, y))}\n");

            // Soundproofed wall pieces, after the walls they belong to.
            for (int x = 0; x <= grid.Width; x++)
                for (int y = 0; y <= grid.Height; y++)
                {
                    if (x < grid.Width && grid.IsSoundproof(new Edge(true, x, y))) text.Append($"p h {x} {y}\n");
                    if (y < grid.Height && grid.IsSoundproof(new Edge(false, x, y))) text.Append($"p v {x} {y}\n");
                }

            for (int x = 0; x < grid.Width; x++)
                for (int y = 0; y < grid.Height; y++)
                {
                    if (grid.GetDiagonal(x, y) != Diagonal.None)
                        text.Append($"d {x} {y} {grid.GetDiagonal(x, y)} {grid.GetDiagonalOpening(x, y)}\n");

                    for (int s = 0; s < 4; s++)
                        if (grid.GetZone(x, y, (Side)s) != Zone.None)
                            text.Append($"z {x} {y} {(Side)s} {grid.GetZone(x, y, (Side)s)}\n");

                    for (int s = 0; s < 4; s++)
                        if (grid.GetUnit(x, y, (Side)s) != 0)
                            text.Append($"u {x} {y} {(Side)s} {grid.GetUnit(x, y, (Side)s)}\n");
                }

            foreach (var (x, y) in grid.Stairs)
                text.Append($"s {x} {y}\n");

            foreach (Furniture f in grid.Furniture)
                text.Append($"f {f.Type} {f.X} {f.Y} {f.Rotation}\n");

            foreach (RoomClasses.Entry entry in grid.Classes.Entries)
                text.Append($"c {entry.Class} {string.Join(",", entry.Quarters)}\n");

            return text.ToString();
        }

        /// <summary>Builds a new grid. Throws FormatException if the text is not a valid save.</summary>
        public static FloorGrid Read(string text)
        {
            string[] lines = text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            // Older versions only lack newer line types, so they still load.
            if (lines.Length < 2 || !Enumerable.Range(1, Version).Any(v => lines[0] == $"EstateEmpire {v}"))
                throw new FormatException("Not a save file, or made by a different version.");

            string[] size = lines[1].Split(' ');
            if (size.Length != 3 || size[0] != "size")
                throw new FormatException("Missing grid size.");
            var grid = new FloorGrid(Number(size[1], 1, MaxSize), Number(size[2], 1, MaxSize));

            for (int i = 2; i < lines.Length; i++)
                ReadLine(grid, lines[i].Split(' '));

            return grid;
        }

        private static void ReadLine(FloorGrid grid, string[] p)
        {
            switch (p[0])
            {
                case "h":
                case "v":
                {
                    Expect(p, 4);
                    bool horizontal = p[0] == "h";
                    int x = Number(p[1], 0, horizontal ? grid.Width - 1 : grid.Width);
                    int y = Number(p[2], 0, horizontal ? grid.Height : grid.Height - 1);
                    if (horizontal) grid.SetHorizontalWall(x, y, true);
                    else grid.SetVerticalWall(x, y, true);
                    grid.SetOpening(new Edge(horizontal, x, y), Value<Opening>(p[3]));
                    break;
                }
                case "p":
                {
                    Expect(p, 4);
                    bool horizontal = p[1] == "h";
                    int x = Number(p[2], 0, horizontal ? grid.Width - 1 : grid.Width);
                    int y = Number(p[3], 0, horizontal ? grid.Height : grid.Height - 1);
                    grid.SetSoundproof(new Edge(horizontal, x, y), true);
                    break;
                }
                case "d":
                {
                    Expect(p, 5);
                    int x = Number(p[1], 0, grid.Width - 1);
                    int y = Number(p[2], 0, grid.Height - 1);
                    grid.SetDiagonal(x, y, Value<Diagonal>(p[3]));
                    grid.SetDiagonalOpening(x, y, Value<Opening>(p[4]));
                    break;
                }
                case "z":
                {
                    Expect(p, 5);
                    int x = Number(p[1], 0, grid.Width - 1);
                    int y = Number(p[2], 0, grid.Height - 1);
                    grid.SetZone(x, y, Value<Side>(p[3]), Value<Zone>(p[4]));
                    break;
                }
                case "u":
                {
                    Expect(p, 5);
                    int x = Number(p[1], 0, grid.Width - 1);
                    int y = Number(p[2], 0, grid.Height - 1);
                    grid.SetUnit(x, y, Value<Side>(p[3]), Number(p[4], 1, MaxSize));
                    break;
                }
                case "s":
                    Expect(p, 3);
                    grid.Stairs.Add((Number(p[1], 0, grid.Width - 1), Number(p[2], 0, grid.Height - 1)));
                    break;
                case "f":
                {
                    Expect(p, 5);
                    var item = new Furniture(Value<FurnitureType>(p[1]),
                        Number(p[2], 0, grid.Width - 1), Number(p[3], 0, grid.Height - 1),
                        Number(p[4], 0, 3));
                    if (item.X + item.Width > grid.Width || item.Y + item.Depth > grid.Height)
                        throw new FormatException("Furniture outside the grid.");
                    grid.AddFurniture(item);
                    break;
                }
                case "c":
                {
                    Expect(p, 3);
                    int last = grid.Width * grid.Height * 4 - 1;
                    int[] quarters = p[2].Split(',').Select(q => Number(q, 0, last)).ToArray();
                    grid.Classes.Add(new RoomClasses.Entry(Value<RoomClass>(p[1]), quarters));
                    break;
                }
                default:
                    throw new FormatException("Unknown line type: " + p[0]);
            }
        }

        private static void Expect(string[] parts, int count)
        {
            if (parts.Length != count) throw new FormatException("Damaged line in save file.");
        }

        private static int Number(string s, int min, int max)
        {
            if (!int.TryParse(s, out int n) || n < min || n > max)
                throw new FormatException("Bad number in save file: " + s);
            return n;
        }

        private static T Value<T>(string s) where T : struct
        {
            if (!Enum.TryParse(s, out T value) || !Enum.IsDefined(typeof(T), value))
                throw new FormatException("Unknown value in save file: " + s);
            return value;
        }
    }
}
