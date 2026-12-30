using System.Linq;
using EstateEmpire.Core;
using UnityEngine;

namespace EstateEmpire.Game
{
    /// <summary>
    /// The build menu: a small box at the bottom of the map. Four tabs, and only the choices of
    /// the open tab are shown, so its size follows what it holds.
    /// </summary>
    public partial class GridPrototype
    {
        private const float DockWidth = 700f, DockRow = 28f;
        private Tool roomsTool = Tool.Room; // the one the Rooms tab opens on
        private int furnitureGroup; // which list of furniture is open

        private static string GroupName(int group) =>
            new[] { "Bedroom", "Bathroom", "Kitchen", "Living room", "Café", "Studio" }[group];

        // Research opens some items. Null for those that are always there.
        private static Topic? TopicOf(FurnitureType type) =>
            type == FurnitureType.Bookshelf ? Topic.Bookshelves
            : type == FurnitureType.Wardrobe ? Topic.Wardrobes
            : type == FurnitureType.Desk ? Topic.DesignStudio : (Topic?)null;

        private bool Unlocked(FurnitureType type) => !(TopicOf(type) is Topic t) || tenancy.Has(t);

        // The locked kind that an edit puts down, if any. Blueprints can hold such things.
        private FurnitureType? LockedAdded(FloorGrid before, FloorGrid after)
        {
            foreach (FurnitureType type in after.Furniture.Select(f => f.Type).Distinct().ToList())
                if (!Unlocked(type) && after.Furniture.Count(f => f.Type == type)
                        > before.Furniture.Count(f => f.Type == type))
                    return type;
            return null;
        }

        private RoomClass LastRoomClass => tenancy.Has(Topic.DesignStudio) ? RoomClass.Studio : RoomClass.Cafe;
        private int GroupCount => tenancy.Has(Topic.DesignStudio) ? 6 : 5;

        private FurnitureType[] GroupItems(int group) => AllInGroup(group).Where(Unlocked).ToArray();

        // Tables and chairs are wanted in several places, so they are listed more than once.
        private static FurnitureType[] AllInGroup(int group)
        {
            switch (group)
            {
                case 0: return new[] { FurnitureType.Bed, FurnitureType.Wardrobe };
                case 1: return new[] { FurnitureType.Toilet, FurnitureType.Shower };
                case 2:
                    return new[] { FurnitureType.Stove, FurnitureType.Fridge, FurnitureType.Table, FurnitureType.Chair };
                case 3:
                    return new[] { FurnitureType.Sofa, FurnitureType.TV, FurnitureType.Table, FurnitureType.Chair, FurnitureType.Bench, FurnitureType.Bookshelf };
                case 5: return new[] { FurnitureType.Desk, FurnitureType.Chair };
                default:
                    return new[] { FurnitureType.Counter, FurnitureType.Coffee, FurnitureType.Table, FurnitureType.Chair, FurnitureType.Bench };
            }
        }

        // Tab goes through the open list only.
        private void NextFurniture()
        {
            FurnitureType[] items = GroupItems(furnitureGroup);
            furnitureType = items[(System.Array.IndexOf(items, furnitureType) + 1) % items.Length];
        }

        private bool IsRoomsTool => tool == Tool.Room || tool == Tool.Zone || tool == Tool.Apartment;

        // Rows of the box: the tabs, the choices, and a line of help.
        private int DockRows => tool == Tool.Furniture || tool == Tool.Room || tool == Tool.Zone ? 4 : 3;

        private Rect DockArea
        {
            get
            {
                float map = Screen.width - PanelWidth;
                float width = Mathf.Min(DockWidth, map - 20f), height = DockRows * DockRow + 12f;
                return new Rect((map - width) / 2f, Screen.height - height - 8f, width, height);
            }
        }

        // A button that stays lit while it is the chosen one.
        private static bool Choice(string text, bool chosen)
        {
            Color normal = GUI.color;
            if (chosen) GUI.color = new Color(0.45f, 0.85f, 1f);
            bool clicked = GUILayout.Button(text);
            GUI.color = normal;
            return clicked;
        }

        private void Pick(Tool wanted)
        {
            if (stroke != null || zoneStroke != null) return;
            tool = wanted;
        }

