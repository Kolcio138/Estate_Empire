using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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
    public partial class GridPrototype : MonoBehaviour
    {
        private enum Tool { Wall, Door, Window, Zone, Room, Apartment, Furniture, View, Blueprint }

        private struct ZoneLabel
        {
            public Vector2 Point;
            public string Text;
        }

        private const int Size = 35;
        private const int SandboxMoney = 100000; // so whole floors can be designed
        private const float ClickMargin = 0.3f;
        private const float MaxZoom = 5f;
        private const float PanelWidth = 300f;

        private static readonly Color Background = new Color(0.12f, 0.13f, 0.15f);
        private static readonly Color Floor = new Color(0.22f, 0.24f, 0.27f);
        private static readonly Color GridLine = new Color(0.36f, 0.38f, 0.42f);
        private static readonly Color Wall = new Color(0.97f, 0.97f, 0.95f);
        private static readonly Color HallTint = new Color(0.95f, 0.75f, 0.35f);
        private static readonly Color Preview = new Color(1f, 0.85f, 0.2f, 0.7f);

        private static readonly Color DoorColor = new Color(0.72f, 0.46f, 0.22f);
        private static readonly Color Glass = new Color(0.35f, 0.75f, 1f);

        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<Color> colors = new List<Color>();
        private readonly List<int> indices = new List<int>();

        // One entry per floor. Free Build has a single one.
        private FloorGrid[] floors;
        private RoomMap[] floorRooms;
        private TenantWalkers[] floorWalkers;
        private int level; // the floor being looked at, 0 is the ground floor
        private FloorGrid grid { get => floors[level]; set => floors[level] = value; }
        private RoomMap rooms { get => floorRooms[level]; set => floorRooms[level] = value; }
        private TenantWalkers walkers => floorWalkers[level];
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
        private Tool tool = Tool.View;
        private Tool lastBuildTool = Tool.Wall;
        private static readonly int[] Speeds = { 1, 3, 7, 15 };
        private static readonly FurnitureType[] ForSale = // everything except junk
        {
            FurnitureType.Bed, FurnitureType.Sofa, FurnitureType.TV, FurnitureType.Table, FurnitureType.Chair,
            FurnitureType.Bench, FurnitureType.Coffee, FurnitureType.Toilet, FurnitureType.Shower,
            FurnitureType.Stove, FurnitureType.Fridge, FurnitureType.Counter
        };
        private int speed; // index into Speeds
        private GUIContent[] speedButtons;
        // The green "^amount" beside the money, shown after earning.
        private const float GainHold = 0.5f, GainFade = 2.5f; // real seconds
        private Tenancy gainSource; // whose money is being watched
        private int lastMoney, gain;
        private float gainTime;
        private GUIStyle gainStyle;
        // A click in the panel that changes what the panel shows, done after drawing it.
        private System.Action afterPanel;
        private static Color WorkerColor => new Color(0.95f, 0.25f, 0.75f); // pink
        private static readonly Color Broken = new Color(0.95f, 0.15f, 0.15f);
        private TenantChatter chatter = new TenantChatter();
        private bool career = true;
        private readonly HashSet<int> owned = new HashSet<int>();
        // Main menu
        private bool menuOpen = true, settingsOpen, started;
        private string savedState; // as last saved or loaded, to spot unsaved progress
        private string confirming;

        // Unowned apartments have neighbours, who are only for show.
        private IEnumerable<int> Neighbours =>
            career ? floors.SelectMany(Apartments.Ids).Where(id => !owned.Contains(id)) : Enumerable.Empty<int>();

        private int LevelOf(int id) => career ? Career.FloorOf(id) : 0;
        private FloorGrid GridOf(int id) => floors[LevelOf(id)];
        private bool CornerBuilt => career && Career.HasCorner(floors[0]);
        private float confirmUntil;
        private int tenantShown; // apartment of the tenant on the info card, 0 for none
        private static readonly Rect CardArea = new Rect(10, TopBar + 40, 270, 480);
        private readonly HashSet<string> collapsed = new HashSet<string>(); // closed sections
        private int activeGroup; // the group being filled by clicking, 0 for none
        private int pendingMove; // apartment waiting for "are you sure?"
        private int applicantsFor; // apartment whose applicant box is open, 0 for none
        private Dictionary<int, Disturbance> noise = new Dictionary<int, Disturbance>();
        private const float NoiseRefresh = 1f; // real seconds between recounts
        private float noiseAge = NoiseRefresh;
        private bool showNoise;
        private List<Visit> visits = new List<Visit>();
        private float visitTalk; // real seconds the current visit chat has run
        private int talkingGuest;
        // Dragging a rectangle over rooms to make a new unit.
        private bool unitDragging;
        private Vector2 unitFrom, unitTo;
        private readonly HashSet<int> unitRooms = new HashSet<int>(); // what would be taken
        private static readonly Color DragBlue = new Color(0.25f, 0.55f, 1f, 0.3f);
        private static readonly Color GroupTint = new Color(0.75f, 0.45f, 0.95f);
        private const float TopBar = 40f;
        private const float BottomBar = 102f; // tools, and up to two rows of choices
        private Zone zoneType = Zone.Kitchen;
        private RoomClass roomClass = RoomClass.Bedroom;
        private int apartment = 1; // the one being edited
        private FurnitureType furnitureType = FurnitureType.Bed;
        private int rotation;
        private Furniture held; // being dragged; stays on the grid until dropped
        private int grabX, grabY, heldRotation;
        private readonly HashSet<int> complete = new HashSet<int>();
        private readonly List<int> apartmentIds = new List<int>();
        private readonly List<string> selectedProblems = new List<string>();
        private Tenancy tenancy = new Tenancy();
        private string beforeEdit;
        private float dayTimer; // seconds since midnight
        private static readonly Color Night = new Color(0.4f, 0.45f, 0.7f); // multiplies every colour
        private Color light = Color.white;
        private bool paused;
        private Vector2 focus = new Vector2(Size / 2f, Size / 2f);
        private Vector2 panelScroll;
        private bool saleTab; // which apartment list the panel shows
        private int pendingTab = -1;
        private int pendingLevel = -1; // floor button clicked, applied on the next update
        private bool consoleOpen; // the cheat console, opened with the ` key
        private string consoleText = "";
        private GUIStyle titleStyle;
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

            NewGame();
            LoadBlueprints();
        }

        private void NewGame()
        {
            stroke = null;
            zoneStroke = null;
            beforeEdit = null;
            tenantShown = 0;
            activeGroup = pendingMove = applicantsFor = 0;
            unitDragging = false;
            UseFloors(career ? Career.AllFloors() : new[] { new FloorGrid(Size, Size) });
            tenancy = career ? new Tenancy(Career.StartMoney) : new Tenancy(SandboxMoney);
            owned.Clear();
            if (career) owned.Add(Career.FirstApartment);
            apartment = career ? Career.FirstApartment : 1;
            saleTab = false;
            panelScroll = Vector2.zero;
            dayTimer = GameClock.SecondsAt(GameClock.StartHour);
            tool = Tool.View;
            lastBuildTool = career ? Tool.Furniture : Tool.Wall;
            DetectAll();
            savedState = State();
        }

        private void OnDestroy()
        {
            Destroy(mesh);
            Destroy(material);
        }

        private void Update()
        {
            bool escape = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
            if (menuOpen)
            {
                if (escape && settingsOpen) settingsOpen = false;
                else if (escape && started) menuOpen = false;
                return; // the game is paused behind the menu
            }
            if (UpdateConsole(escape)) escape = false;
            // The applicant box closes by itself once it no longer applies.
            if (applicantsFor == 0) previews.Clear();
            if (applicantsFor != 0 && (escape || tool != Tool.View || applicantsFor != apartment
                || activeGroup != 0 || tenancy.IsOccupied(applicantsFor)))
            {
                applicantsFor = 0;
                escape = false;
            }
            if (escape && stroke == null && zoneStroke == null)
            {
                OpenMenu();
                return;
            }

            if (pendingLevel >= 0)
            {
                SetLevel(pendingLevel);
                pendingLevel = -1;
            }

            noiseAge += Time.unscaledDeltaTime;
            if (noiseAge >= NoiseRefresh)
            {
                RecountDay();
                noiseAge = 0f;
            }

            RefreshAfterLeases();

            float gameTime = paused || applicantsFor != 0 ? 0f : Time.deltaTime * Speeds[speed];
            dayTimer += gameTime;
            if (dayTimer >= GameClock.SecondsPerDay && stroke == null && zoneStroke == null)
            {
                dayTimer -= GameClock.SecondsPerDay; // midnight
                if ((tenancy.Day % Calendar.DaysPerMonth) == 0 // tomorrow starts a month
                    && floors.SelectMany(Apartments.Ids).Any(id => (!career || owned.Contains(id))
                        && !tenancy.IsOccupied(id) && complete.Contains(id)))
                    Show("New month: new applicants for your vacant apartments");
                var names = tenancy.Occupied.ToDictionary(id => id, id => tenancy.Tenant(id).Name);
                // Worked out before the day turns, while every routine is consistent.
                RecountDay();
                tenancy.NextDay(ScoreOf, out List<int> left, out List<int> finished);
                noiseAge = float.MaxValue;
                foreach (int id in left)
                    Show(names[id] + " was unhappy and left apartment " + id);
                foreach (int id in finished)
                    Show(names[id] + "'s stay in apartment " + id + " is over");

                tenancy.UpdateRepairs(GridOf,
                    floors.SelectMany(Apartments.Ids).Where(id => !career || owned.Contains(id)).ToList(),
                    out var broke, out var repaired);
                foreach (var (id, type) in broke)
                    if (!tenancy.AutoRepairs(id) || tenancy.IsBroken(id, type))
                        Show("Apartment " + id + ": the " + type.ToString().ToLower() + " broke");
                foreach (var (id, type) in repaired)
                    Show("Apartment " + id + ": " + type.ToString().ToLower() + " repaired for "
                        + Tenancy.RepairCost(type));
            }

            // Whoever has moved out, for any reason, takes their things along.
            Belongings.Sweep(floors, tenancy);

            List<int> home = tenancy.Occupied.Concat(Neighbours).ToList();
            float hour = GameClock.Hour(dayTimer);
            ClimbStairs((int)hour);
            List<int> bodies = home.SelectMany(Bodies).ToList();
            var where = bodies.ToDictionary(key => key, key => WalkerFloor(key));
            for (int f = 0; f < floors.Length; f++)
                floorWalkers[f].Update(floors[f], floorRooms[f],
                    bodies.Where(key => where[key] == f).ToList(),
                    id => RoutineOf(id).IsAway(hour), gameTime, ExitFrom(f), career && f == 0 || !career,
                    key => Routed(key, (int)hour, f));
            ServeCustomers((int)hour, gameTime);
            home.RemoveAll(id => LevelOf(id) != level); // only this floor is drawn
            // Only people who are in the building can talk.
            home.RemoveAll(id => !walkers.TryGetPosition(id, out _));
            // Real seconds, so bubbles stay readable at 3x speed.
            if (walkers.Talking(out int one, out int other, out float seconds))
                chatter.Converse(one, other, seconds);
            else if (VisitTalk(out int guest, out int host, paused ? 0f : Time.deltaTime))
                chatter.Converse(guest, host, visitTalk);
            else
            {
                chatter.EndConversation();
                chatter.Update(grid, tenancy, home, complete, paused ? 0f : Time.deltaTime,
                    id => Disturbed(id).Culprit);
            }

            // Remember the plan as it was, in case an edit touches an occupied apartment.
            bool clicked = Mouse.current != null && (Mouse.current.leftButton.wasPressedThisFrame
                || Mouse.current.rightButton.wasPressedThisFrame);
            bool deleting = !consoleOpen && tool != Tool.View && Keyboard.current != null && Keyboard.current.deleteKey.wasPressedThisFrame;
            if (stroke == null && zoneStroke == null && (clicked || deleting))
                beforeEdit = FloorPlanFile.Write(grid);

            // Typing in the console must not trigger the game's shortcuts.
            if (Keyboard.current != null && !consoleOpen)
            {
                if (stroke == null && zoneStroke == null
                    && Keyboard.current.bKey.wasPressedThisFrame) ToggleBuild();
                if (stroke == null && zoneStroke == null && tool != Tool.View)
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
                        {
                        if (held != null) heldRotation = (heldRotation + 1) % 4;
                        else rotation = (rotation + 1) % 4;
                    }
                    if (Keyboard.current.digit8Key.wasPressedThisFrame) tool = Tool.Blueprint;
                    if (tool == Tool.Blueprint && Keyboard.current.rKey.wasPressedThisFrame) TurnStamp();
                    if (tool == Tool.Blueprint && Keyboard.current.mKey.wasPressedThisFrame) MirrorStamp();
                    if (Keyboard.current.tabKey.wasPressedThisFrame)
                    {
                        if (tool == Tool.Furniture)
                            furnitureType = ForSale[(System.Array.IndexOf(ForSale, furnitureType) + 1) % ForSale.Length];
                        if (tool == Tool.Zone) zoneType = (Zone)((int)zoneType % 3 + 1);
                        if (tool == Tool.Room) roomClass = (RoomClass)((int)roomClass % 4 + 1);
                    }
                }
                // Speeds. In build mode the number keys pick tools instead.
                if (tool == Tool.View)
                {
                    if (Keyboard.current.digit1Key.wasPressedThisFrame) SetSpeed(0);
                    if (Keyboard.current.digit2Key.wasPressedThisFrame) SetSpeed(1);
                    if (Keyboard.current.digit3Key.wasPressedThisFrame) SetSpeed(2);
                    if (Keyboard.current.digit4Key.wasPressedThisFrame) SetSpeed(3);
                }
                if (Keyboard.current.spaceKey.wasPressedThisFrame) paused = !paused;
                if (Keyboard.current.nKey.wasPressedThisFrame && tool != Tool.Apartment) showNoise = !showNoise;
                if (Keyboard.current.fKey.wasPressedThisFrame) ResetView();
                if (Keyboard.current.pageUpKey.wasPressedThisFrame) SetLevel(level + 1);
                if (Keyboard.current.pageDownKey.wasPressedThisFrame) SetLevel(level - 1);
                if (stroke == null && zoneStroke == null)
                {
                    if (Keyboard.current.f5Key.wasPressedThisFrame) Save();
                    if (Keyboard.current.f9Key.wasPressedThisFrame) Load();
                }
            }

            // Apartments are fixed in the career building.
            if (career && tool == Tool.Apartment) tool = Tool.View;
            if (tool != Tool.Apartment) unitDragging = false;
            if (tool != Tool.View && activeGroup != 0) StopGrouping();

            Mouse mouse = Mouse.current;
            if (mouse == null) return;

            MoveCamera(mouse);
            UpdateHover(mouse);
            if (held != null && (tool != Tool.Furniture || !grid.Furniture.Contains(held))) held = null;

            // Clicks on the side panel must not reach the floor plan.
            Vector2 at = mouse.position.ReadValue(); // y is measured from the bottom
            if (stroke == null && zoneStroke == null
                && (at.x > Screen.width - PanelWidth || at.y > Screen.height - TopBar
                    || (tool != Tool.View && at.y < BottomBar)))
            {
                unitDragging = false;
                if (!mouse.leftButton.isPressed) held = null; // let go off the plan: put it back
                Redraw(false, 0f, 0f);
                return;
            }

            if (tenantShown != 0 && (tool != Tool.View || !tenancy.IsOccupied(tenantShown)))
                tenantShown = 0;
            if (tenantShown != 0 && CardArea.Contains(new Vector2(at.x, Screen.height - at.y)))
            {
                Redraw(false, 0f, 0f);
                return;
            }

            if (DateArea.Contains(new Vector2(at.x, Screen.height - at.y))
                || career && FloorArea.Contains(new Vector2(at.x, Screen.height - at.y))
                || NoiseArea.Contains(new Vector2(at.x, Screen.height - at.y))
                || showNoise && LegendArea.Contains(new Vector2(at.x, Screen.height - at.y)))
            {
                Redraw(false, 0f, 0f);
                return;
            }

            // Nothing on the map reacts while a box is open over it.
            if (pendingMove != 0 || applicantsFor != 0)
            {
                Redraw(false, 0f, 0f);
                return;
            }

            Vector2 point = WorldPoint(mouse.position.ReadValue());
            float px = point.x, py = point.y;
            bool inside = px > -ClickMargin && px < Size + ClickMargin
                       && py > -ClickMargin && py < Size + ClickMargin;

            if (tool == Tool.View) HandleView(mouse, px, py);
            else if (tool == Tool.Wall) HandleStroke(mouse, px, py, inside);
            else if (tool == Tool.Zone) HandleZone(mouse, px, py, inside);
            else if (tool == Tool.Room) HandleRoomClass(mouse, px, py);
            else if (tool == Tool.Apartment) HandleApartment(mouse, px, py);
            else if (tool == Tool.Furniture) HandleFurniture(mouse, px, py);
            else if (tool == Tool.Blueprint) HandleBlueprint(mouse, px, py, inside);
            else HandleOpening(mouse, px, py, inside);
            Redraw(inside, px, py);
        }

        // For panel buttons whose result only shows outside build mode.
        private void LeaveBuildMode()
        {
            if (tool != Tool.View) ToggleBuild();
        }

        private void ToggleBuild()
        {
            if (tool == Tool.View) tool = lastBuildTool;
            else
            {
                lastBuildTool = tool;
                tool = Tool.View;
            }
        }

        // Outside build mode a click only selects an apartment.
        private void HandleView(Mouse mouse, float px, float py)
        {
            if (!mouse.leftButton.wasPressedThisFrame) return;
            if (activeGroup != 0)
            {
                int clicked = RoomAt(px, py);
                if (clicked < 0) return;
                List<int> units = Apartments.InRoom(grid, rooms, clicked);
                if (units.Count == 0) return;
                apartment = units[0];
                ShowTabOfSelected();
                UpdateApartments(false);
                AddToActiveGroup(apartment);
                return;
            }
            tenantShown = TenantWalkers.Unit(walkers.TenantAt(new Vector2(px, py)));
            if (tenantShown != 0)
            {
                apartment = tenantShown;
                ShowTabOfSelected();
                UpdateApartments(false);
                return;
            }
            int room = RoomAt(px, py);
            if (room < 0) return;
            List<int> ids = Apartments.InRoom(grid, rooms, room);
            if (ids.Count == 0) return;
            apartment = ids[0];
            ShowTabOfSelected();
            UpdateApartments(false);
        }

        private void ShowTabOfSelected() => saleTab = career && !owned.Contains(apartment);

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
            if (held != null)
            {
                if (!mouse.leftButton.isPressed) Drop(px, py);
                return;
            }
            if (px < 0f || py < 0f || px >= Size || py >= Size) return;
            int x = (int)px, y = (int)py;

            if (mouse.leftButton.wasPressedThisFrame)
            {
                Furniture under = FurnitureRules.At(grid, x, y);
                if (under != null)
                {
                    held = under;
                    grabX = x - under.X;
                    grabY = y - under.Y;
                    heldRotation = under.Rotation;
                    return;
                }
                Furniture item = NewItem(x, y);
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

        // A chair placed beside a table turns to face it.
        private Furniture NewItem(int x, int y) => Turned(new Furniture(furnitureType, x, y, rotation));

        // Seats face a TV they stand in front of; a chair beside a table faces the table.
        private Furniture Turned(Furniture item)
        {
            int facing = Television.SeatRotation(grid, item.Type, item.X, item.Y, item.Rotation);
            if (item.Type == FurnitureType.Chair)
                facing = FurnitureRules.ChairRotation(grid, item.X, item.Y, facing);
            return new Furniture(item.Type, item.X, item.Y, facing);
        }

        // Where the dragged item would land, keeping the grabbed square under the cursor.
        private Furniture Dragged(float px, float py)
        {
            var turned = new Furniture(held.Type, 0, 0, heldRotation);
            return new Furniture(held.Type,
                Mathf.FloorToInt(px) - Mathf.Min(grabX, turned.Width - 1),
                Mathf.FloorToInt(py) - Mathf.Min(grabY, turned.Depth - 1), heldRotation);
        }

        // Moving is free. An impossible move leaves the item where it was.
        private void Drop(float px, float py)
        {
            Furniture old = held, moved = Turned(Dragged(px, py));
            held = null;
            if (moved.X == old.X && moved.Y == old.Y && moved.Rotation == old.Rotation) return;

            beforeEdit = FloorPlanFile.Write(grid);
            grid.RemoveFurniture(old);
            string reason = FurnitureRules.WhyNot(grid, rooms, moved);
            if (reason != null)
            {
                grid.AddFurniture(old);
                Show(reason);
                return;
            }
            grid.AddFurniture(moved);
            CommitEdit(true);
        }

        // Left click adds or removes the room under the cursor.
        private void HandleApartment(Mouse mouse, float px, float py)
        {
            if (mouse.leftButton.wasPressedThisFrame)
            {
                unitDragging = true;
                unitFrom = unitTo = new Vector2(px, py);
                unitRooms.Clear();
                return;
            }
            if (!unitDragging) return;
            if (mouse.rightButton.wasPressedThisFrame)
            {
                unitDragging = false;
                return;
            }

            unitTo = new Vector2(px, py);
            bool dragged = Vector2.Distance(unitFrom, unitTo) > ClickMargin;
            unitRooms.Clear();
            if (dragged)
                unitRooms.UnionWith(Apartments.FreeRoomsTouching(grid, rooms, unitFrom.x, unitFrom.y, px, py));
            if (mouse.leftButton.isPressed) return;

            unitDragging = false;
            if (dragged)
            {
                int made = Apartments.Create(grid, rooms, unitRooms.ToList());
                if (made == 0)
                {
                    Show("No free rooms there");
                    return;
                }
                apartment = made;
                CommitEdit();
                return;
            }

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
                if (tenancy.IsOccupied(apartment)) Show("End the lease before removing it");
                else
                {
                    Apartments.Delete(grid, apartment);
                    tenancy.Forget(apartment);
                    complete.Remove(apartment);
                    UpdateApartments(false);
                }
            }
        }

        private List<int> Owners(int room)
        {
            if (!owners.TryGetValue(room, out List<int> ids))
                owners[room] = ids = Apartments.InRoom(grid, rooms, room);
            return ids;
        }

        private void CommitEdit(bool isMove = false)
        {
            int removed = FurnitureRules.RemoveCrossed(grid);
            if (removed > 0) Show("Removed furniture crossed by a wall: " + removed);
            grid.Classes.Prune(rooms);
            Apartments.Normalize(grid, rooms);
            FloorGrid before = beforeEdit == null ? null : FloorPlanFile.Read(beforeEdit);
            string refusal = before == null ? null : Refusal(before, grid, rooms);
            if (refusal == null && before != null && !isMove)
            {
                int cost = Costs.OfChange(before, grid);
                if (!tenancy.TrySpend(cost)) refusal = "Not enough money: that costs " + cost;
                else if (cost > 0) Show("Spent " + cost);
                else if (cost < 0) Show("Refunded " + -cost);
            }
            if (refusal != null)
            {
                grid = FloorPlanFile.Read(beforeEdit);
                Detect();
                UpdateApartments(false);
                Show(refusal);
                return;
            }
            tenancy.PruneBroken(grid);
            stampVersion++; // the floor changed, so the preview is stale
            FindLabelPoints();
            UpdateApartments(true);
        }

        // Why an edit of this floor is not allowed, or null. Money is checked separately.
        private string Refusal(FloorGrid before, FloorGrid after, RoomMap afterRooms)
        {
            RoomMap oldRooms = RoomDetector.Detect(before);
            List<int> here = tenancy.Occupied.Where(i => LevelOf(i) == level).ToList();
            if (here.Any(id => LayoutLock.Fingerprint(before, oldRooms, id)
                    != LayoutLock.Fingerprint(after, afterRooms, id)))
                return "Occupied: end the lease before changing the layout";
            if (here.Any(id => !FurnitureRules.TenantKeepsFurniture(before, after, afterRooms, id,
                    tenancy.IsBusiness(id))))
                return "The tenant needs that: end the lease first";
            if (career && !Career.OnlyOwnChanged(before, after, owned, tenancy.CornerOwned && level == 0))
                return "You can only change your own apartment or common corner";
            return null;
        }

        // Rebuilds the status panel, and warns when an edit breaks a finished apartment.
        private void UpdateApartments(bool warn)
        {
            owners.Clear();
            apartmentIds.Clear();
            selectedProblems.Clear();
            var nowComplete = new HashSet<int>();
            List<int> ids = Apartments.Ids(grid);
            if (!ids.Contains(apartment)) ids.Add(apartment);
            ids.Sort();

            foreach (int id in ids)
            {
                List<string> problems = Apartments.Problems(grid, rooms, id, tenancy.IsBusiness(id));
                if (problems.Count == 0) nowComplete.Add(id);
                else if (warn && complete.Contains(id)) Show("Apartment " + id + " is no longer complete");

                apartmentIds.Add(id);
                if (id == apartment) selectedProblems.AddRange(problems);
            }

            complete.ExceptWith(ids); // other floors keep their status
            complete.UnionWith(nowComplete);
        }

        private void UseFloors(FloorGrid[] loaded)
        {
            floors = loaded;
            floorRooms = new RoomMap[floors.Length];
            floorWalkers = floors.Select(_ => new TenantWalkers()).ToArray();
            level = career ? Career.FloorOf(Career.FirstApartment) : 0;
        }

        // What counts as finished depends on who is in a unit, so recount when a café moves
        // in or out.
        private string businessesSeen = "";

        private void RefreshAfterLeases()
        {
            string now = string.Join(",", tenancy.Occupied.Where(tenancy.IsBusiness).OrderBy(i => i));
            if (now == businessesSeen) return;
            businessesSeen = now;

            int chosenLevel = level, chosen = apartment;
            for (level = 0; level < floors.Length; level++) UpdateApartments(false);
            level = chosenLevel;
            apartment = chosen;
            UpdateApartments(false);
        }

        // Finds the rooms and the finished apartments of every floor, ending on the ground floor.
        private void DetectAll()
        {
            previewKey = null;
            copying = copyDragging = false;
            complete.Clear();
            int ground = owned.Where(id => LevelOf(id) == 0).DefaultIfEmpty(1).Min();
            for (level = floors.Length - 1; level >= 0; level--)
            {
                // The selected apartment must be on the floor being checked.
                apartment = level == 0 ? ground : level * Career.ApartmentsPerFloor + 1;
                Detect();
                UpdateApartments(false);
            }
            level = 0;
        }

        // Where people on a floor come from and go to: outside below, the stairs above.
        private System.Func<Spot, bool> ExitFrom(int floor)
        {
            if (floor == 0) return s => floorRooms[0].RoomIndexAt(s.X, s.Y, s.Side) < 0;
            return s => floors[floor].Stairs.Contains((s.X, s.Y));
        }

        private void SetLevel(int wanted)
        {
            if (wanted < 0 || wanted >= floors.Length || wanted == level
                || stroke != null || zoneStroke != null) return;
            level = wanted;
            held = null;
            unitDragging = false;
            tenantShown = pendingMove = applicantsFor = 0;
            chatter = new TenantChatter();
            panelScroll = Vector2.zero;
            List<int> ids = Apartments.Ids(grid);
            List<int> mine = ids.Where(owned.Contains).ToList();
            apartment = mine.Count > 0 ? mine[0] : ids.Count > 0 ? ids[0] : 1;
            ShowTabOfSelected();
            FindLabelPoints();
            UpdateApartments(false);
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
            float freeAspect = Mathf.Max(0.2f, (view.pixelWidth - PanelWidth) / view.pixelHeight);
            view.orthographicSize = Mathf.Max(half, half / freeAspect) / zoom;
            PlaceCamera();
            Vector2 shift = before - WorldPoint(screen);

            if (mouse.middleButton.isPressed)
                shift -= mouse.delta.ReadValue() * (2f * view.orthographicSize / view.pixelHeight);

            focus.x = Mathf.Clamp(focus.x + shift.x, 0f, Size);
            focus.y = Mathf.Clamp(focus.y + shift.y, 0f, Size);
            PlaceCamera();
        }

        // The camera sits right of the focus point, so the plan stays clear of the panel.
        private void PlaceCamera()
        {
            float offset = PanelWidth * view.orthographicSize / view.pixelHeight;
            view.transform.position = new Vector3(focus.x + offset, 30f, focus.y);
        }

        private Vector2 WorldPoint(Vector2 screen)
        {
            Vector3 world = view.ScreenToWorldPoint(new Vector3(screen.x, screen.y, 30f));
            return new Vector2(world.x, world.z);
        }

        private void ResetView()
        {
            zoom = 1f;
            focus = new Vector2(Size / 2f, Size / 2f);
        }

        private string State() =>
            career ? CareerSave.Write(floors, tenancy, owned) : FloorPlanFile.Write(floors[0]);

        private static string CareerPath => Path.Combine(Application.persistentDataPath, "career.txt");

        private string CurrentPath => career ? CareerPath : SavePath;

        private static string SavePath =>
            Path.Combine(Application.persistentDataPath, "floorplan.txt");

        // Writes to a temporary file first, so a crash cannot leave a half-written save.
        // The previous save is kept as floorplan.txt.bak.
        private void Save()
        {
            try
            {
                string state = State();
                string temporary = CurrentPath + ".tmp";
                File.WriteAllText(temporary, state);
                if (File.Exists(CurrentPath)) File.Replace(temporary, CurrentPath, CurrentPath + ".bak");
                else File.Move(temporary, CurrentPath);
                savedState = state;
                Show("Saved");
                Debug.Log("Saved to " + CurrentPath);
            }
            catch (Exception e)
            {
                Show("Save failed, see the Console");
                Debug.LogException(e);
            }
        }

        // Nothing is replaced until the whole file has been read correctly.
        private bool Load()
        {
            try
            {
                if (!File.Exists(CurrentPath))
                {
                    Show("No save file yet. Press F5 first.");
                    return false;
                }

                string text = File.ReadAllText(CurrentPath);
                FloorGrid[] loaded;
                Tenancy money = new Tenancy(SandboxMoney);
                List<int> mine = null;
                if (career) CareerSave.Read(text, out loaded, out money, out mine);
                else loaded = new[] { FloorPlanFile.Read(text) };
                if (loaded.Any(f => f.Width != Size || f.Height != Size))
                    throw new FormatException("The saved grid has a different size.");

                UseFloors(loaded);
                tenancy = money;
                owned.Clear();
                if (mine != null) owned.UnionWith(mine);
                // Forget walkers, bubbles and half-finished actions from the old game.
                chatter = new TenantChatter();
                stroke = null;
                zoneStroke = null;
                beforeEdit = null;
                held = null;
                tenantShown = 0;
                activeGroup = pendingMove = applicantsFor = 0;
                unitDragging = false;
                dayTimer = GameClock.SecondsAt(GameClock.StartHour);
                saleTab = false;
                DetectAll();
                savedState = State();
                Show("Loaded");
                return true;
            }
            catch (Exception e)
            {
                Show("Load failed, see the Console");
                Debug.LogException(e);
                return false;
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
                case RoomClass.Cafe: return new Color(0.62f, 0.34f, 0.40f);
                default: return new Color(0.48f, 0.50f, 0.54f);
            }
        }

        private static string ClassName(RoomClass c) =>
            c == RoomClass.LivingRoom ? "Living room"
                : c == RoomClass.Cafe ? "Café" : c.ToString();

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
                case FurnitureType.Junk: return new Color(0.36f, 0.30f, 0.22f);
                case FurnitureType.DrumKit: return new Color(0.85f, 0.65f, 0.10f);
                case FurnitureType.StreamDesk: return new Color(0.55f, 0.20f, 0.75f);
                case FurnitureType.Speaker: return new Color(0.10f, 0.45f, 0.45f);
                case FurnitureType.Plants: return new Color(0.20f, 0.60f, 0.25f);
                case FurnitureType.TV: return new Color(0.16f, 0.22f, 0.34f);
                case FurnitureType.Counter: return new Color(0.62f, 0.36f, 0.18f);
                case FurnitureType.Bed: return new Color(0.75f, 0.30f, 0.35f);
                case FurnitureType.Sofa: return new Color(0.35f, 0.30f, 0.65f);
                case FurnitureType.Chair: return new Color(0.80f, 0.62f, 0.40f);
                case FurnitureType.Table: return new Color(0.60f, 0.42f, 0.25f);
                case FurnitureType.Bench: return new Color(0.45f, 0.55f, 0.30f);
                case FurnitureType.Coffee: return new Color(0.45f, 0.22f, 0.20f);
                case FurnitureType.Toilet: return new Color(0.92f, 0.94f, 0.96f);
                case FurnitureType.Shower: return new Color(0.55f, 0.82f, 0.95f);
                case FurnitureType.Stove: return new Color(0.20f, 0.20f, 0.22f);
                default: return new Color(0.70f, 0.74f, 0.78f);
            }
        }

        // A rectangle with a darker strip along its back, which shows the rotation.
        private void AddFurnitureShape(Furniture f, Color color)
        {
            // Chairs are small and tables have no back, so the two are easy to tell apart.
            float gap = f.Type == FurnitureType.Chair ? 0.24f : 0.12f;
            if (f.Type == FurnitureType.TV)
            {
                AddTV(f, color);
                return;
            }
            float x0 = f.X + gap, y0 = f.Y + gap, x1 = f.X + f.Width - gap, y1 = f.Y + f.Depth - gap;
            AddRect(x0, y0, x1, y1, color);

            const float back = 0.18f;
            var dark = new Color(color.r * 0.6f, color.g * 0.6f, color.b * 0.6f, color.a);
            if (f.Type == FurnitureType.Table) return;
            if (f.Type == FurnitureType.DrumKit || f.Type == FurnitureType.Plants)
            {
                // Two drums or two pots.
                float cx = (x0 + x1) / 2f, cy = (y0 + y1) / 2f;
                float dx = f.Width > f.Depth ? 0.4f : 0f, dy = f.Width > f.Depth ? 0f : 0.4f;
                if (f.Width == f.Depth) dx = 0.18f;
                AddCircle(new Vector2(cx - dx, cy - dy), 0.22f, dark);
                AddCircle(new Vector2(cx + dx, cy + dy), 0.22f, dark);
                return;
            }
            switch (f.Rotation)
            {
                case 0: AddRect(x0, y1 - back, x1, y1, dark); break;
                case 1: AddRect(x1 - back, y0, x1, y1, dark); break;
                case 2: AddRect(x0, y0, x1, y0 + back, dark); break;
                default: AddRect(x0, y0, x0 + back, y1, dark); break;
            }
        }

        // A thin screen near the back of its square, with a lit face.
        private void AddTV(Furniture f, Color color)
        {
            float x = f.X, y = f.Y;
            var lit = new Color(0.45f, 0.75f, 0.95f, color.a);
            switch (f.Rotation)
            {
                case 0: AddRect(x + 0.08f, y + 0.66f, x + 0.92f, y + 0.9f, color);
                    AddRect(x + 0.14f, y + 0.66f, x + 0.86f, y + 0.72f, lit); break;
                case 1: AddRect(x + 0.66f, y + 0.08f, x + 0.9f, y + 0.92f, color);
                    AddRect(x + 0.66f, y + 0.14f, x + 0.72f, y + 0.86f, lit); break;
                case 2: AddRect(x + 0.08f, y + 0.1f, x + 0.92f, y + 0.34f, color);
                    AddRect(x + 0.14f, y + 0.28f, x + 0.86f, y + 0.34f, lit); break;
                default: AddRect(x + 0.1f, y + 0.08f, x + 0.34f, y + 0.92f, color);
                    AddRect(x + 0.28f, y + 0.14f, x + 0.34f, y + 0.86f, lit); break;
            }
        }

        // While furnishing: where to put a seat for each TV. Green once there is one.
        private void DrawViewAreas(bool hovering, float px, float py)
        {
            List<Furniture> sets = grid.Furniture
                .Where(f => f.Type == FurnitureType.TV && (f != held || !hovering)).ToList();
            if (hovering && held != null && held.Type == FurnitureType.TV) sets.Add(Dragged(px, py));
            else if (hovering && held == null && furnitureType == FurnitureType.TV
                && px >= 0f && py >= 0f && px < Size && py < Size
                && FurnitureRules.At(grid, (int)px, (int)py) == null)
                sets.Add(NewItem((int)px, (int)py));

            foreach (Furniture tv in sets)
            {
                Color tint = Television.SeatFor(grid, tv) != null
                    ? new Color(0.3f, 0.9f, 0.4f, 0.35f) : new Color(0.3f, 0.65f, 1f, 0.4f);
                foreach (var (x, y) in Television.ViewArea(grid, tv))
                    AddRect(x + 0.06f, y + 0.06f, x + 0.94f, y + 0.94f, tint);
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
            if (tool == Tool.Apartment)
                return unitDragging && unitRooms.Contains(room)
                    ? Color.Lerp(ApartmentColor(Owners(room)), new Color(0.25f, 0.55f, 1f), 0.6f)
                    : ApartmentColor(Owners(room));
            if (tool != Tool.Zone)
            {
                RoomClass c = grid.Classes.Get(rooms, room);
                Color color = c == RoomClass.None ? UnclassifiedColor(room) : ClassColor(c);
                if (tool == Tool.View && Owners(room).Contains(apartment))
                    color = Color.Lerp(color, Color.white, 0.25f);
                if (tool == Tool.View && activeGroup != 0
                    && Owners(room).Any(id => tenancy.GroupOf(id) == activeGroup))
                    color = Color.Lerp(color, GroupTint, 0.6f);
                return color;
            }
            return zone == Zone.None ? new Color(0.48f, 0.50f, 0.54f) : ZoneColor(zone);
        }

        // Everything is one mesh; later triangles are drawn on top of earlier ones.
        private void Redraw(bool hovering, float px, float py)
        {
            vertices.Clear();
            colors.Clear();
            indices.Clear();
            // Building stays fully lit, so colours are easy to tell apart.
            light = tool == Tool.View
                ? Color.Lerp(Night, Color.white, GameClock.Daylight(GameClock.Hour(dayTimer)))
                : Color.white;
            view.backgroundColor = Background * light;

            if (career)
            {
                // Seen from an upper floor, the garden lies below and is dimmer.
                Color full = light;
                if (level > 0) light = new Color(full.r * 0.6f, full.g * 0.6f, full.b * 0.6f, full.a);
                Scenery.Draw(AddRect, AddCircle);
                light = full;
            }

            for (int x = 0; x < Size; x++)
                for (int y = 0; y < Size; y++)
                    for (int s = 0; s < 4; s++)
                    {
                        int id = rooms.RoomIndexAt(x, y, (Side)s);
                        if (career && id < 0) continue; // outside, where the garden shows
                        Corners((Side)s, out Vector2 a, out Vector2 b);
                        var origin = new Vector2(x, y);
                        Color color = TriangleColor(id, grid.GetZone(x, y, (Side)s));
                        // A light tint shows where common furniture can be placed.
                        if (career && level == 0 && tenancy.CornerOwned
                            && Career.InHallQuarter(grid, x, y, (Side)s))
                            color = Color.Lerp(color, HallTint, 0.18f);
                        AddTriangle(origin + a, origin + b, origin + new Vector2(0.5f, 0.5f), color);
                    }

            // The garden has no grid lines; in Free Build the whole plot does.
            for (int i = 0; i <= Size && !career; i++)
            {
                AddLine(new Vector2(i, 0), new Vector2(i, Size), 0.03f, GridLine);
                AddLine(new Vector2(0, i), new Vector2(Size, i), 0.03f, GridLine);
            }

            if (showNoise && tool != Tool.Zone) DrawNoiseOverlay();

            if (tool == Tool.Furniture) DrawViewAreas(hovering, px, py);

            foreach (var (x, y) in grid.Stairs) AddStairs(x, y);

            foreach (Furniture f in grid.Furniture)
                if (f != held || !hovering)
                    AddFurnitureShape(f, tenancy.IsBroken(grid.GetUnit(f.X, f.Y, Side.North), f.Type)
                        ? Broken : FurnitureColor(f.Type));

            // Green or red outline of the item about to be placed.
            if (hovering && held != null)
            {
                Furniture moved = Dragged(px, py);
                grid.RemoveFurniture(held);
                bool fits = FurnitureRules.WhyNot(grid, rooms, moved) == null;
                grid.AddFurniture(held);
                AddFurnitureShape(moved, fits
                    ? new Color(0.3f, 0.9f, 0.4f, 0.6f) : new Color(0.95f, 0.25f, 0.2f, 0.6f));
            }
            else if (hovering && tool == Tool.Furniture && px >= 0f && py >= 0f && px < Size && py < Size
                && FurnitureRules.At(grid, (int)px, (int)py) == null)
            {
                Furniture ghost = NewItem((int)px, (int)py);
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

            if (tenantShown != 0 && walkers.TryGetPosition(tenantShown, out Vector2 chosen))
                AddCircle(chosen, 0.48f, Preview);

            foreach (var walker in walkers.Positions)
            {
                Vector2 p = walker.Value;
                float alpha = walkers.Alpha(walker.Key);
                int unit = TenantWalkers.Unit(walker.Key);
                Color body = tenancy.IsBusiness(unit) ? WorkerColor
                    : career && !owned.Contains(unit)
                    ? new Color(0.55f, 0.65f, 0.8f) : new Color(1f, 0.55f, 0.35f);
                body.a = alpha;
                AddCircle(p, 0.33f, new Color(0.1f, 0.1f, 0.12f, alpha));
                AddCircle(p, 0.26f, body);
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

            if (tool == Tool.Blueprint && (hovering || copyDragging)) DrawBlueprintPreview(px, py);

            if (unitDragging && tool == Tool.Apartment)
                AddRect(Mathf.Min(unitFrom.x, unitTo.x), Mathf.Min(unitFrom.y, unitTo.y),
                    Mathf.Max(unitFrom.x, unitTo.x), Mathf.Max(unitFrom.y, unitTo.y), DragBlue);

            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices, 0);
        }

        private void AddStairs(int x, int y)
        {
            AddRect(x + 0.05f, y + 0.05f, x + 0.95f, y + 0.95f, new Color(0.45f, 0.45f, 0.48f));
            for (int step = 0; step < 4; step++)
                AddRect(x + 0.1f, y + 0.12f + step * 0.22f, x + 0.9f, y + 0.22f + step * 0.22f,
                    new Color(0.8f, 0.8f, 0.82f));
        }

        private void AddCircle(Vector2 centre, float radius, Color color)
        {
            const int parts = 16;
            for (int i = 0; i < parts; i++)
            {
                float a = i * Mathf.PI * 2f / parts, b = (i + 1) * Mathf.PI * 2f / parts;
                AddTriangle(centre,
                    centre + new Vector2(Mathf.Cos(b), Mathf.Sin(b)) * radius,
                    centre + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius, color);
            }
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
            colors.Add(color * light);
        }

        // Neighbours count as having moved in on day 0.
        // Neighbours have no name, so their routine only depends on the apartment.
        private Routine RoutineOf(int id) =>
            tenancy.IsOccupied(id)
                ? Noise.Living(id, tenancy.Tenant(id), tenancy.Day - tenancy.DaysLived(id)).Routine
                : Routine.For(id, 0);

        // How the tenant of an occupied apartment should feel today.
        private int ScoreOf(int id) =>
            Mathf.Max(0, Happiness.Score(GridOf(id), id, tenancy.Tenant(id), complete.Contains(id), CornerBuilt)
                - tenancy.RepairPenalty(id)
                - Disturbed(id).Penalty
                + (visits.Any(v => v.Guest == id || v.Host == id) ? Visits.Bonus : 0));

        // Today's visits, and how they and everything else disturb people's sleep.
        private void RecountDay()
        {
            visits = Visits.Plan(floors, tenancy.Occupied.Concat(Neighbours)
                .Where(id => !tenancy.IsBusiness(id))
                .Select(id => (id, RoutineOf(id))), tenancy.Day,
                tenancy.Occupied.Where(tenancy.IsBusiness).Select(id => (id, RoutineOf(id))));
            noise = Noise.Evaluate(floors, Noise.Residents(tenancy), visits);
        }

        // Where someone should be at this hour: at a neighbour's, with a guest, or at the TV.
        private Post? PostOf(int key, int hour)
        {
            int id = TenantWalkers.Unit(key);
            if (tenancy.IsBusiness(id)) return WorkPost(id, key / TenantWalkers.Staff, hour);
            FloorGrid g = GridOf(id);
            foreach (Visit v in visits)
            {
                if (!v.At(hour) || v.Guest != id && v.Host != id) continue;
                if (tenancy.IsBusiness(v.Host)) return DrinkPost(v, hour);
                Furniture seat = Visits.Seat(g, v.Host);
                if (seat == null) break;
                var at = new Spot(seat.X, seat.Y, Side.North);
                if (v.Host == id) return new Post { Spot = at, Unit = id, Doing = "Having a neighbour over" };
                return new Post
                {
                    Spot = Beside(g, seat, v.Host), Unit = v.Host,
                    Doing = "Visiting apartment " + v.Host
                };
            }
            if (Noise.EveningAtHome(RoutineOf(id), hour)
                && Television.Watching(g, id, out _, out Furniture sofa))
                return new Post { Spot = new Spot(sofa.X, sofa.Y, Side.North), Unit = id, Doing = "Watching TV" };
            return null;
        }

        // Each customer takes a chair of their own, or stands by a table if all are taken.
        private Post? DrinkPost(Visit visit, int hour)
        {
            FloorGrid g = GridOf(visit.Host);

            // First to the counter to order.
            if (!served.Contains(Order(visit)) && CounterFront(visit.Host) is Spot counter)
                return new Post { Spot = counter, Unit = visit.Host, Doing = "Ordering a coffee" };
            List<Spot> places = g.Furniture
                .Where(f => (f.Type == FurnitureType.Chair || f.Type == FurnitureType.Sofa
                        || f.Type == FurnitureType.Table)
                    && g.GetUnit(f.X, f.Y, Side.North) == visit.Host)
                .OrderBy(f => f.Type == FurnitureType.Table ? 1 : 0).ThenBy(f => f.Y).ThenBy(f => f.X)
                .Select(f => new Spot(f.X, f.Y, Side.North)).ToList();
            if (places.Count == 0) return null;

            int turn = visits.Where(v => v.Host == visit.Host && v.At(hour))
                .OrderBy(v => v.Guest).TakeWhile(v => v.Guest != visit.Guest).Count();
            return new Post { Spot = places[turn % places.Count], Unit = visit.Host, Doing = "Having a drink" };
        }

        private const float OrderTime = 1.5f; // game seconds at the counter
        private readonly HashSet<(int, int, int)> served = new HashSet<(int, int, int)>();
        private readonly Dictionary<int, float> ordering = new Dictionary<int, float>();

        private (int, int, int) Order(Visit v) => (v.Guest, tenancy.Day, v.Start);

        // Anyone who has stood at the counter long enough gets their cup and goes to sit.
        private void ServeCustomers(int hour, float time)
        {
            foreach (Visit v in visits)
            {
                if (!v.At(hour) || !tenancy.IsBusiness(v.Host) || served.Contains(Order(v))
                    || !floorWalkers[LevelOf(v.Host)].Arrived(v.Guest)) continue;
                ordering.TryGetValue(v.Guest, out float waited);
                if ((waited += time) < OrderTime) ordering[v.Guest] = waited;
                else
                {
                    ordering.Remove(v.Guest);
                    served.Add(Order(v));
                }
            }
        }

        // The free square in front of the counter, or else any free one beside it.
        private Spot? CounterFront(int id)
        {
            FloorGrid g = GridOf(id);
            RoomMap map = floorRooms[LevelOf(id)];
            Furniture counter = g.Furniture.FirstOrDefault(f =>
                f.Type == FurnitureType.Counter && g.GetUnit(f.X, f.Y, Side.North) == id);
            if (counter == null) return null;

            // The rotation says which side the back is on.
            var front = (x: counter.Rotation == 1 ? -1 : counter.Rotation == 3 ? 1 : 0,
                y: counter.Rotation == 0 ? -1 : counter.Rotation == 2 ? 1 : 0);
            var sides = new[] { front, (-1, 0), (1, 0), (0, -1), (0, 1) };
            int room = map.RoomIndexAt(counter.X, counter.Y, Side.North);
            foreach (var (dx, dy) in sides)
                for (int x = counter.X; x < counter.X + counter.Width; x++)
                    for (int y = counter.Y; y < counter.Y + counter.Depth; y++)
                    {
                        int nx = x + dx, ny = y + dy;
                        if (nx >= 0 && ny >= 0 && nx < g.Width && ny < g.Height
                            && g.GetUnit(nx, ny, Side.North) == id && FurnitureRules.At(g, nx, ny) == null
                            && map.RoomIndexAt(nx, ny, Side.North) == room)
                            return new Spot(nx, ny, Side.North);
                    }
            return null;
        }

        // The floor someone is on now: not always the one they live on.
        private int WalkerFloor(int key)
        {
            for (int f = 0; f < floors.Length; f++)
                if (floorWalkers[f].Has(key)) return f;
            return LevelOf(TenantWalkers.Unit(key));
        }

        // Where to head on this floor: to the stairs if the place is on another one.
        private Post? Routed(int key, int hour, int floor)
        {
            Post? goal = PostOf(key, hour);
            int target = LevelOf(goal?.Unit ?? TenantWalkers.Unit(key));
            if (target == floor || floors[floor].Stairs.Count == 0) return goal;
            var (x, y) = floors[floor].Stairs.First();
            return new Post
            {
                Spot = new Spot(x, y, Side.North), Unit = TenantWalkers.Unit(key),
                Doing = goal?.Doing ?? "Heading home"
            };
        }

        private void ClimbStairs(int hour)
        {
            for (int f = 0; f < floors.Length; f++)
                foreach (int key in floorWalkers[f].Keys.ToList())
                {
                    int target = LevelOf(PostOf(key, hour)?.Unit ?? TenantWalkers.Unit(key));
                    if (target != f && floorWalkers[f].AtStairs(floors[f], key))
                        floorWalkers[f].Hand(key, floorWalkers[target]);
                }
        }

        // One body per resident, or one per worker of a business.
        private IEnumerable<int> Bodies(int id)
        {
            int count = tenancy.IsBusiness(id) ? tenancy.Tenant(id).Workers : 1;
            return Enumerable.Range(0, count).Select(k => id + k * TenantWalkers.Staff);
        }

        // Workers stand on free squares near the counter and swap places every three hours.
        private Post? WorkPost(int id, int worker, int hour)
        {
            FloorGrid g = GridOf(id);
            RoomMap map = floorRooms[LevelOf(id)];
            Furniture counter = g.Furniture.FirstOrDefault(f =>
                f.Type == FurnitureType.Counter && g.GetUnit(f.X, f.Y, Side.North) == id);
            if (counter == null) return null;

            int room = map.RoomIndexAt(counter.X, counter.Y, Side.North);
            var free = new List<Spot>();
            for (int x = 0; x < g.Width; x++)
                for (int y = 0; y < g.Height; y++)
                    if (g.GetUnit(x, y, Side.North) == id && map.RoomIndexAt(x, y, Side.North) == room
                        && FurnitureRules.At(g, x, y) == null)
                        free.Add(new Spot(x, y, Side.North));
            Spot? customers = CounterFront(id);
            if (customers is Spot taken) free.RemoveAll(s => s.X == taken.X && s.Y == taken.Y);
            if (free.Count == 0) return null;

            int workers = tenancy.Tenant(id).Workers;
            List<Spot> near = free.OrderBy(s => (s.X - counter.X) * (s.X - counter.X)
                + (s.Y - counter.Y) * (s.Y - counter.Y)).Take(workers + 1).ToList();
            return new Post { Spot = near[(worker + hour / 3) % near.Count], Unit = id, Doing = "Working" };
        }

        // The other end of a sofa, or else a square next to the host's chair.
        private static Spot Beside(FloorGrid g, Furniture seat, int host)
        {
            if (seat.Width > 1 || seat.Depth > 1)
                return new Spot(seat.X + seat.Width - 1, seat.Y + seat.Depth - 1, Side.North);
            foreach (var (x, y) in new[] { (seat.X + 1, seat.Y), (seat.X - 1, seat.Y),
                (seat.X, seat.Y + 1), (seat.X, seat.Y - 1) })
                if (x >= 0 && y >= 0 && x < g.Width && y < g.Height && g.GetUnit(x, y, Side.North) == host)
                    return new Spot(x, y, Side.North);
            return new Spot(seat.X, seat.Y, Side.North);
        }

        // A short chat once a guest and host on this floor are together.
        private bool VisitTalk(out int guest, out int host, float seconds)
        {
            const float length = 10f;
            int hour = (int)GameClock.Hour(dayTimer);
            foreach (Visit v in visits)
            {
                if (!v.At(hour) || LevelOf(v.Host) != level || tenancy.IsBusiness(v.Host)
                    || !walkers.Arrived(v.Guest) || !walkers.Arrived(v.Host)) continue;
                if (talkingGuest != v.Guest) visitTalk = 0f;
                talkingGuest = v.Guest;
                visitTalk += seconds;
                guest = v.Guest;
                host = v.Host;
                return visitTalk < length;
            }
            guest = host = 0;
            talkingGuest = 0;
            return false;
        }

        private Disturbance Disturbed(int id) =>
            noise.TryGetValue(id, out Disturbance d) ? d : default(Disturbance);

        private void DrawNoise(int id)
        {
            Disturbance d = Disturbed(id);
            if (d.Hours > 0)
                GUILayout.Label("• Sleep disturbed " + d.Hours + " h a day by " + NameIn(d.Culprit));
        }

        private string NameIn(int id) =>
            (tenancy.IsOccupied(id) ? tenancy.Tenant(id).Name : "a neighbour") + " (apartment " + id + ")";

        // Tints every tile by how loud it is at this hour.
        private void DrawNoiseOverlay()
        {
            int hour = (int)GameClock.Hour(dayTimer);
            int[,] levels = Noise.Map(floors, Noise.Residents(tenancy), hour, visits)[level];
            for (int x = 0; x < Size; x++)
                for (int y = 0; y < Size; y++)
                    if (levels[x, y] > 0)
                        AddRect(x + 0.05f, y + 0.05f, x + 0.95f, y + 0.95f, NoiseColor(levels[x, y]));
        }

        private static Color NoiseColor(int loudness) =>
            loudness <= Noise.LightTolerance ? new Color(0.2f, 0.8f, 0.4f, 0.35f)
            : loudness <= Noise.Tolerance ? new Color(0.95f, 0.85f, 0.2f, 0.45f)
            : loudness <= 8 ? new Color(1f, 0.55f, 0.1f, 0.55f)
            : new Color(0.95f, 0.15f, 0.15f, 0.65f);

        // The switch for the overlay, under the floor buttons, with its key.
        private static Rect NoiseArea => new Rect(Screen.width - PanelWidth - 150, TopBar + 206, 140, 30);
        private static Rect LegendArea => new Rect(Screen.width - PanelWidth - 150, TopBar + 240, 140, 84);

        private void DrawNoiseSwitch()
        {
            if (GUI.Button(NoiseArea, showNoise ? "Hide noise (N)" : "Show noise (N)")) showNoise = !showNoise;
            if (!showNoise) return;
            GUI.Box(LegendArea, GUIContent.none);
            Color normal = GUI.color;
            string[] words = { "faint", "everyday", "loud", "very loud" };
            int[] samples = { 1, Noise.Tolerance, 8, Noise.Loud };
            for (int i = 0; i < words.Length; i++)
            {
                Color c = NoiseColor(samples[i]);
                GUI.color = new Color(c.r, c.g, c.b, 1f);
                GUI.Label(new Rect(LegendArea.x, LegendArea.y + 2 + 20 * i, LegendArea.width, 20),
                    words[i], labelStyle);
            }
            GUI.color = normal;
        }

        private void SetSpeed(int index)
        {
            speed = index;
            paused = false;
        }

        private void DrawTopBar()
        {
            var area = new Rect(0, 0, Screen.width - PanelWidth, TopBar);
            GUI.Box(area, GUIContent.none);
            GUILayout.BeginArea(new Rect(10, 8, area.width - 20, TopBar - 10));
            GUILayout.BeginHorizontal();
            GUILayout.Label("Money: " + tenancy.Money, GUILayout.Width(120));
            // Pause and the speeds are one row of choices: exactly one is lit.
            if (speedButtons == null)
                speedButtons = new[] { new GUIContent("II", "Pause (Space)") }
                    .Concat(Speeds.Select((times, i) => new GUIContent(new string('>', i + 1),
                        times + "x  ·  1 day = " + Mathf.RoundToInt(GameClock.SecondsPerDay / times) + " s")))
                    .ToArray();
            int lit = paused ? 0 : speed + 1;
            int chosen = GUILayout.Toolbar(lit, speedButtons, GUILayout.Width(240));
            if (chosen != lit)
            {
                paused = chosen == 0;
                if (chosen > 0) speed = chosen - 1;
            }
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Save (F5)", GUILayout.Width(90))
                && stroke == null && zoneStroke == null) Save();
            if (GUILayout.Button("Menu (Esc)", GUILayout.Width(100))
                && stroke == null && zoneStroke == null) OpenMenu();
            if (GUILayout.Button(tool == Tool.View ? "Build (B)" : "Done building (B)", GUILayout.Width(140))
                && stroke == null && zoneStroke == null)
                ToggleBuild();
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        // The date and hour, in the top right corner of the map.
        private static Rect DateArea => new Rect(Screen.width - PanelWidth - 150, TopBar + 36, 140, 46);

        private void DrawDate()
        {
            GUI.Box(DateArea, GUIContent.none);
            GUI.Label(new Rect(DateArea.x, DateArea.y + 3, DateArea.width, 20),
                Calendar.Date(tenancy.Day), labelStyle);
            GUI.Label(new Rect(DateArea.x, DateArea.y + 22, DateArea.width, 20),
                ((int)GameClock.Hour(dayTimer)).ToString("00") + ":00", labelStyle);
        }

        private static Rect FloorArea => new Rect(Screen.width - PanelWidth - 150, TopBar + 88, 140, 112);

        // Top floor at the top, as in a lift.
        private void DrawFloorPicker()
        {
            GUILayout.BeginArea(FloorArea, GUI.skin.box);
            for (int f = floors.Length - 1; f >= 0; f--)
            {
                int mine = owned.Count(id => Career.FloorOf(id) == f);
                string name = (f == level ? "> " : "") + (f == 0 ? "Ground floor" : "Floor " + (f + 1))
                    + (mine > 0 ? " (" + mine + ")" : "");
                if (GUILayout.Button(name)) pendingLevel = f;
            }
            GUILayout.EndArea();
        }

        private void DrawMoneyGain()
        {
            // A new or loaded game has its own money, which is not earnings.
            if (gainSource != tenancy)
            {
                gainSource = tenancy;
                lastMoney = tenancy.Money;
                gain = 0;
            }

            float now = Time.unscaledTime;
            if (tenancy.Money > lastMoney)
            {
                // Earnings that arrive while the number is still showing are added to it.
                if (now - gainTime >= GainHold + GainFade) gain = 0;
                gain += tenancy.Money - lastMoney;
                gainTime = now;
            }
            lastMoney = tenancy.Money;

            float age = now - gainTime;
            if (gain == 0 || age >= GainHold + GainFade) return;

            if (gainStyle == null)
                gainStyle = new GUIStyle(GUI.skin.label) { fontSize = 11, fontStyle = FontStyle.Bold };
            gainStyle.normal.textColor = new Color(0.35f, 0.95f, 0.4f);

            Color before = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01(1f - (age - GainHold) / GainFade));
            float x = 14f + GUI.skin.label.CalcSize(new GUIContent("Money: " + tenancy.Money)).x;
            GUI.Label(new Rect(x, 1f, 80f, 20f), "^" + gain, gainStyle);
            GUI.color = before;
        }

        private void DrawBubble(int id)
        {
            string line = chatter.Line(id);
            if (line == null || !walkers.TryGetPosition(id, out Vector2 position)) return;

            Vector3 s = view.WorldToScreenPoint(new Vector3(position.x, 0f, position.y + 0.5f));
            const float width = 170f, height = 40f;
            var box = new Rect(s.x - width / 2f, Screen.height - s.y - height, width, height);
            if (box.x + width > Screen.width - PanelWidth || box.y < TopBar) return;

            var style = new GUIStyle(GUI.skin.box) { wordWrap = true, alignment = TextAnchor.MiddleCenter };
            GUI.Box(box, line, style);
        }

        private void DrawTenantCard()
        {
            int id = tenantShown;
            Person person = tenancy.Tenant(id);
            GUI.Box(CardArea, GUIContent.none);
            GUILayout.BeginArea(new Rect(CardArea.x + 10, CardArea.y + 8, CardArea.width - 20, CardArea.height - 16));
            GUILayout.Label(person.Name + ", " + person.Job);
            GUILayout.Label("\"" + person.Quote + "\"");
            if (person.IsBusiness)
            {
                DrawBusinessCard(id, person);
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("Close")) tenantShown = 0;
                GUILayout.EndArea();
                return;
            }
            GUILayout.Label("Apartment " + id + "  ·  stays: " + person.Stay + person.SoundTag);
            DrawNoise(id);
            GUILayout.Label("Asked for: " + person.Wants + (person.Fussy ? "  ·  fussy about repairs" : "")
                + BringsTag(person));
            GUILayout.Label(RoutineOf(id).ToString());
            int on = WalkerFloor(id);
            GUILayout.Label("Now: " + floorWalkers[on].Activity(floors[on], id));
            GUILayout.Label("Happiness: " + tenancy.Mood(id) + " / 100");
            GUILayout.Label("Rent: " + tenancy.Rent(id) + " / month");
            GUILayout.Label("Lived here: " + tenancy.DaysLived(id) + " days");
            GUILayout.Label("Rent paid: " + tenancy.TotalPaid(id));
            if (tenancy.BrokenIn(id).Count > 0) GUILayout.Label("• Something is broken");
            foreach (string hint in Happiness.Hints(grid, id, person, complete.Contains(id)))
                GUILayout.Label("• " + hint);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Close")) tenantShown = 0;
            GUILayout.EndArea();
        }

        private void DrawBusinessCard(int id, Person cafe)
        {
            GUILayout.Label("Unit " + id);
            GUILayout.Label("Open " + cafe.Hours);
            GUILayout.Label("Workers: " + cafe.Workers);
            GUILayout.Label(RoutineOf(id).IsAway(GameClock.Hour(dayTimer)) ? "Closed now" : "Open now");
            GUILayout.Label("Happiness: " + tenancy.Mood(id) + " / 100");
            GUILayout.Label("Rent: " + tenancy.Rent(id) + " / month");
            GUILayout.Label("Leased for: " + tenancy.DaysLived(id) + " days");
            GUILayout.Label("Rent paid: " + tenancy.TotalPaid(id));
            if (tenancy.BrokenIn(id).Count > 0) GUILayout.Label("• Something is broken");
        }

        private void DrawBuildBar()
        {
            var area = new Rect(0, Screen.height - BottomBar, Screen.width - PanelWidth, BottomBar);
            GUI.Box(area, GUIContent.none);
            GUILayout.BeginArea(new Rect(10, area.y + 6, area.width - 20, BottomBar - 8));

            GUILayout.BeginHorizontal();
            string[] names = { "Wall", "Door", "Window", "Zone", "Room type", "Apartment", "Furniture" };
            for (int i = 0; i < names.Length; i++)
            {
                if (career && (Tool)i == Tool.Apartment) continue;
                GUI.enabled = (int)tool != i;
                if (GUILayout.Button((i + 1) + " " + names[i]) && stroke == null && zoneStroke == null)
                    tool = (Tool)i;
            }
            GUI.enabled = tool != Tool.Blueprint;
            if (GUILayout.Button("8 Blueprint") && stroke == null && zoneStroke == null)
                tool = Tool.Blueprint;
            GUI.enabled = true;
            GUILayout.EndHorizontal();

            // Choices for the current tool.
            GUILayout.BeginHorizontal();
            if (tool == Tool.Furniture)
            {
                foreach (FurnitureType type in ForSale)
                {
                    // Ten kinds do not fit in one row.
                    if (type == ForSale[6]) { GUILayout.EndHorizontal(); GUILayout.BeginHorizontal(); }
                    if (GUILayout.Button(Mark(type == furnitureType) + type + " " + Costs.Of(type)))
                        furnitureType = type;
                }
                if (GUILayout.Button("Rotate (R)")) rotation = (rotation + 1) % 4;
            }
            else if (tool == Tool.Room)
                for (int i = 1; i <= (int)RoomClass.Cafe; i++)
                {
                    if (GUILayout.Button(Mark((RoomClass)i == roomClass) + ClassName((RoomClass)i)))
                        roomClass = (RoomClass)i;
                }
            else if (tool == Tool.Zone)
                for (int i = 1; i <= 3; i++)
                {
                    if (GUILayout.Button(Mark((Zone)i == zoneType) + (Zone)i)) zoneType = (Zone)i;
                }
            else if (tool == Tool.Blueprint) DrawBlueprintBar();
            else if (tool == Tool.Apartment)
                GUILayout.Label("Apartment " + apartment + ": click a room to add or remove, drag to make a new one.  N, Tab, Delete");
            else if (tool == Tool.Wall || tool == Tool.Door || tool == Tool.Window)
                GUILayout.Label("Wall " + Costs.Wall + ", diagonal " + Costs.DiagonalWall + ", door "
                    + Costs.Door + ", window " + Costs.Window + ".  Right click removes (half back).");
            else GUILayout.Label("Left click: place.  Drag: move (R turns).  Right click: sell.  F5: save, F9: load");
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        private static string Mark(bool selected) => selected ? "> " : "";

        // In the "For sale" list until it is bought; faded while the conditions are not met.
        private void DrawCornerForSale()
        {
            int mine = owned.Count, price = Career.CornerPrice, needed = Career.CornerNeedsApartments;
            bool enough = mine >= needed, affordable = tenancy.Money >= price;
            string conditions = "To buy the common corner:\n"
                + (enough ? "[done] " : "[missing] ") + "Own " + needed + " apartments (" + mine + " now)\n"
                + (affordable ? "[done] " : "[missing] ") + "Have " + price + " money";

            Color normal = GUI.color;
            // Faded rather than disabled, so that hovering still shows the conditions.
            if (!enough || !affordable) GUI.color = new Color(1f, 1f, 1f, 0.4f);
            bool clicked = GUILayout.Button(new GUIContent("Common corner  ·  " + price, conditions));
            GUI.color = normal;

            if (clicked && enough && tenancy.TrySpend(price))
            {
                tenancy.CornerOwned = true;
                // An earlier game may already have furniture standing there.
                if (!Career.HasCorner(grid)) Career.FurnishCorner(grid);
                FindLabelPoints();
                saleTab = false;
                Show("The hall is yours to furnish: press B and pick Furniture");
            }
        }

        private void DrawCornerStatus()
        {
            GUILayout.BeginVertical(GUI.skin.box);
            GUILayout.Label("Common corner (tinted on the map)");
            GUILayout.Label(Career.HasCorner(grid)
                ? "Tenants +" + Happiness.CornerBonus + " happiness"
                : "Add two seats for +" + Happiness.CornerBonus + " happiness");
            GUILayout.EndVertical();
        }

        private void DrawPanel()
        {
            if (titleStyle == null)
                titleStyle = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, fontSize = 16 };

            var area = new Rect(Screen.width - PanelWidth, 0, PanelWidth, Screen.height);
            GUI.Box(area, GUIContent.none);
            GUILayout.BeginArea(new Rect(area.x + 10, 10, area.width - 20, area.height - 20));

            // Decided before drawing and changed after it, so the controls stay the same meanwhile.
            int selected = apartment;
            int clickedRow = 0;
            bool sale = career && saleTab;
            if (career)
            {
                int mine = apartmentIds.Count(owned.Contains);
                int tab = GUILayout.Toolbar(sale ? 1 : 0, new[]
                    { "Mine (" + mine + ")", "For sale (" + (apartmentIds.Count - mine) + ")" });
                if (tab != (sale ? 1 : 0))
                {
                    // The other tab opens on its first apartment, so the map shows it.
                    int first = apartmentIds.FirstOrDefault(id => owned.Contains(id) == (tab == 0));
                    if (first != 0) selected = first;
                    pendingTab = tab;
                }
            }

            List<int> shown = apartmentIds.Where(id => !career || owned.Contains(id) != sale).ToList();
            panelScroll = GUILayout.BeginScrollView(panelScroll);

            int bought = 0;
            // What is for sale: the selected apartment and its price come first.
            if (sale) bought = DrawSelected(shown, true);

            string title = !career ? "Apartments" : sale ? "Apartments for sale" : "Apartments owned";
            if (Section(title, sale ? "forSale" : "owned"))
                foreach (int id in shown)
                {
                    int group = tenancy.GroupOf(id);
                    string row = (id == apartment ? "> " : "") + (tenancy.BrokenIn(id).Count > 0 ? "(!) " : "")
                        + id + "  ·  " + Happiness.Area(grid, id).ToString("0.#") + " m²  ·  "
                        + (sale ? Career.Price(grid, id).ToString() : Status(id))
                        + (!sale && group != 0 ? "  ·  G" + group : "");
                    if (GUILayout.Button(row)) selected = clickedRow = id;
                }

            if (!sale)
            {
                DrawSelected(shown, false);
                DrawGroups();
            }

            if (career && level == 0 && sale && !tenancy.CornerOwned) DrawCornerForSale();
            if (career && level == 0 && !sale && tenancy.CornerOwned) DrawCornerStatus();
            GUILayout.EndScrollView();
            GUILayout.EndArea();
            afterPanel?.Invoke();
            afterPanel = null;

            if (pendingTab >= 0)
            {
                saleTab = pendingTab == 1;
                pendingTab = -1;
                panelScroll = Vector2.zero;
                if (saleTab) StopGrouping();
            }
            if (bought != 0)
            {
                owned.Add(bought);
                Career.MoveOut(grid, bought);
                saleTab = false; // show the new home
                selected = apartment = bought;
                UpdateApartments(false);
                Show("You bought apartment " + bought + " and the neighbour moved out");
            }
            if (selected != apartment && stroke == null && zoneStroke == null)
            {
                apartment = selected;
                UpdateApartments(false);
            }
            if (clickedRow != 0 && activeGroup != 0) AddToActiveGroup(clickedRow);
        }

        // The selected apartment's box. Returns the apartment if the player bought it, otherwise 0.
        private int DrawSelected(List<int> shown, bool sale)
        {
            if (!shown.Contains(apartment))
            {
                if (shown.Count > 0) GUILayout.Label("Select an apartment.");
                return 0;
            }
            int bought = 0;
            GUILayout.BeginVertical(GUI.skin.box);
            if (sale) // the one to buy always stays open
            {
                GUILayout.Label("Apartment " + apartment, titleStyle);
                bought = DrawSaleDetails(apartment);
            }
            else if (Section("Apartment " + apartment, "chosen")) DrawOwnDetails(apartment);
            GUILayout.EndVertical();
            return bought;
        }

        // A heading that opens and closes what is under it.
        private bool Section(string title, string key)
        {
            bool open = !collapsed.Contains(key);
            if (GUILayout.Button((open ? "[-] " : "[+] ") + title, titleStyle))
                afterPanel = () => { if (open) collapsed.Add(key); else collapsed.Remove(key); };
            return open;
        }

        private void DrawGroups()
        {
            GUILayout.BeginVertical(GUI.skin.box);
            if (Section("Groups", "groups"))
            {
                foreach (int group in tenancy.Groups)
                {
                    string name = (group == activeGroup ? "> " : "") + "Group " + group
                        + "  ·  " + tenancy.Members(group).Count + " units";
                    if (GUILayout.Button(name)) afterPanel = () => SelectGroup(group);
                }

                if (GUILayout.Button("New group")) afterPanel = () => SelectGroup(tenancy.NewGroup());

                if (activeGroup != 0)
                {
                    int group = activeGroup;
                    GUILayout.Label("Click your apartments to add them to group " + group + ".");
                    List<int> members = tenancy.Members(group);
                    if (members.Count > 0) GUILayout.Label("In it: " + string.Join(", ", members));
                    bool on = tenancy.AutoRepairOn(group);
                    bool wanted = GUILayout.Toggle(on, " Automatic repairs");
                    if (wanted != on) afterPanel = () => tenancy.SetAutoRepair(group, wanted);

                    GUILayout.BeginHorizontal();
                    if (GUILayout.Button("Done")) afterPanel = StopGrouping;
                    if (GUILayout.Button("Delete group"))
                        afterPanel = () => { tenancy.DeleteGroup(group); activeGroup = 0; pendingMove = 0; };
                    GUILayout.EndHorizontal();
                }
            }
            GUILayout.EndVertical();
        }

        private void SelectGroup(int group)
        {
            activeGroup = group;
            pendingMove = 0;
            tenantShown = 0;
            tenancy.RemoveEmptyGroups(group);
        }

        private void StopGrouping()
        {
            activeGroup = 0;
            pendingMove = 0;
            tenancy.RemoveEmptyGroups();
        }

        private void AddToActiveGroup(int id)
        {
            if (career && !owned.Contains(id)) Show("You do not own apartment " + id);
            else if (tenancy.GroupOf(id) == activeGroup) return;
            else if (tenancy.GroupOf(id) != 0) pendingMove = id; // ask first
            else tenancy.SetGroup(id, activeGroup);
        }

        private static Rect ConfirmArea =>
            new Rect((Screen.width - PanelWidth) / 2f - 160f, Screen.height / 2f - 55f, 320f, 110f);

        private void DrawMoveQuestion()
        {
            if (pendingMove == 0) return;
            int id = pendingMove;
            GUI.Box(ConfirmArea, GUIContent.none);
            GUILayout.BeginArea(new Rect(ConfirmArea.x + 10, ConfirmArea.y + 10, ConfirmArea.width - 20, ConfirmArea.height - 20));
            GUILayout.Label("Apartment " + id + " is already in group " + tenancy.GroupOf(id)
                + ". Are you sure you want to move it to group " + activeGroup + "?");
            GUILayout.FlexibleSpace();
            GUILayout.BeginHorizontal();
            bool yes = GUILayout.Button("Yes, move it");
            bool no = GUILayout.Button("No");
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
            if (yes) tenancy.SetGroup(id, activeGroup);
            if (yes || no) pendingMove = 0;
        }

        private string Status(int id) =>
            tenancy.IsOccupied(id) ? "Occupied"
            : !complete.Contains(id) ? "Incomplete"
            : tenancy.BrokenIn(id).Count > 0 ? "Needs repair"
            : "Vacant";

        /// <summary>Returns the apartment if the player bought it, otherwise 0.</summary>
        private int DrawSaleDetails(int id)
        {
            int price = Career.Price(grid, id);
            GUI.enabled = tenancy.Money >= price;
            bool buy = GUILayout.Button("Buy for " + price) && tenancy.TrySpend(price);
            GUI.enabled = true;
            if (!buy && tenancy.Money < price) GUILayout.Label("You need " + (price - tenancy.Money) + " more.");
            return buy ? id : 0;
        }

        private void DrawRepairs(int id)
        {
            foreach (FurnitureType type in tenancy.BrokenIn(id))
            {
                int cost = Tenancy.RepairCost(type);
                GUI.enabled = tenancy.Money >= cost;
                if (GUILayout.Button("Repair " + type.ToString().ToLower() + " (" + cost + ")"))
                    afterPanel = () => tenancy.TryRepair(id, type);
                GUI.enabled = true;
            }
        }

        private void DrawGroup(int id)
        {
            int group = tenancy.GroupOf(id);
            if (group == 0) return;
            GUILayout.Label("In group " + group + (tenancy.AutoRepairs(id) ? " (automatic repairs)" : ""));
            if (GUILayout.Button("Remove from group")) afterPanel = () => tenancy.SetGroup(id, 0);
        }

        private void DrawOwnDetails(int id)
        {
            const int mostProblems = 3;
            bool occupied = tenancy.IsOccupied(id);

            if (occupied)
            {
                GUILayout.Label(tenancy.Tenant(id).Name + " pays " + tenancy.Rent(id) + " a month");
                GUILayout.Label(floorWalkers[WalkerFloor(id)].Has(id) ? "In the building" : "Away");
                if (GUILayout.Button("View tenant")) afterPanel = () => { LeaveBuildMode(); StopGrouping(); tenantShown = id; };
            }

            if (occupied)
                GUILayout.Label("Happiness " + tenancy.Mood(id)
                    + (tenancy.Mood(id) < Tenancy.UnhappyBelow ? "  (may leave!)" : ""));
            if (occupied) DrawNoise(id);
            if (tenancy.BrokenIn(id).Count > 0) GUILayout.Label("• Something is broken");
            if (occupied)
                foreach (string hint in Happiness.Hints(grid, id, tenancy.Tenant(id), complete.Contains(id)))
                    GUILayout.Label("• " + hint);

            // An incomplete home lists what is missing, a few lines at a time.
            foreach (string problem in selectedProblems.Take(mostProblems)) GUILayout.Label("• " + problem);
            if (selectedProblems.Count > mostProblems)
                GUILayout.Label("and " + (selectedProblems.Count - mostProblems) + " more");

            DrawRepairs(id);

            if (occupied)
            {
                if (GUILayout.Button("End lease")) afterPanel = () => tenancy.EndLease(id);
            }
            else DrawLeaseList(id);

            DrawGroup(id);
        }

        // Counted once per applicant and day: the box is drawn many times a second.
        private readonly Dictionary<(int, string, int), (Disturbance, List<int>)> previews =
            new Dictionary<(int, string, int), (Disturbance, List<int>)>();

        private (Disturbance, List<int>) PreviewNoise(int id, Person person)
        {
            var key = (id, person.Name, tenancy.Day);
            if (!previews.TryGetValue(key, out var result))
            {
                Noise.Preview(floors, tenancy, id, person, out Disturbance suffered, out List<int> woken);
                previews[key] = result = (suffered, woken);
            }
            return result;
        }

        private int leaseList; // unit whose list of uses is open, 0 for none

        // A button that opens the list of things a vacant unit can be leased as.
        private void DrawLeaseList(int id)
        {
            bool open = leaseList == id;
            if (GUILayout.Button(open ? "Lease unit  ▲" : "Lease unit  ▼"))
                afterPanel = () => leaseList = open ? 0 : id;
            if (!open) return;

            if (GUILayout.Button("Home")) afterPanel = () => OpenApplicants(id, false);
            bool ground = LevelOf(id) == 0;
            GUI.enabled = ground;
            if (GUILayout.Button(ground ? "Café" : "Café (ground floor only)"))
                afterPanel = () => OpenApplicants(id, true);
            GUI.enabled = true;
        }

        private void OpenApplicants(int id, bool cafes)
        {
            LeaveBuildMode();
            StopGrouping();
            tenantShown = 0;
            leaseList = 0;
            applicantsFor = id;
            forCafes = cafes;
        }

        private bool forCafes; // the applicant box lists businesses

        private void DrawBusinessApplicants(int id)
        {
            const int mostProblems = 4;
            List<string> problems = Apartments.Problems(grid, rooms, id, true);
            foreach (string problem in problems.Take(mostProblems)) GUILayout.Label("• " + problem);
            if (problems.Count > mostProblems) GUILayout.Label("and " + (problems.Count - mostProblems) + " more");

            Person accepted = null;
            foreach (Person cafe in tenancy.BusinessApplicants(id))
            {
                GUILayout.BeginVertical(GUI.skin.box);
                GUILayout.Label(cafe.Name + ", " + cafe.Job);
                GUILayout.Label("\"" + cafe.Quote + "\"");
                GUILayout.Label("Offers " + Tenancy.Offer(grid, id, cafe) + " a month");
                GUILayout.Label("Open " + cafe.Hours + "  ·  workers: " + cafe.Workers);
                var (_, woken) = PreviewNoise(id, cafe);
                if (woken.Count > 0) GUILayout.Label("! Would disturb " + NameIn(woken[0]));
                string why = tenancy.WhyNotAccept(grid, id, cafe, problems.Count == 0);
                GUI.enabled = why == null;
                if (GUILayout.Button(why ?? "Accept " + cafe.Name)) accepted = cafe;
                GUI.enabled = true;
                GUILayout.EndVertical();
            }

            GUILayout.FlexibleSpace();
            bool close = GUILayout.Button("Close (Esc)");
            GUILayout.EndArea();

            if (accepted != null && tenancy.Accept(grid, id, accepted, problems.Count == 0))
            {
                Show(accepted.Name + " opened in unit " + id);
                close = true;
            }
            if (close) applicantsFor = 0;
        }

        private const float HoverDelay = 0.6f; // real seconds of resting on an item
        private Furniture hovered;
        private float hoverStart;

        // What furniture the mouse is resting on, if nothing lies over the floor plan there.
        private void UpdateHover(Mouse mouse)
        {
            Vector2 raw = mouse.position.ReadValue(); // y is measured from the bottom
            var at = new Vector2(raw.x, Screen.height - raw.y);
            bool covered = raw.x > Screen.width - PanelWidth || raw.y > Screen.height - TopBar
                || tool != Tool.View && raw.y < BottomBar
                || tenantShown != 0 && CardArea.Contains(at)
                || DateArea.Contains(at) || career && FloorArea.Contains(at)
                || NoiseArea.Contains(at) || showNoise && LegendArea.Contains(at)
                || pendingMove != 0 || applicantsFor != 0 || consoleOpen;
            bool busy = mouse.leftButton.isPressed || mouse.rightButton.isPressed
                || mouse.middleButton.isPressed || held != null || stroke != null || zoneStroke != null;

            Furniture under = null;
            if (!covered && !busy)
            {
                Vector2 point = WorldPoint(raw);
                if (point.x >= 0f && point.y >= 0f && point.x < Size && point.y < Size)
                    under = FurnitureRules.At(grid, (int)point.x, (int)point.y);
            }
            if (under == hovered) return;
            hovered = under;
            hoverStart = Time.unscaledTime;
        }

        private void DrawFurnitureHint()
        {
            if (hovered == null || Time.unscaledTime - hoverStart < HoverDelay
                || !grid.Furniture.Contains(hovered) || Mouse.current == null) return;

            string name = Furniture.NameOf(hovered.Type);
            string text = char.ToUpper(name[0]) + name.Substring(1) + "\n"
                + Furniture.DescriptionOf(hovered.Type);
            int id = grid.GetUnit(hovered.X, hovered.Y, Side.North);
            if (Furniture.IsTenants(hovered.Type) && tenancy.IsOccupied(id))
                text += "\nBelongs to " + tenancy.Tenant(id).Name + ".";
            if (tenancy.IsBroken(id, hovered.Type)) text += "\nBROKEN: repair it in the side panel.";

            const float width = 260f;
            float height = 10f + 17f * text.Split('\n').Length;
            Vector2 raw = Mouse.current.position.ReadValue();
            float x = Mathf.Min(raw.x + 16f, Screen.width - width - 4f);
            float y = Mathf.Min(Screen.height - raw.y + 18f, Screen.height - height - 4f);
            var area = new Rect(x, y, width, height);
            GUI.Box(area, GUIContent.none);
            GUI.Box(area, text); // twice, so the map does not show through
        }

        private static string BringsTag(Person person) => person.Brings is FurnitureType thing
            ? "  ·  brings: " + Furniture.NameOf(thing) : "";

        // The month's applicants. The game waits while this is open.
        private void DrawApplicants()
        {
            int id = applicantsFor;
            if (id == 0 || tenancy.IsOccupied(id)) return;

            const float width = 420f, height = 600f;
            var area = new Rect(Mathf.Max(0f, (Screen.width - PanelWidth - width) / 2f),
                Mathf.Max(TopBar, (Screen.height - height) / 2f), width, height);
            GUI.Box(area, GUIContent.none);
            GUI.Box(area, GUIContent.none); // twice, so the map does not show through
            GUILayout.BeginArea(new Rect(area.x + 10, area.y + 8, area.width - 20, area.height - 16));
            GUILayout.Label((forCafes ? "Cafés for unit " : "Applicants for apartment ") + id
                + "  ·  new ones each month", titleStyle);
            if (forCafes)
            {
                DrawBusinessApplicants(id);
                return;
            }

            Person accepted = null;
            foreach (Person person in tenancy.Applicants(grid, id))
            {
                GUILayout.BeginVertical(GUI.skin.box);
                GUILayout.Label(person.Name + ", " + person.Job + "  ·  " + person.Lifestyle + person.SoundTag);
                GUILayout.Label("\"" + person.Quote + "\"");
                GUILayout.Label("Offers " + Tenancy.Offer(grid, id, person) + " a month  ·  stays: " + person.Stay);
                GUILayout.Label("Wants " + person.Wants + (person.Fussy ? "  ·  fussy about repairs" : "")
                    + BringsTag(person));
                var (suffered, woken) = PreviewNoise(id, person);
                if (suffered.Hours > 0)
                    GUILayout.Label("! Would lose " + suffered.Hours + " h sleep to " + NameIn(suffered.Culprit));
                if (woken.Count > 0) GUILayout.Label("! Would disturb " + NameIn(woken[0]));
                string why = tenancy.WhyNotAccept(grid, id, person, complete.Contains(id));
                GUI.enabled = why == null;
                if (GUILayout.Button(why ?? "Accept " + person.Name)) accepted = person;
                GUI.enabled = true;
                GUILayout.EndVertical();
            }

            GUILayout.FlexibleSpace();
            bool close = GUILayout.Button("Close (Esc)");
            GUILayout.EndArea();

            if (accepted != null && tenancy.Accept(grid, id, accepted, complete.Contains(id)))
            {
                Show(accepted.Name + " moved into apartment " + id);
                close = true;
            }
            if (close) applicantsFor = 0;
        }

        private void DrawLabel(Vector2 point, string text)
        {
            Vector3 s = view.WorldToScreenPoint(new Vector3(point.x, 0f, point.y));
            if (s.x > Screen.width - PanelWidth) return;
            GUI.Label(new Rect(s.x - 80, Screen.height - s.y - 11, 160, 22), text, labelStyle);
        }

        private void OpenMenu()
        {
            menuOpen = true;
            settingsOpen = false;
            confirming = null;
            held = null;
        }

        // A menu button that wants a second click if it would throw away unsaved progress.
        private bool Discards(string label)
        {
            bool sure = confirming == label && Time.unscaledTime < confirmUntil;
            if (!GUILayout.Button(sure ? "Unsaved! Click again" : label, GUILayout.Height(36))) return false;
            if (sure || !started || State() == savedState) return true;
            confirming = label;
            confirmUntil = Time.unscaledTime + 3f;
            return false;
        }

        private void StartGame(bool asCareer)
        {
            career = asCareer;
            chatter = new TenantChatter();
            held = null;
            dayTimer = 0f;
            messageUntil = 0f;
            NewGame();
            started = true;
            menuOpen = false;
        }

        private void DrawMenu()
        {
            var area = new Rect(Screen.width / 2 - 140, Screen.height / 2 - 170, 280, 340);
            GUI.Box(area, GUIContent.none);
            GUILayout.BeginArea(new Rect(area.x + 20, area.y + 15, area.width - 40, area.height - 30));
            GUILayout.Label(settingsOpen ? "Settings" : "Estate Empire", labelStyle);
            if (settingsOpen)
            {
                GUILayout.Label("No settings yet.", labelStyle);
                if (GUILayout.Button("Back", GUILayout.Height(36))) settingsOpen = false;
            }
            else
            {
                if (started && GUILayout.Button("Resume", GUILayout.Height(36))) menuOpen = false;
                GUI.enabled = File.Exists(CareerPath);
                if (Discards("Load"))
                {
                    bool before = career;
                    career = true;
                    if (Load()) { started = true; menuOpen = false; }
                    else career = before;
                }
                GUI.enabled = true;
                if (Discards("New Game")) StartGame(true);
                if (Discards("Free Build")) StartGame(false);
                if (GUILayout.Button("Settings", GUILayout.Height(36))) settingsOpen = true;
                if (Discards("Quit"))
                {
#if UNITY_EDITOR
                    UnityEditor.EditorApplication.isPlaying = false;
#else
                    Application.Quit();
#endif
                }
            }
            if (Time.unscaledTime < messageUntil) GUILayout.Label(message, labelStyle);
            GUILayout.EndArea();
        }

        // Returns true if the console used the Escape key.
        private bool UpdateConsole(bool escape)
        {
            Keyboard keys = Keyboard.current;
            if (keys == null) return false;
            if (keys.backquoteKey.wasPressedThisFrame)
            {
                consoleOpen = !consoleOpen;
                consoleText = "";
                return false;
            }
            if (!consoleOpen) return false;
            if (escape)
            {
                consoleOpen = false;
                return true;
            }
            if (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame)
            {
                Show(Cheats.Run(consoleText, tenancy));
                consoleOpen = false;
            }
            return false;
        }

        // Takes the place of the top bar while open.
        private void DrawConsole()
        {
            var area = new Rect(0, 0, Screen.width - PanelWidth, TopBar);
            GUI.Box(area, GUIContent.none);
            GUILayout.BeginArea(new Rect(10, 8, area.width - 20, TopBar - 10));
            GUILayout.BeginHorizontal();
            GUILayout.Label("Code:", GUILayout.Width(45));
            GUI.SetNextControlName("console");
            // The key that opens the console must not end up in the text.
            consoleText = GUILayout.TextField(consoleText, 40).Replace("`", "").Replace("~", "");
            GUI.FocusControl("console");
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        private void OnGUI()
        {
            DrawScreen();
            DrawTooltip(); // last, so it lies on top of everything
        }

        // The text of whatever the mouse is resting on, next to the cursor.
        private void DrawTooltip()
        {
            if (string.IsNullOrEmpty(GUI.tooltip)) return;
            Vector2 mouse = Event.current.mousePosition;
            int lines = GUI.tooltip.Split('\n').Length;
            float width = lines > 1 ? 250f : 150f;
            float x = Mathf.Min(mouse.x - 20, Screen.width - width - 4);
            GUI.Box(new Rect(x, mouse.y + 20, width, 8 + 16 * lines), GUI.tooltip);
        }

        private void DrawScreen()
        {
            if (labelStyle == null)
                labelStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontStyle = FontStyle.Bold
                };

            if (menuOpen)
            {
                DrawMenu();
                return;
            }

            if (consoleOpen) DrawConsole();
            else
            {
                DrawTopBar();
                DrawMoneyGain();
            }
            DrawDate();
            if (career && applicantsFor == 0) DrawFloorPicker(); // the box may overlap it
            if (applicantsFor == 0) DrawNoiseSwitch();
            if (career && Time.unscaledTime >= messageUntil
                && grid.Furniture.Any(f => f.Type == FurnitureType.Junk))
                GUI.Box(new Rect(10, TopBar + 6, Screen.width - PanelWidth - 20, 26),
                    "Your apartment (" + Career.FirstApartment + ") is full of junk. Press B, pick Furniture, right-click to throw it out.");
            if (tool != Tool.View) DrawBuildBar();
            if (Time.unscaledTime < messageUntil)
                GUI.Box(new Rect(10, TopBar + 6, Screen.width - PanelWidth - 20, 26), message);

            if (tool == Tool.View)
                foreach (int id in tenancy.Occupied.Concat(Neighbours)) DrawBubble(id);
            if (tool == Tool.View && tenancy.IsOccupied(tenantShown)) DrawTenantCard();
            DrawPanel();
            DrawMoveQuestion();
            DrawApplicants();
            DrawFurnitureHint();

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
                    DrawLabel(new Vector2(f.X + f.Width / 2f, f.Y + f.Depth / 2f), Furniture.NameOf(f.Type));
                return;
            }

            if (tool == Tool.View) return; // keeps the view uncluttered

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
                    if (tool != Tool.View) name += rooms.Rooms[i].Area.ToString("0.#") + " m²";
                    if (name.Length > 0) DrawLabel(labelPoints[i], name);
                }
        }
    }
}
