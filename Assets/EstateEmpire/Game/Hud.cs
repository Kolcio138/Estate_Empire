using System.Linq;
using EstateEmpire.Core;
using UnityEngine;

namespace EstateEmpire.Game
{
    /// <summary>What lies over the map: the top bar, the floor buttons and the noise key.</summary>
    public partial class GridPrototype
    {
        private void DrawTopBar()
        {
            var area = new Rect(0, 0, Screen.width - PanelWidth, TopBar);
            GUI.Box(area, GUIContent.none);
            GUILayout.BeginArea(new Rect(10, 8, area.width - 20, TopBar - 10));
            GUILayout.BeginHorizontal();
            GUILayout.Label("Money: " + tenancy.Money, GUILayout.Width(115));
            GUILayout.Label(Calendar.Date(tenancy.Day) + "  "
                + ((int)GameClock.Hour(dayTimer)).ToString("00") + ":00", GUILayout.Width(125));
            // Pause and the speeds are one row of choices: exactly one is lit.
            if (speedButtons == null)
                speedButtons = new[] { new GUIContent("II", "Pause (Space)") }
                    .Concat(Speeds.Select((times, i) => new GUIContent(new string('>', i + 1),
                        times + "x  ·  1 day = " + Mathf.RoundToInt(GameClock.SecondsPerDay / times) + " s")))
                    .ToArray();
            int lit = paused ? 0 : speed + 1;
            int chosen = GUILayout.Toolbar(lit, speedButtons, GUILayout.Width(200));
            if (chosen != lit)
            {
                paused = chosen == 0;
                if (chosen > 0) speed = chosen - 1;
            }
            GUILayout.FlexibleSpace();
            bool idle = stroke == null && zoneStroke == null;
            if (Choice("Research (" + tenancy.Reputation + ")", researchOpen) && idle && applicantsFor == 0)
                researchOpen = !researchOpen;
            if (Choice("Noise (N)", showNoise)) showNoise = !showNoise;
            if (GUILayout.Button("Save (F5)") && idle) Save();
            if (GUILayout.Button("Menu (Esc)") && idle) OpenMenu();
            if (Choice(tool == Tool.View ? "Build (B)" : "Done (B)", tool != Tool.View) && idle) ToggleBuild();
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        private static Rect FloorArea => new Rect(Screen.width - PanelWidth - 70, TopBar + 6, 62, 86);

        // Top floor at the top, as in a lift. The number is how many units there are yours.
        private void DrawFloorPicker()
        {
            GUILayout.BeginArea(FloorArea, GUI.skin.box);
            for (int f = floors.Length - 1; f >= 0; f--)
            {
                int mine = owned.Count(id => Career.FloorOf(id) == f);
                string name = (f == 0 ? "G" : (f + 1).ToString()) + (mine > 0 ? "  (" + mine + ")" : "");
                if (Choice(name, f == level)) pendingLevel = f;
            }
            GUILayout.EndArea();
        }

        private static Rect LegendArea => new Rect(Screen.width - PanelWidth - 90, TopBar + 98, 82, 84);

        private void DrawNoiseLegend()
        {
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
    }
}