        private void DrawBuildBar()
        {
            Rect area = DockArea;
            GUI.Box(area, GUIContent.none);
            GUILayout.BeginArea(new Rect(area.x + 8, area.y + 6, area.width - 16, area.height - 8));

            // The tool can change while drawing, so the layout is decided once.
            Tool shown = tool;
            if (IsRoomsTool) roomsTool = tool;

            GUILayout.BeginHorizontal();
            bool structure = shown == Tool.Wall || shown == Tool.Door || shown == Tool.Window
                || shown == Tool.Soundproof;
            if (Choice("Structure", structure) && !structure) Pick(Tool.Wall);
            if (Choice("Rooms", IsRoomsTool) && !IsRoomsTool) Pick(roomsTool);
            if (Choice("Furniture", shown == Tool.Furniture)) Pick(Tool.Furniture);
            if (Choice("Blueprints", shown == Tool.Blueprint)) Pick(Tool.Blueprint);
            GUILayout.EndHorizontal();

            string help;
            GUILayout.BeginHorizontal();
            if (structure)
            {
                if (Choice("Wall  " + Costs.Wall, shown == Tool.Wall)) Pick(Tool.Wall);
                if (Choice("Door  " + Costs.Door, shown == Tool.Door)) Pick(Tool.Door);
                if (Choice("Window  " + Costs.Window, shown == Tool.Window)) Pick(Tool.Window);
                if (tenancy.Has(Topic.Soundproofing)
                    && Choice("Soundproof  " + Costs.Soundproof, shown == Tool.Soundproof)) Pick(Tool.Soundproof);
                help = (shown == Tool.Wall ? "Drag to build (diagonal " + Costs.DiagonalWall + ")" : "Click a wall")
                    + ".  Right click removes, half back.  Keys 1-3.";
            }
            else if (shown == Tool.Room || shown == Tool.Zone || shown == Tool.Apartment)
            {
                if (Choice("Room type", shown == Tool.Room)) Pick(Tool.Room);
                if (Choice("Zone", shown == Tool.Zone)) Pick(Tool.Zone);
                if ((!career || FloorIsMine) && Choice("Apartment", shown == Tool.Apartment)) Pick(Tool.Apartment);
                if (shown == Tool.Apartment)
                    help = "Apartment " + apartment + ": click a room, or drag for a new one.  N, Tab, Delete.";
                else
                {
                    GUILayout.EndHorizontal();
                    GUILayout.BeginHorizontal();
                    if (shown == Tool.Room)
                    {
                        for (int i = 1; i <= (int)LastRoomClass; i++)
                            if (Choice(ClassName((RoomClass)i), (RoomClass)i == roomClass)) roomClass = (RoomClass)i;
                        help = "Click a room to set its type, right click to clear it.  Tab.";
                    }
                    else
                    {
                        for (int i = 1; i <= (int)Zone.Common; i++)
                            if (Choice(((Zone)i).ToString(), (Zone)i == zoneType)) zoneType = (Zone)i;
                        help = "Drag to paint a zone, right drag to clear it.  Tab.";
                    }
                }
            }
            else if (shown == Tool.Furniture)
            {
                // A new or loaded game may not have the list or item that was open.
                if (furnitureGroup >= GroupCount) furnitureGroup = 0;
                if (!Unlocked(furnitureType)) furnitureType = GroupItems(furnitureGroup)[0];
                for (int i = 0; i < GroupCount; i++)
                    if (Choice(GroupName(i), i == furnitureGroup))
                    {
                        furnitureGroup = i;
                        if (System.Array.IndexOf(GroupItems(i), furnitureType) < 0) furnitureType = GroupItems(i)[0];
                    }
                GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
                foreach (FurnitureType type in GroupItems(furnitureGroup))
                {
                    Color normal = GUI.color;
                    // Faded when there is not enough money for it.
                    if (tenancy.Money < Costs.Of(type)) GUI.color = new Color(1f, 1f, 1f, 0.45f);
                    else if (type == furnitureType) GUI.color = new Color(0.45f, 0.85f, 1f);
                    string name = Furniture.NameOf(type);
                    name = char.ToUpper(name[0]) + name.Substring(1);
                    if (GUILayout.Button(Mark(type == furnitureType) + name + "  " + Costs.Of(type)))
                        furnitureType = type;
                    GUI.color = normal;
                }
                if (GUILayout.Button("Rotate (R)")) rotation = (rotation + 1) % 4;
                help = "Click: place.  Drag: move.  Right click: sell.  Tab: next item.";
            }
            else
            {
                DrawBlueprintBar(); // two rows: the buttons and what will happen
                help = null;
            }
            GUILayout.EndHorizontal();

            if (help != null) GUILayout.Label(help);
            GUILayout.EndArea();
        }
    }
}
