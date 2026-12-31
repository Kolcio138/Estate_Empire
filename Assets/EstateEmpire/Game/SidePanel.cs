using System.Collections.Generic;
using System.Linq;
using EstateEmpire.Core;
using UnityEngine;

namespace EstateEmpire.Game
{
    /// <summary>
    /// The panel on the right. One tab at a time: your apartments, those for sale, or groups.
    /// The chosen apartment is on top, so it stays in sight however long the list grows.
    /// </summary>
    public partial class GridPrototype
    {
        private const int MineTab = 0, SaleTab = 1, GroupsTab = 2;

        // In the "For sale" list until it is bought; faded while the conditions are not met.
        private void DrawCorridorForSale()
        {
            int mine = owned.Count(id => Career.FloorOf(id) == level),
                price = Career.CorridorPrice, needed = Career.CorridorNeedsApartments;
            bool enough = mine >= needed, affordable = tenancy.Money >= price;
            string conditions = "To buy this floor's corridor:\n"
                + (enough ? "[done] " : "[missing] ") + "Own " + needed + " apartments here (" + mine + " now)\n"
                + (affordable ? "[done] " : "[missing] ") + "Have " + price + " money";

            Color normal = GUI.color;
            // Faded rather than disabled, so that hovering still shows the conditions.
            if (!enough || !affordable) GUI.color = new Color(1f, 1f, 1f, 0.4f);
            bool clicked = GUILayout.Button(new GUIContent("Corridor  ·  " + price, conditions));
            GUI.color = normal;

            if (clicked && enough && tenancy.TrySpend(price))
            {
                tenancy.OwnCorridor(level);
                saleTab = false;
                Show("The corridor is yours: paint a Common zone in it (B, Zone) and furnish it");
            }
        }

        private void DrawCorridorStatus()
        {
            GUILayout.BeginVertical(GUI.skin.box);
            GUILayout.Label("Corridor: yours");
            GUILayout.Label(Career.HasCorner(grid)
                ? "Common zone: tenants +" + Happiness.CornerBonus + " happiness"
                : "Paint a Common zone and add two seats for +" + Happiness.CornerBonus + " happiness");
            if (FloorIsMine)
                GUILayout.Label("The whole floor is yours: you can build past the walls"
                    + (level > 0 ? " (per tile: " + Costs.OverFloorTile + " over rooms, "
                            + Costs.OverAirTile + " over air)"
                        : " (" + Costs.LandTile + " per tile of land)"));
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
            int open = groupsTab ? GroupsTab : career && saleTab ? SaleTab : MineTab;
            bool sale = open == SaleTab;
            List<int> mine = apartmentIds.Where(id => !career || owned.Contains(id)).ToList();
            List<int> forSale = apartmentIds.Where(id => career && !owned.Contains(id)).ToList();

            GUILayout.BeginHorizontal();
            if (Choice((career ? "Mine (" : "Apartments (") + mine.Count + ")", open == MineTab) && open != MineTab)
                pendingTab = MineTab;
            if (career && Choice("For sale (" + forSale.Count + ")", sale) && !sale) pendingTab = SaleTab;
            if (Choice("Groups", open == GroupsTab) && open != GroupsTab) pendingTab = GroupsTab;
            GUILayout.EndHorizontal();
            // The other list opens on its first apartment, so the map shows it.
            if (pendingTab == MineTab || pendingTab == SaleTab)
            {
                List<int> list = pendingTab == SaleTab ? forSale : mine;
                if (list.Count > 0) selected = list[0];
            }

            panelScroll = GUILayout.BeginScrollView(panelScroll);
            int bought = 0;
            if (open == GroupsTab)
            {
                DrawGroups();
                DrawRows(mine, false, ref selected, ref clickedRow);
            }
            else
            {
                if (open == MineTab) DrawIncome();
                List<int> shown = sale ? forSale : mine;
                bought = DrawSelected(shown, sale);
                if (career && sale && !tenancy.HasCorridor(level)) DrawCorridorForSale();
                if (career && !sale && tenancy.HasCorridor(level)) DrawCorridorStatus();
                DrawRows(shown, sale, ref selected, ref clickedRow);
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
            afterPanel?.Invoke();
            afterPanel = null;

            if (pendingTab >= 0)
            {
                groupsTab = pendingTab == GroupsTab;
                if (!groupsTab) saleTab = pendingTab == SaleTab;
                if (!groupsTab) StopGrouping();
                pendingTab = -1;
                panelScroll = Vector2.zero;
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

        // One line for the whole building.
        private void DrawIncome()
        {
            List<int> let = tenancy.Occupied.ToList();
            GUILayout.Label("Let: " + let.Count + "  ·  rent " + let.Sum(tenancy.Rent) + " a month");
        }

        // One button per apartment of this floor, coloured by how it is doing.
        private void DrawRows(List<int> ids, bool sale, ref int selected, ref int clickedRow)
        {
            foreach (int id in ids)
            {
                int group = tenancy.GroupOf(id);
                string row = (id == apartment ? "> " : "") + id + "  ·  "
                    + Happiness.Area(grid, id).ToString("0.#") + " m²  ·  "
                    + (sale ? Career.Price(grid, id).ToString() : Status(id))
                    + (!sale && group != 0 ? "  ·  G" + group : "");
                Color normal = GUI.color;
                if (!sale) GUI.color = StatusColor(id);
                if (GUILayout.Button(row)) selected = clickedRow = id;
                GUI.color = normal;
            }
        }

        // Red needs repair, green is let, yellow is unfinished, white is waiting for someone.
        private Color StatusColor(int id) =>
            tenancy.BrokenIn(id).Count > 0 ? new Color(1f, 0.55f, 0.5f)
            : tenancy.IsStudio(id) ? new Color(0.55f, 0.8f, 1f)
            : tenancy.IsOccupied(id) ? new Color(0.6f, 1f, 0.65f)
            : !complete.Contains(id) ? new Color(1f, 0.85f, 0.45f)
            : Color.white;

        // The chosen apartment's box. Returns the apartment if the player bought it, otherwise 0.
        private int DrawSelected(List<int> shown, bool sale)
        {
            if (!shown.Contains(apartment))
            {
                if (shown.Count > 0) GUILayout.Label("Select an apartment.");
                return 0;
            }
            int bought = 0;
            GUILayout.BeginVertical(GUI.skin.box);
            GUILayout.Label("Apartment " + apartment, titleStyle);
            GUILayout.Label(Happiness.Area(grid, apartment).ToString("0.#") + " m²"
                + (sale ? "" : "  ·  " + Status(apartment)));
            if (sale) bought = DrawSaleDetails(apartment);
            else DrawOwnDetails(apartment);
            GUILayout.EndVertical();
            return bought;
        }

        private void DrawGroups()
        {
            GUILayout.BeginVertical(GUI.skin.box);
            foreach (int group in tenancy.Groups)
            {
                string name = "Group " + group + "  ·  " + tenancy.Members(group).Count + " units";
                if (Choice(name, group == activeGroup)) afterPanel = () => SelectGroup(group);
            }

            if (GUILayout.Button("New group")) afterPanel = () => SelectGroup(tenancy.NewGroup());

            if (activeGroup == 0)
                GUILayout.Label("A group can repair its apartments automatically.");
            else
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
            GUILayout.EndVertical();
        }
    }
}
