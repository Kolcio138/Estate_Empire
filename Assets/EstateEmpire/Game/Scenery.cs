using System;
using UnityEngine;

namespace EstateEmpire.Game
{
    /// <summary>
    /// Grass, paths, a road and plants round the career building. Only for show.
    /// Coordinates are grid squares; the building covers about x 2 to 33, y 7 to 27.
    /// </summary>
    internal static class Scenery
    {
        public static readonly Color Grass = new Color(0.30f, 0.47f, 0.27f);

        private static readonly Color Lawn = new Color(0.33f, 0.51f, 0.29f);
        private static readonly Color Path = new Color(0.66f, 0.62f, 0.54f);
        private static readonly Color Road = new Color(0.24f, 0.25f, 0.27f);
        private static readonly Color Marking = new Color(0.85f, 0.82f, 0.62f);
        private static readonly Color Water = new Color(0.30f, 0.56f, 0.72f);
        private static readonly Color Trunk = new Color(0.40f, 0.29f, 0.19f);
        private static readonly Color Leaves = new Color(0.18f, 0.38f, 0.20f);
        private static readonly Color LightLeaves = new Color(0.27f, 0.50f, 0.25f);
        private static readonly Color Shadow = new Color(0f, 0f, 0f, 0.25f);

        private static readonly Color[] Petals =
        {
            new Color(0.95f, 0.85f, 0.35f), new Color(0.90f, 0.45f, 0.55f), new Color(0.92f, 0.92f, 0.95f)
        };

        // x, y, radius
        private static readonly float[,] Trees =
        {
            { 3f, 31f, 1.4f }, { 6.5f, 33.5f, 1.1f }, { 11f, 30.5f, 0.9f }, { 25f, 31.5f, 1.3f },
            { 29f, 33f, 1.0f }, { 33f, 30f, 1.5f }, { 3.5f, 5f, 1.0f }, { 8f, 5.5f, 0.8f },
            { 27f, 5f, 0.9f }, { 31.5f, 4.5f, 1.2f }, { -3f, 24f, 1.3f }, { -2.5f, 9f, 1.1f },
            { 38f, 22f, 1.4f }, { 37.5f, 8f, 1.0f }, { -6f, 30f, 1.6f }, { 41f, 30f, 1.2f },
            { -7f, 6f, 1.3f }, { 42f, 5f, 1.5f }
        };

        public static void Draw(Action<float, float, float, float, Color> rect,
            Action<Vector2, float, Color> circle)
        {
            rect(-40f, -20f, 75f, 55f, Grass);
            rect(0f, 28.5f, 35f, 35f, Lawn);

            // The road along the bottom, with a pavement and a dashed line.
            rect(-40f, -1f, 75f, 2.5f, Road);
            rect(-40f, 2.5f, 75f, 3.4f, Path);
            for (int x = -39; x < 74; x += 3) rect(x, 0.65f, x + 1.5f, 0.85f, Marking);

            // Two parked cars.
            Car(rect, 11f, new Color(0.75f, 0.28f, 0.25f));
            Car(rect, 22f, new Color(0.28f, 0.45f, 0.75f));

            // Paths from both front doors round to the pavement.
            rect(0.2f, 16f, 2f, 17.2f, Path);
            rect(0.2f, 3.4f, 1.4f, 16f, Path);
            rect(33f, 16f, 34.8f, 17.2f, Path);
            rect(33.6f, 3.4f, 34.8f, 16f, Path);

            // A pond behind the house.
            circle(new Vector2(17.5f, 32f), 2.2f, Path);
            circle(new Vector2(17.5f, 32f), 1.85f, Water);
            circle(new Vector2(18.2f, 32.5f), 0.3f, LightLeaves);

            // Hedges and flower beds along the walls.
            for (int x = 4; x <= 31; x += 3)
            {
                if (x > 12 && x < 23) continue;
                circle(new Vector2(x, 28.3f), 0.55f, Leaves);
                circle(new Vector2(x + 0.9f, 28.2f), 0.4f, LightLeaves);
            }
            for (int i = 0; i < 60; i++)
            {
                // Spread by fixed steps, so the flowers are in the same place every time.
                float x = 2.5f + i * 7.3f % 30f;
                float y = i % 2 == 0 ? 29.2f + i * 1.7f % 1.2f : 4.4f + i * 0.9f % 1.8f;
                if (Mathf.Abs(x - 17.5f) < 3f && y > 28f) continue; // not in the pond
                circle(new Vector2(x, y), 0.13f, Petals[i % Petals.Length]);
            }

            for (int i = 0; i < Trees.GetLength(0); i++)
            {
                var at = new Vector2(Trees[i, 0], Trees[i, 1]);
                float r = Trees[i, 2];
                circle(at + new Vector2(0.4f, -0.4f), r, Shadow);
                circle(at, r, Leaves);
                circle(at + new Vector2(-0.25f, 0.25f) * r, r * 0.65f, LightLeaves);
                circle(at, r * 0.15f, Trunk);
            }
        }

        private static void Car(Action<float, float, float, float, Color> rect, float x, Color paint)
        {
            rect(x, 1.35f, x + 2.6f, 2.35f, paint);
            rect(x + 0.7f, 1.45f, x + 1.8f, 2.25f, new Color(0.55f, 0.75f, 0.85f));
        }
    }
}
