using System.Collections.Generic;
using System.Linq;
using EstateEmpire.Core;
using UnityEngine;

namespace EstateEmpire.Game
{
    /// <summary>The player's own design studios: opening one, hiring and dismissing.</summary>
    public partial class GridPrototype
    {
        // A desk and a chair in a studio room make one place to work.
        private int StudioSeats(int id)
        {
            int level = LevelOf(id);
            FloorGrid g = floors[level];
            RoomMap map = floorRooms[level];
            if (map == null || !complete.Contains(id)) return 0;
            int Count(FurnitureType type) => g.Furniture.Count(f => f.Type == type
                && g.GetUnit(f.X, f.Y, Side.North) == id
                && map.RoomIndexAt(f.X, f.Y, Side.North) >= 0
                && g.Classes.Get(map, map.RoomIndexAt(f.X, f.Y, Side.North)) == RoomClass.Studio);
            return Mathf.Min(Count(FurnitureType.Desk), Count(FurnitureType.Chair));
        }

        private void MakeStudio(int id)
        {
            List<string> problems = Apartments.Problems(grid, rooms, id, true, true);
            if (problems.Count > 0)
            {
                Show("For a studio: " + string.Join(", ", problems.Take(3)));
                return;
            }
            if (!tenancy.OpenStudio(id)) return;
            UpdateApartments(false);
            Show("Apartment " + id + " is now your studio. Press Manage designers to hire");
        }

        // Designers are violet; the more experienced, the stronger the colour.
        private static Color DesignerColor(int skill) =>
            Color.HSVToRGB(0.76f, skill <= 1 ? 0.28f : skill == 2 ? 0.58f : 0.95f, 0.95f);

        // The body with this key is the designer in the same place on the studio's working list.
        private Color DesignerColorOf(int key)
        {
            List<Employee> working = tenancy.Working(TenantWalkers.Unit(key));
            int index = key / TenantWalkers.Staff;
            return DesignerColor(index < working.Count ? working[index].Who.Skill : 1);
        }

        // Name and level, with a square in the colour that designer has on the map.
        private void DesignerTitle(Designer who, string extra = "")
        {
            GUILayout.BeginHorizontal();
            Rect swatch = GUILayoutUtility.GetRect(16f, 16f, GUILayout.Width(16), GUILayout.Height(16));
            Color normal = GUI.color;
            GUI.color = DesignerColor(who.Skill);
            GUI.DrawTexture(new Rect(swatch.x, swatch.y + 4f, 14f, 14f), Texture2D.whiteTexture);
            GUI.color = normal;
            GUILayout.Label(who.Name + ", " + who.Level + extra, titleStyle);
            GUILayout.EndHorizontal();
        }

        private void DrawStudioDetails(int id)
        {
            GUILayout.Label("Design studio  ·  " + tenancy.StaffOf(id).Count + " of " + StudioSeats(id)
                + " desks taken");
            foreach (string problem in selectedProblems.Take(2)) GUILayout.Label("• " + problem);

            if (GUILayout.Button("Manage designers")) afterPanel = () => OpenHiring(id);
            if (GUILayout.Button("Close the studio")) afterPanel = () => { tenancy.CloseStudio(id); UpdateApartments(false); };
        }

        private void OpenHiring(int id)
        {
            researchOpen = false;
            LeaveBuildMode();
            StopGrouping();
            tenantShown = leaseList = applicantsFor = 0;
            hiringFor = id;
        }

        // The studio's staff and the month's candidates. The game waits while this is open.
        private void DrawHiring()
        {
            int id = hiringFor;
            if (id == 0 || !tenancy.IsStudio(id)) return;

            const float width = 420f;
            float height = Mathf.Min(600f, Screen.height - TopBar - 8f);
            var area = new Rect(Mathf.Max(0f, (Screen.width - PanelWidth - width) / 2f),
                Mathf.Max(TopBar, (Screen.height - height) / 2f), width, height);
            GUI.Box(area, GUIContent.none);
            GUI.Box(area, GUIContent.none); // twice, so the map does not show through
            GUILayout.BeginArea(new Rect(area.x + 10, area.y + 8, area.width - 20, area.height - 16));
            List<Employee> here = tenancy.StaffOf(id);
            List<Employee> working = tenancy.Working(id);
            GUILayout.Label("Designers for unit " + id + "  ·  " + here.Count + " of " + StudioSeats(id)
                + " desks taken", titleStyle);
            GUILayout.Label("All studios together: " + tenancy.ResearchSpeed.ToString("0.0") + " work per day");
            applicantScroll = GUILayout.BeginScrollView(applicantScroll);

            string dismissed = null;
            Designer hired = null;
            if (here.Count > 0) GUILayout.Label("Your designers:");
            foreach (Employee e in here)
            {
                GUILayout.BeginVertical(GUI.skin.box);
                DesignerTitle(e.Who, working.Contains(e) ? "" : e.Unpaid > 0 ? "  (unpaid)" : "  (no desk)");
                GUILayout.Label("Wage " + e.Who.Wage + " a month  ·  skill " + e.Who.Skill
                    + "  ·  days here: " + e.Days);
                if (GUILayout.Button("Dismiss " + e.Who.Name)) dismissed = e.Who.Name;
                GUILayout.EndVertical();
            }

            GUILayout.Label("Looking for work  ·  new people each month:");
            foreach (Designer who in tenancy.Candidates())
            {
                GUILayout.BeginVertical(GUI.skin.box);
                DesignerTitle(who);
                GUILayout.Label("\"" + who.Quote + "\"");
                GUILayout.Label("Wage " + who.Wage + " a month  ·  skill " + who.Skill);
                string why = tenancy.WhyNotHire(id, who);
                GUI.enabled = why == null;
                if (GUILayout.Button(why ?? "Hire " + who.Name)) hired = who;
                GUI.enabled = true;
                GUILayout.EndVertical();
            }

            GUILayout.EndScrollView();
            GUILayout.FlexibleSpace();
            bool close = GUILayout.Button("Close (Esc)");
            GUILayout.EndArea();

            // Changed only after drawing, so the lists above are not altered under our feet.
            if (dismissed != null) tenancy.Dismiss(dismissed);
            if (hired != null) tenancy.Hire(id, hired);
            if (close) hiringFor = 0;
        }

        // Shown when a designer on the map is clicked.
        private void DrawStudioCard(int id)
        {
            GUI.Box(CardArea, GUIContent.none);
            GUILayout.BeginArea(new Rect(CardArea.x + 10, CardArea.y + 8, CardArea.width - 20, CardArea.height - 16));
            GUILayout.Label("Design studio, unit " + id, titleStyle);
            cardScroll = GUILayout.BeginScrollView(cardScroll);
            foreach (Employee e in tenancy.StaffOf(id))
            {
                GUILayout.BeginVertical(GUI.skin.box);
                DesignerTitle(e.Who);
                GUILayout.Label("\"" + e.Who.Quote + "\"");
                GUILayout.Label("Wage " + e.Who.Wage + "  ·  days here: " + e.Days);
                GUILayout.EndVertical();
            }
            GUILayout.EndScrollView();
            if (GUILayout.Button("Close")) tenantShown = 0;
            GUILayout.EndArea();
        }
    }
}
