using EstateEmpire.Core;
using UnityEngine;

namespace EstateEmpire.Game
{
    /// <summary>The research window: three lists, by what each topic costs.</summary>
    public partial class GridPrototype
    {
        private Vector2 researchScroll;

        private void DrawResearch()
        {
            if (!researchOpen) return;
            const float width = 520f;
            float height = Mathf.Min(620f, Screen.height - TopBar - 8f);
            var area = new Rect(Mathf.Max(0f, (Screen.width - PanelWidth - width) / 2f),
                Mathf.Max(TopBar, (Screen.height - height) / 2f), width, height);
            GUI.Box(area, GUIContent.none);
            GUI.Box(area, GUIContent.none); // twice, so the map does not show through
            GUILayout.BeginArea(new Rect(area.x + 10, area.y + 8, area.width - 20, area.height - 16));
            GUILayout.Label("Research  ·  reputation " + tenancy.Reputation + "  ·  money " + tenancy.Money,
                titleStyle);
            GUILayout.Label("A tenant's happy month earns reputation. Unhappy tenants and evictions lose it.");

            researchScroll = GUILayout.BeginScrollView(researchScroll);
            Topic? chosen = null;
            var headings = new[]
            {
                "For money, at once", "For reputation, at once (nothing is spent)",
                "In a design studio, over days"
            };
            for (int group = 0; group < headings.Length; group++)
            {
                GUILayout.BeginVertical(GUI.skin.box);
                GUILayout.Label(headings[group], titleStyle);
                foreach (ResearchItem item in ResearchItem.All)
                {
                    if ((int)item.Price != group) continue;
                    GUILayout.BeginHorizontal();
                    GUILayout.Label(item.Name + "  —  " + item.Effect, GUILayout.Width(300));
                    string why = tenancy.WhyNotResearch(item.Topic);
                    string text = why == "In progress"
                            ? (tenancy.ResearchPower == 0 ? "Paused" : tenancy.DaysLeft + " days left")
                        : why ?? (item.Price == Price.Money ? "Research  " + item.Amount
                            : item.Price == Price.Reputation ? "Unlock"
                            : "Start  (" + tenancy.DaysFor(item.Amount * Tenancy.WorkPerDay) + " days)");
                    GUI.enabled = why == null;
                    if (GUILayout.Button(text)) chosen = item.Topic;
                    GUI.enabled = true;
                    GUILayout.EndHorizontal();
                }
                GUILayout.EndVertical();
            }
            GUILayout.EndScrollView();
            bool close = GUILayout.Button("Close (Esc)");
            GUILayout.EndArea();

            if (chosen is Topic topic && tenancy.Research(topic))
                Show((ResearchItem.Of(topic).Price == Price.Studio ? "The studio started: " : "Unlocked: ")
                    + ResearchItem.Of(topic).Name);
            if (close) researchOpen = false;
        }
    }
}
