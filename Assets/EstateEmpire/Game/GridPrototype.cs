using System.Collections.Generic;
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
        private const int Size = 20;
        private const float ClickMargin = 0.3f;
        private const float MaxZoom = 5f;

        private static readonly Color Background = new Color(0.12f, 0.13f, 0.15f);
        private static readonly Color Floor = new Color(0.22f, 0.24f, 0.27f);
        private static readonly Color GridLine = new Color(0.36f, 0.38f, 0.42f);
        private static readonly Color Wall = new Color(0.97f, 0.97f, 0.95f);
        private static readonly Color Preview = new Color(1f, 0.85f, 0.2f, 0.7f);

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
        private WallStroke stroke;
        private bool strokeErases;
        private float zoom = 1f;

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
                if (Keyboard.current.cKey.wasPressedThisFrame)
                {
                    stroke = null;
                    grid = new FloorGrid(Size, Size);
                    Detect();
                }
                if (Keyboard.current.fKey.wasPressedThisFrame) ResetView();
            }

            Mouse mouse = Mouse.current;
            if (mouse == null) return;

            MoveCamera(mouse);

            Vector2 point = WorldPoint(mouse.position.ReadValue());
            float px = point.x, py = point.y;
            bool inside = px > -ClickMargin && px < Size + ClickMargin
                       && py > -ClickMargin && py < Size + ClickMargin;

            HandleStroke(mouse, px, py, inside);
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
                return;
            }

            stroke.Extend(px, py);
            Detect();

            var button = strokeErases ? mouse.rightButton : mouse.leftButton;
            if (!button.isPressed) stroke = null;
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

        private void Detect()
        {
            rooms = RoomDetector.Detect(grid);
            FindLabelPoints();
        }

        // Each label sits on the room's own triangle closest to its average position,
        // so it stays inside L-shaped and ring-shaped rooms.
        private void FindLabelPoints()
        {
            var points = new List<Vector2>[rooms.Rooms.Count];
            for (int i = 0; i < points.Length; i++) points[i] = new List<Vector2>();

            for (int x = 0; x < Size; x++)
                for (int y = 0; y < Size; y++)
                    for (int s = 0; s < 4; s++)
                    {
                        int id = rooms.RoomIndexAt(x, y, (Side)s);
                        if (id < 0) continue;
                        Corners((Side)s, out Vector2 a, out Vector2 b);
                        Vector2 centre = (a + b + new Vector2(0.5f, 0.5f)) / 3f;
                        points[id].Add(new Vector2(x, y) + centre);
                    }

            labelPoints = new Vector2[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                Vector2 average = Vector2.zero;
                foreach (Vector2 p in points[i]) average += p;
                average /= points[i].Count;

                Vector2 best = points[i][0];
                foreach (Vector2 p in points[i])
                    if ((p - average).sqrMagnitude < (best - average).sqrMagnitude) best = p;
                labelPoints[i] = best;
            }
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
                            id < 0 ? Floor : RoomColor(id));
                    }

            for (int i = 0; i <= Size; i++)
            {
                AddLine(new Vector2(i, 0), new Vector2(i, Size), 0.03f, GridLine);
                AddLine(new Vector2(0, i), new Vector2(Size, i), 0.03f, GridLine);
            }

            for (int x = 0; x < Size; x++)
                for (int y = 0; y <= Size; y++)
                    if (grid.HasHorizontalWall(x, y)) AddEdge(new Edge(true, x, y), Wall);

            for (int x = 0; x <= Size; x++)
                for (int y = 0; y < Size; y++)
                    if (grid.HasVerticalWall(x, y)) AddEdge(new Edge(false, x, y), Wall);

            for (int x = 0; x < Size; x++)
                for (int y = 0; y < Size; y++)
                {
                    Diagonal d = grid.GetDiagonal(x, y);
                    if (d == Diagonal.Slash)
                        AddLine(new Vector2(x, y), new Vector2(x + 1, y + 1), 0.16f, Wall);
                    else if (d == Diagonal.Backslash)
                        AddLine(new Vector2(x, y + 1), new Vector2(x + 1, y), 0.16f, Wall);
                }

            // Highlight what a click here would affect.
            if (hovering && stroke == null)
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

        private void OnGUI()
        {
            if (labelStyle == null)
                labelStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontStyle = FontStyle.Bold
                };

            GUI.Label(new Rect(10, 10, 900, 22),
                "Left: build (edge = wall, middle = diagonal)  |  Right: erase  |  Wheel: zoom / drag  |  F: reset  |  C: clear");

            for (int i = 0; i < rooms.Rooms.Count; i++)
            {
                Vector3 s = view.WorldToScreenPoint(new Vector3(labelPoints[i].x, 0f, labelPoints[i].y));
                GUI.Label(new Rect(s.x - 40, Screen.height - s.y - 11, 80, 22),
                    rooms.Rooms[i].Area.ToString("0.#") + " m²", labelStyle);
            }
        }
    }
}
