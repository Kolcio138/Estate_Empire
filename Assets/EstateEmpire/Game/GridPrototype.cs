using System;
using System.Collections.Generic;
using System.IO;
using EstateEmpire.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EstateEmpire.Game
{
    /// <summary>
    /// Top-down wall editor. Draws the FloorGrid and the detected rooms.
    /// Creates itself when you press Play, so no scene setup is needed.
    /// The floor lies on the XZ plane (grid y = world z), ready for a later 3D view.
    /// </summary>
    public class GridPrototype : MonoBehaviour
    {
        private enum Tool { Wall, Door, Window, Zone, Room, Apartment, Furniture }

        private struct ZoneLabel
        {
            public Vector2 Point;
            public string Text;
        }

        private const int Size = 20;
        private const float ClickMargin = 0.3f;
        private const float MaxZoom = 5f;

        private static readonly Color Background = new Color(0.12f, 0.13f, 0.15f);
        private static readonly Color Floor = new Color(0.22f, 0.24f, 0.27f);
        private static readonly Color GridLine = new Color(0.36f, 0.38f, 0.42f);
        private static readonly Color Wall = new Color(0.97f, 0.97f, 0.95f);
        private static readonly Color Preview = new Color(1f, 0.85f, 0.2f, 0.7f);

        private static readonly Color DoorColor = new Color(0.72f, 0.46f, 0.22f);
        private static readonly Color Glass = new Color(0.35f, 0.75f, 1f);

        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<Color> colors = new List<Color>();
        private readonly List<int> indices = new List<int>();

        private FloorGrid grid;
        private RoomMap rooms;
        private Vector2[] labelPoints;
        private Camera view;
        private Mesh mesh;
        private Material material;
        private GUIStyle labelStyle;
        private string message = "";
        private float messageUntil;
        private WallStroke stroke;
        private bool strokeErases;
        private float zoom = 1f;
        private Tool tool = Tool.Wall;
        private Zone zoneType = Zone.Kitchen;
        private RoomClass roomClass = RoomClass.Bedroom;
        private int apartment = 1; // the one being edited
        private FurnitureType furnitureType = FurnitureType.Bed;
        private int rotation;
        private readonly HashSet<int> complete = new HashSet<int>();
        private readonly List<string> apartmentLines = new List<string>();
        private readonly Dictionary<int, List<int>> owners = new Dictionary<int, List<int>>();
        private ZoneStroke zoneStroke;
        private bool zoneErases;
        private readonly List<ZoneLabel> zoneLabels = new List<ZoneLabel>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            new GameObject("Grid Prototype").AddComponent<GridPrototype>();
        }

        private void Awake()
        {
            view = Camera.main;
            if (view == null) view = new GameObject("Camera").AddComponent<Camera>();
            view.orthographic = true;
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = Background;
            view.transform.SetPositionAndRotation(
                new Vector3(Size / 2f, 30f, Size / 2f), Quaternion.Euler(90f, 0f, 0f));

            mesh = new Mesh { name = "Floor plan" };
            material = new Material(Shader.Find("Sprites/Default"));
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;

            grid = new FloorGrid(Size, Size);
            Detect();
            UpdateApartments(false);
        }

        private void OnDestroy()
        {
            Destroy(mesh);
            Destroy(material);
        }

        private void Update()
        {
            if (Keyboard.current != null)
            {
                if (stroke == null && zoneStroke == null)
                {
                    if (Keyboard.current.digit1Key.wasPressedThisFrame) tool = Tool.Wall;
                    if (Keyboard.current.digit2Key.wasPressedThisFrame) tool = Tool.Door;
                    if (Keyboard.current.digit3Key.wasPressedThisFrame) tool = Tool.Window;
                    if (Keyboard.current.digit4Key.wasPressedThisFrame) tool = Tool.Zone;
                    if (Keyboard.current.digit5Key.wasPressedThisFrame) tool = Tool.Room;
                    if (Keyboard.current.digit6Key.wasPressedThisFrame) tool = Tool.Apartment;
                    if (tool == Tool.Apartment) HandleApartmentKeys(Keyboard.current);
                    if (Keyboard.current.digit7Key.wasPressedThisFrame) tool = Tool.Furniture;
                    if (tool == Tool.Furniture && Keyboard.current.rKey.wasPressedThisFrame)
                        rotation = (rotation + 1) % 4;
                    if (Keyboard.current.tabKey.wasPressedThisFrame)
                    {
                        if (tool == Tool.Furniture)
                            furnitureType = (FurnitureType)(((int)furnitureType + 1) % 7);
                        if (tool == Tool.Zone) zoneType = (Zone)((int)zoneType % 3 + 1);
                        if (tool == Tool.Room) roomClass = (RoomClass)((int)roomClass % 4 + 1);
                    }
                }
                if (Keyboard.current.cKey.wasPressedThisFrame)
                {
                    stroke = null;
                    zoneStroke = null;
                    grid = new FloorGrid(Size, Size);
                    apartment = 1;
                    complete.Clear();
                    Detect();
                    UpdateApartments(false);
                }
                if (Keyboard.current.fKey.wasPressedThisFrame) ResetView();
                if (stroke == null && zoneStroke == null)
                {
                    if (Keyboard.current.f5Key.wasPressedThisFrame) Save();
                    if (Keyboard.current.f9Key.wasPressedThisFrame) Load();
                }
            }

            Mouse mouse = Mouse.current;
            if (mouse == null) return;

            MoveCamera(mouse);

            Vector2 point = WorldPoint(mouse.position.ReadValue());
            float px = point.x, py = point.y;
            bool inside = px > -ClickMargin && px < Size + ClickMargin
                       && py > -ClickMargin && py < Size + ClickMargin;

            if (tool == Tool.Wall) HandleStroke(mouse, px, py, inside);
            else if (tool == Tool.Zone) HandleZone(mouse, px, py, inside);
            else if (tool == Tool.Room) HandleRoomClass(mouse, px, py);
            else if (tool == Tool.Apartment) HandleApartment(mouse, px, py);
            else if (tool == Tool.Furniture) HandleFurniture(mouse, px, py);
            else HandleOpening(mouse, px, py, inside);
            Redraw(inside, px, py);
        }

        private void HandleStroke(Mouse mouse, float px, float py, bool inside)
        {
            bool left = mouse.leftButton.wasPressedThisFrame;
            bool right = mouse.rightButton.wasPressedThisFrame;

            if (stroke == null)
            {
                if (!inside || (!left && !right)) return;
                strokeErases = right;
                stroke = new WallStroke(grid, px, py, strokeErases);
                Detect();
                return;
            }

            // Right click while still drawing throws the current line away.
            if (!strokeErases && right)
            {
                stroke.Cancel();
                stroke = null;
                Detect();
                CommitEdit();
                return;
            }

            stroke.Extend(px, py);
            Detect();

            var button = strokeErases ? mouse.rightButton : mouse.leftButton;
            if (!button.isPressed)
            {
                // The edit is final: rooms that changed shape lose their class.
                stroke = null;
                CommitEdit();
            }
        }

        // Left click gives the room under the cursor the chosen class; right click removes it.
        private void HandleRoomClass(Mouse mouse, float px, float py)
        {
            bool left = mouse.leftButton.wasPressedThisFrame;
            if (!left && !mouse.rightButton.wasPressedThisFrame) return;

            int room = RoomAt(px, py);
            if (room >= 0)
            {
                grid.Classes.Set(rooms, room, left ? roomClass : RoomClass.None);
                CommitEdit();
            }
        }

        // Left click places the chosen item; right click removes the one under the cursor.
        private void HandleFurniture(Mouse mouse, float px, float py)
        {
            if (px < 0f || py < 0f || px >= Size || py >= Size) return;
            int x = (int)px, y = (int)py;

            if (mouse.leftButton.wasPressedThisFrame)
            {
                var item = new Furniture(furnitureType, x, y, rotation);
                string reason = FurnitureRules.WhyNot(grid, rooms, item);
                if (reason != null) Show(reason);
                else
                {
                    grid.AddFurniture(item);
                    CommitEdit();
                }
            }
            else if (mouse.rightButton.wasPressedThisFrame)
            {
                Furniture item = FurnitureRules.At(grid, x, y);
                if (item == null) return;
                grid.RemoveFurniture(item);
                CommitEdit();
            }
        }

        // Left click adds or removes the room under the cursor.
        private void HandleApartment(Mouse mouse, float px, float py)
        {
            if (!mouse.leftButton.wasPressedThisFrame) return;
            int room = RoomAt(px, py);
            if (room < 0) return;

            List<int> owners = Apartments.InRoom(grid, rooms, room);
            if (owners.Contains(apartment)) Apartments.SetRoom(grid, rooms, room, 0);
            else if (owners.Count > 0) Show("That room belongs to apartment " + owners[0]);
            else Apartments.SetRoom(grid, rooms, room, apartment);
            CommitEdit();
        }

        private void HandleApartmentKeys(Keyboard keys)
        {
            List<int> ids = Apartments.Ids(grid);
            if (keys.nKey.wasPressedThisFrame)
            {
                int free = 1;
                while (ids.Contains(free)) free++;
                apartment = free;
                UpdateApartments(false);
            }
            if (keys.tabKey.wasPressedThisFrame && ids.Count > 0)
            {
                int next = ids.FindIndex(id => id > apartment);
                apartment = ids[next < 0 ? 0 : next];
                UpdateApartments(false);
            }
            if (keys.deleteKey.wasPressedThisFrame)
            {
                Apartments.Delete(grid, apartment);
                complete.Remove(apartment);
                UpdateApartments(false);
            }
        }

        private List<int> Owners(int room)
        {
            if (!owners.TryGetValue(room, out List<int> ids))
                owners[room] = ids = Apartments.InRoom(grid, rooms, room);
            return ids;
        }

        private void CommitEdit()
        {
            int removed = FurnitureRules.RemoveCrossed(grid);
            if (removed > 0) Show("Removed furniture crossed by a wall: " + removed);
            grid.Classes.Prune(rooms);
            Apartments.Normalize(grid, rooms);
            FindLabelPoints();
            UpdateApartments(true);
        }

        // Rebuilds the status panel, and warns when an edit breaks a finished apartment.
        private void UpdateApartments(bool warn)
        {
            owners.Clear();
            apartmentLines.Clear();
            var nowComplete = new HashSet<int>();
            List<int> ids = Apartments.Ids(grid);
            if (!ids.Contains(apartment)) ids.Add(apartment);
            ids.Sort();

            foreach (int id in ids)
            {
                List<string> problems = Apartments.Problems(grid, rooms, id);
                if (problems.Count == 0) nowComplete.Add(id);
                else if (warn && complete.Contains(id)) Show("Apartment " + id + " is no longer complete");

                apartmentLines.Add((id == apartment ? "> " : "   ") + "Apartment " + id
                    + (problems.Count == 0 ? ": complete" : ": incomplete"));
                if (id == apartment)
                    foreach (string problem in problems) apartmentLines.Add("        " + problem);
            }

            complete.Clear();
            complete.UnionWith(nowComplete);
        }

        private int RoomAt(float px, float py)
        {
            if (px < 0f || py < 0f || px >= Size || py >= Size) return -1;
            int x = (int)px, y = (int)py;
            return rooms.RoomIndexAt(x, y, ZoneStroke.SideAt(px - x, py - y));
        }

        // Left click cuts the chosen opening into a wall; right click makes the wall solid again.
        private void HandleOpening(Mouse mouse, float px, float py, bool inside)
        {
            if (!inside) return;
            Opening opening;
            if (mouse.leftButton.wasPressedThisFrame)
                opening = tool == Tool.Door ? Opening.Door : Opening.Window;
            else if (mouse.rightButton.wasPressedThisFrame)
                opening = Opening.None;
            else return;

            if (opening == Opening.Door && !EdgePicker.PrefersDiagonal(grid, px, py)
                && FurnitureRules.BlocksDoor(grid, EdgePicker.Nearest(grid, px, py)))
            {
                Show("Furniture is in the way of that door");
                return;
            }

            if (EdgePicker.PrefersDiagonal(grid, px, py))
                grid.SetDiagonalOpening((int)px, (int)py, opening);
            else
                grid.SetOpening(EdgePicker.Nearest(grid, px, py), opening);
            CommitEdit();
        }

        // Left drag paints a zone rectangle, right drag clears one.
        private void HandleZone(Mouse mouse, float px, float py, bool inside)
        {
            bool left = mouse.leftButton.wasPressedThisFrame;
            bool right = mouse.rightButton.wasPressedThisFrame;

            if (zoneStroke == null)
            {
                if (!inside || (!left && !right)) return;
                zoneErases = right;
                zoneStroke = new ZoneStroke(grid, rooms, px, py, zoneErases ? Zone.None : zoneType);
                FindLabelPoints();
                return;
            }

            if (!zoneErases && right)
            {
                zoneStroke.Cancel();
                zoneStroke = null;
                FindLabelPoints();
                return;
            }

            zoneStroke.Extend(px, py);
            FindLabelPoints();

            var button = zoneErases ? mouse.rightButton : mouse.leftButton;
            if (!button.isPressed) zoneStroke = null;
        }

        // Mouse wheel zooms towards the cursor. Holding the wheel button drags the view.
        private void MoveCamera(Mouse mouse)
        {
            Vector2 screen = mouse.position.ReadValue();
            float scroll = mouse.scroll.ReadValue().y;

            Vector2 before = WorldPoint(screen);
            if (scroll != 0f)
                zoom = Mathf.Clamp(zoom * (scroll > 0f ? 1.15f : 1f / 1.15f), 1f, MaxZoom);

            // At zoom 1 the whole grid is visible at any window shape.
            float half = Size / 2f + 1.5f;
            view.orthographicSize = Mathf.Max(half, half / view.aspect) / zoom;
            Vector2 shift = before - WorldPoint(screen);

            if (mouse.middleButton.isPressed)
                shift -= mouse.delta.ReadValue() * (2f * view.orthographicSize / view.pixelHeight);

            Vector3 p = view.transform.position;
            p.x = Mathf.Clamp(p.x + shift.x, 0f, Size);
            p.z = Mathf.Clamp(p.z + shift.y, 0f, Size);
            view.transform.position = p;
        }

        private Vector2 WorldPoint(Vector2 screen)
        {
            Vector3 world = view.ScreenToWorldPoint(new Vector3(screen.x, screen.y, 30f));
            return new Vector2(world.x, world.z);
        }

        private void ResetView()
        {
            zoom = 1f;
            view.transform.position = new Vector3(Size / 2f, 30f, Size / 2f);
        }

        private static string SavePath =>
            Path.Combine(Application.persistentDataPath, "floorplan.txt");

        // Writes to a temporary file first, so a crash cannot leave a half-written save.
        // The previous save is kept as floorplan.txt.bak.
        private void Save()
        {
            try
            {
                string temporary = SavePath + ".tmp";
                File.WriteAllText(temporary, FloorPlanFile.Write(grid));
                if (File.Exists(SavePath)) File.Replace(temporary, SavePath, SavePath + ".bak");
                else File.Move(temporary, SavePath);
                Show("Saved");
                Debug.Log("Saved to " + SavePath);
            }
            catch (Exception e)
            {
                Show("Save failed, see the Console");
                Debug.LogException(e);
            }
        }

        // The current plan is only replaced once the whole file has been read correctly.
        private void Load()
        {
            try
            {
                if (!File.Exists(SavePath))
                {
                    Show("No save file yet. Press F5 first.");
                    return;
                }

                FloorGrid loaded = FloorPlanFile.Read(File.ReadAllText(SavePath));
                if (loaded.Width != Size || loaded.Height != Size)
                    throw new FormatException("The saved grid has a different size.");

                grid = loaded;
                apartment = 1;
                complete.Clear();
                Detect();
                UpdateApartments(false);
                Show("Loaded");
            }
            catch (Exception e)
            {
                Show("Load failed, see the Console");
                Debug.LogException(e);
            }
        }

        private void Show(string text)
        {
            message = text;
            messageUntil = Time.unscaledTime + 3f;
        }

        private void Detect()
        {
            owners.Clear();
            rooms = RoomDetector.Detect(grid);
            FindLabelPoints();
        }

        private void FindLabelPoints()
        {
            var roomPoints = new List<Vector2>[rooms.Rooms.Count];
            for (int i = 0; i < roomPoints.Length; i++) roomPoints[i] = new List<Vector2>();
            var zonePoints = new Dictionary<(int room, Zone zone), List<Vector2>>();

            for (int x = 0; x < Size; x++)
                for (int y = 0; y < Size; y++)
                    for (int s = 0; s < 4; s++)
                    {
                        int id = rooms.RoomIndexAt(x, y, (Side)s);
                        if (id < 0) continue;
                        Corners((Side)s, out Vector2 a, out Vector2 b);
                        Vector2 point = new Vector2(x, y) + (a + b + new Vector2(0.5f, 0.5f)) / 3f;
                        roomPoints[id].Add(point);

                        Zone zone = grid.GetZone(x, y, (Side)s);
                        if (zone == Zone.None) continue;
                        if (!zonePoints.TryGetValue((id, zone), out List<Vector2> list))
                            zonePoints[(id, zone)] = list = new List<Vector2>();
                        list.Add(point);
                    }

            labelPoints = new Vector2[roomPoints.Length];
            for (int i = 0; i < roomPoints.Length; i++)
            {
                List<Vector2> free = roomPoints[i].FindAll(
                    p => FurnitureRules.At(grid, (int)p.x, (int)p.y) == null);
                labelPoints[i] = Middle(free.Count > 0 ? free : roomPoints[i]);
            }

            zoneLabels.Clear();
            foreach (var pair in zonePoints)
                zoneLabels.Add(new ZoneLabel
                {
                    Point = Middle(pair.Value),
                    Text = pair.Key.zone + " " + (pair.Value.Count * 0.25f).ToString("0.#") + " m²"
                });
        }

        // The listed point closest to the average, so a label stays inside odd shapes.
        private static Vector2 Middle(List<Vector2> points)
        {
            Vector2 average = Vector2.zero;
            foreach (Vector2 p in points) average += p;
            average /= points.Count;

            Vector2 best = points[0];
            foreach (Vector2 p in points)
                if ((p - average).sqrMagnitude < (best - average).sqrMagnitude) best = p;
            return best;
        }

        // The two square corners that, with the centre, form the triangle on this side.
        private static void Corners(Side side, out Vector2 a, out Vector2 b)
        {
            switch (side)
            {
                case Side.North: a = new Vector2(0, 1); b = new Vector2(1, 1); break;
                case Side.East: a = new Vector2(1, 1); b = new Vector2(1, 0); break;
                case Side.South: a = new Vector2(1, 0); b = new Vector2(0, 0); break;
                default: a = new Vector2(0, 0); b = new Vector2(0, 1); break;
            }
        }

        private static Color RoomColor(int index) =>
            Color.HSVToRGB((index * 0.618034f + 0.55f) % 1f, 0.55f, 0.75f);

        private static Color ZoneColor(Zone zone)
        {
            switch (zone)
            {
                case Zone.Kitchen: return new Color(0.90f, 0.55f, 0.20f);
                case Zone.Dining: return new Color(0.70f, 0.40f, 0.75f);
                default: return new Color(0.25f, 0.65f, 0.45f);
            }
        }

        // Pale, slightly different shades: rooms stay distinct without looking like a class.
        private static Color UnclassifiedColor(int room) =>
            Color.HSVToRGB((room * 0.618034f) % 1f, 0.12f, 0.62f);

        private static Color ClassColor(RoomClass c)
        {
            switch (c)
            {
                case RoomClass.Bedroom: return new Color(0.32f, 0.42f, 0.68f);
                case RoomClass.Bathroom: return new Color(0.18f, 0.52f, 0.56f);
                case RoomClass.Kitchen: return new Color(0.76f, 0.54f, 0.26f);
                case RoomClass.LivingRoom: return new Color(0.30f, 0.56f, 0.38f);
                default: return new Color(0.48f, 0.50f, 0.54f);
            }
        }

        private static string ClassName(RoomClass c) =>
            c == RoomClass.LivingRoom ? "Living room" : c.ToString();

        private static Color ApartmentColor(List<int> owners)
        {
            if (owners.Count == 0) return new Color(0.48f, 0.50f, 0.54f);
            if (owners.Count > 1) return new Color(0.80f, 0.20f, 0.20f);
            return RoomColor(owners[0] - 1);
        }

        private static Color FurnitureColor(FurnitureType type)
        {
            switch (type)
            {
                case FurnitureType.Bed: return new Color(0.75f, 0.30f, 0.35f);
                case FurnitureType.Sofa: return new Color(0.35f, 0.30f, 0.65f);
                case FurnitureType.Table: return new Color(0.60f, 0.42f, 0.25f);
                case FurnitureType.Toilet: return new Color(0.92f, 0.94f, 0.96f);
                case FurnitureType.Shower: return new Color(0.55f, 0.82f, 0.95f);
                case FurnitureType.Stove: return new Color(0.20f, 0.20f, 0.22f);
                default: return new Color(0.70f, 0.74f, 0.78f);
            }
        }

        // A rectangle with a darker strip along its back, which shows the rotation.
        private void AddFurnitureShape(Furniture f, Color color)
        {
            const float gap = 0.12f;
            float x0 = f.X + gap, y0 = f.Y + gap, x1 = f.X + f.Width - gap, y1 = f.Y + f.Depth - gap;
            AddRect(x0, y0, x1, y1, color);

            const float back = 0.18f;
            var dark = new Color(color.r * 0.6f, color.g * 0.6f, color.b * 0.6f, color.a);
            switch (f.Rotation)
            {
                case 0: AddRect(x0, y1 - back, x1, y1, dark); break;
                case 1: AddRect(x1 - back, y0, x1, y1, dark); break;
                case 2: AddRect(x0, y0, x1, y0 + back, dark); break;
                default: AddRect(x0, y0, x0 + back, y1, dark); break;
            }
        }

        private void AddRect(float x0, float y0, float x1, float y1, Color color)
        {
            AddTriangle(new Vector2(x0, y0), new Vector2(x0, y1), new Vector2(x1, y1), color);
            AddTriangle(new Vector2(x0, y0), new Vector2(x1, y1), new Vector2(x1, y0), color);
        }

        // With the zone tool, rooms turn grey so that only the zones are coloured.
        private Color TriangleColor(int room, Zone zone)
        {
            if (room < 0) return Floor;
            if (tool == Tool.Apartment) return ApartmentColor(Owners(room));
            if (tool != Tool.Zone)
            {
                RoomClass c = grid.Classes.Get(rooms, room);
                return c == RoomClass.None ? UnclassifiedColor(room) : ClassColor(c);
            }
            return zone == Zone.None ? new Color(0.48f, 0.50f, 0.54f) : ZoneColor(zone);
        }

        // Everything is one mesh; later triangles are drawn on top of earlier ones.
        private void Redraw(bool hovering, float px, float py)
        {
            vertices.Clear();
            colors.Clear();
            indices.Clear();

            for (int x = 0; x < Size; x++)
                for (int y = 0; y < Size; y++)
                    for (int s = 0; s < 4; s++)
                    {
                        int id = rooms.RoomIndexAt(x, y, (Side)s);
                        Corners((Side)s, out Vector2 a, out Vector2 b);
                        var origin = new Vector2(x, y);
                        AddTriangle(origin + a, origin + b, origin + new Vector2(0.5f, 0.5f),
                            TriangleColor(id, grid.GetZone(x, y, (Side)s)));
                    }

            for (int i = 0; i <= Size; i++)
            {
                AddLine(new Vector2(i, 0), new Vector2(i, Size), 0.03f, GridLine);
                AddLine(new Vector2(0, i), new Vector2(Size, i), 0.03f, GridLine);
            }

            foreach (Furniture f in grid.Furniture) AddFurnitureShape(f, FurnitureColor(f.Type));

            // Green or red outline of the item about to be placed.
            if (hovering && tool == Tool.Furniture && px >= 0f && py >= 0f && px < Size && py < Size
                && FurnitureRules.At(grid, (int)px, (int)py) == null)
            {
                var ghost = new Furniture(furnitureType, (int)px, (int)py, rotation);
                AddFurnitureShape(ghost, FurnitureRules.WhyNot(grid, rooms, ghost) == null
                    ? new Color(0.3f, 0.9f, 0.4f, 0.6f) : new Color(0.95f, 0.25f, 0.2f, 0.6f));
            }

            for (int x = 0; x < Size; x++)
                for (int y = 0; y <= Size; y++)
                    if (grid.HasHorizontalWall(x, y)) AddWall(new Edge(true, x, y));

            for (int x = 0; x <= Size; x++)
                for (int y = 0; y < Size; y++)
                    if (grid.HasVerticalWall(x, y)) AddWall(new Edge(false, x, y));

            for (int x = 0; x < Size; x++)
                for (int y = 0; y < Size; y++)
                {
                    Diagonal d = grid.GetDiagonal(x, y);
                    if (d == Diagonal.None) continue;
                    DiagonalEnds(x, y, d, out Vector2 from, out Vector2 to);
                    DrawWall(from, to, grid.GetDiagonalOpening(x, y));
                }

            // Highlight what a click here would affect.
            if (hovering && (tool == Tool.Door || tool == Tool.Window))
            {
                Edge e = EdgePicker.Nearest(grid, px, py);
                if (EdgePicker.PrefersDiagonal(grid, px, py))
                {
                    DiagonalEnds((int)px, (int)py, grid.GetDiagonal((int)px, (int)py),
                        out Vector2 from, out Vector2 to);
                    AddLine(from, to, 0.16f, Preview);
                }
                else if (grid.HasWall(e)) AddEdge(e, Preview);
            }
            else if (hovering && tool == Tool.Wall && stroke == null)
            {
                if (WallStroke.PicksDiagonal(grid, px, py))
                {
                    int x = (int)px, y = (int)py;
                    if (grid.GetDiagonal(x, y) == Diagonal.Slash)
                        AddLine(new Vector2(x, y + 1), new Vector2(x + 1, y), 0.12f, Preview);
                    else
                        AddLine(new Vector2(x, y), new Vector2(x + 1, y + 1), 0.12f, Preview);
                }
                else AddEdge(EdgePicker.Nearest(grid, px, py), Preview);
            }

            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices, 0);
        }

        private void AddWall(Edge e)
        {
            var from = new Vector2(e.X, e.Y);
            Vector2 to = from + (e.Horizontal ? Vector2.right : Vector2.up);
            DrawWall(from, to, grid.GetOpening(e));
        }

        private static void DiagonalEnds(int x, int y, Diagonal d, out Vector2 from, out Vector2 to)
        {
            bool slash = d == Diagonal.Slash;
            from = new Vector2(x, slash ? y : y + 1);
            to = new Vector2(x + 1, slash ? y + 1 : y);
        }

        // Works for straight and diagonal wall pieces.
        private void DrawWall(Vector2 from, Vector2 to, Opening opening)
        {
            Vector2 step = to - from;

            if (opening == Opening.Door)
            {
                // Short wall ends with a door panel between them.
                AddLine(from, from + step * 0.07f, 0.16f, Wall);
                AddLine(from + step * 0.93f, to, 0.16f, Wall);
                AddLine(from + step * 0.2f, from + step * 0.8f, 0.1f, DoorColor);
                return;
            }

            AddLine(from, to, 0.16f, Wall);
            if (opening == Opening.Window)
                AddLine(from + step * 0.15f, from + step * 0.85f, 0.08f, Glass);
        }

        private void AddEdge(Edge e, Color color)
        {
            var from = new Vector2(e.X, e.Y);
            Vector2 to = from + (e.Horizontal ? Vector2.right : Vector2.up);
            AddLine(from, to, 0.16f, color);
        }

        private void AddLine(Vector2 from, Vector2 to, float width, Color color)
        {
            Vector2 along = (to - from).normalized * (width / 2f);
            var across = new Vector2(-along.y, along.x);
            Vector2 a = from - along + across, b = to + along + across;
            Vector2 c = to + along - across, d = from - along - across;
            AddTriangle(a, b, c, color);
            AddTriangle(a, c, d, color);
        }

        private void AddTriangle(Vector2 a, Vector2 b, Vector2 c, Color color)
        {
            AddVertex(a, color);
            AddVertex(b, color);
            AddVertex(c, color);
        }

        private void AddVertex(Vector2 p, Color color)
        {
            indices.Add(vertices.Count);
            vertices.Add(new Vector3(p.x, 0f, p.y));
            colors.Add(color);
        }

        private void DrawLabel(Vector2 point, string text)
        {
            Vector3 s = view.WorldToScreenPoint(new Vector3(point.x, 0f, point.y));
            GUI.Label(new Rect(s.x - 80, Screen.height - s.y - 11, 160, 22), text, labelStyle);
        }

        private void OnGUI()
        {
            if (labelStyle == null)
                labelStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontStyle = FontStyle.Bold
                };

            string toolName = tool == Tool.Zone ? "Zone: " + zoneType + " (Tab to change)"
                : tool == Tool.Room ? "Room class: " + ClassName(roomClass) + " (Tab to change)"
                : tool == Tool.Apartment ? "Apartment " + apartment + "  (Tab: next, N: new, Delete: remove)"
                : tool == Tool.Furniture ? "Furniture: " + furnitureType + "  (Tab: next, R: rotate)"
                : tool.ToString();
            GUI.Label(new Rect(10, 10, 900, 22),
                "Tool: " + toolName + "   |   1 wall   2 door   3 window   4 zone   5 room class   6 apartment   7 furniture");
            GUI.Label(new Rect(10, 30, 900, 22),
                "Left: place  |  Right: remove  |  Wheel: zoom / drag  |  F: reset view  |  C: clear  |  F5: save  |  F9: load");
            if (Time.unscaledTime < messageUntil)
                GUI.Label(new Rect(10, 50, 900, 22), message);

            if (tool == Tool.Apartment)
                for (int i = 0; i < apartmentLines.Count; i++)
                    GUI.Label(new Rect(Screen.width - 290, 70 + i * 20, 280, 22), apartmentLines[i]);

            // Furniture names are shown while furnishing; room labels would cover them.
            if (tool == Tool.Furniture)
            {
                Color normal = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, 0.5f);
                for (int i = 0; i < rooms.Rooms.Count; i++)
                {
                    RoomClass c = grid.Classes.Get(rooms, i);
                    if (c != RoomClass.None) DrawLabel(labelPoints[i], ClassName(c));
                }
                GUI.color = normal;

                foreach (Furniture f in grid.Furniture)
                    DrawLabel(new Vector2(f.X + f.Width / 2f, f.Y + f.Depth / 2f), f.Type.ToString());
                return;
            }

            // Zone tool shows zone names; other tools show room areas.
            if (tool == Tool.Zone)
                foreach (ZoneLabel zone in zoneLabels) DrawLabel(zone.Point, zone.Text);
            else
                for (int i = 0; i < rooms.Rooms.Count; i++)
                {
                    RoomClass c = grid.Classes.Get(rooms, i);
                    string name = c == RoomClass.None ? "" : ClassName(c) + " ";
                    if (tool == Tool.Apartment)
                        foreach (int id in Owners(i)) name = "#" + id + " " + name;
                    DrawLabel(labelPoints[i], name + rooms.Rooms[i].Area.ToString("0.#") + " m²");
                }
        }
    }
}
