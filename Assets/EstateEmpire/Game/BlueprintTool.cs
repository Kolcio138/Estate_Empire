using System;
using System.Collections.Generic;
using System.IO;
using EstateEmpire.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EstateEmpire.Game
{
    /// <summary>Copying rooms and building them again elsewhere. The other half is GridPrototype.</summary>
    public partial class GridPrototype
    {
        private List<FloorGrid> blueprints = new List<FloorGrid>(); // kept between games
        private int chosenBlueprint;
        private FloorGrid stamp; // the chosen blueprint, as turned and mirrored
        private int stampVersion; // changes whenever the preview must be worked out again
        private bool copying, copyDragging;
        private Vector2 copyFrom, copyTo;
        private string previewKey, previewRefusal;
        private int previewCost, previewSkipped;

        private static string BlueprintPath =>
            Path.Combine(Application.persistentDataPath, "blueprints.txt");

        private void LoadBlueprints()
        {
            try
            {
                if (File.Exists(BlueprintPath)) blueprints = Blueprints.Read(File.ReadAllText(BlueprintPath));
            }
            catch (Exception e)
            {
                Show("Could not read the blueprints, see the Console");
                Debug.LogException(e);
            }
            Choose(0);
        }

        private void SaveBlueprints()
        {
            try
            {
                // The previous file is kept, in case this one is damaged.
                if (File.Exists(BlueprintPath)) File.Copy(BlueprintPath, BlueprintPath + ".bak", true);
                File.WriteAllText(BlueprintPath, Blueprints.Write(blueprints));
            }
            catch (Exception e)
            {
                Show("Could not save the blueprint, see the Console");
                Debug.LogException(e);
            }
        }

        private void Choose(int index)
        {
            chosenBlueprint = blueprints.Count == 0 ? 0 : (index + blueprints.Count) % blueprints.Count;
            stamp = blueprints.Count == 0 ? null : blueprints[chosenBlueprint];
            stampVersion++;
        }

        private void TurnStamp()
        {
            if (stamp == null) return;
            stamp = Blueprints.Turn(stamp);
            stampVersion++;
        }

        private void MirrorStamp()
        {
            if (stamp == null) return;
            stamp = Blueprints.Mirror(stamp);
            stampVersion++;
        }

        private bool Copying => copying || stamp == null;

        // The squares touched by the dragged rectangle.
        private void CopyArea(out int x0, out int y0, out int width, out int height)
        {
            x0 = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(copyFrom.x, copyTo.x)), 0, Size - 1);
            y0 = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(copyFrom.y, copyTo.y)), 0, Size - 1);
            width = Mathf.Clamp(Mathf.FloorToInt(Mathf.Max(copyFrom.x, copyTo.x)), x0, Size - 1) - x0 + 1;
            height = Mathf.Clamp(Mathf.FloorToInt(Mathf.Max(copyFrom.y, copyTo.y)), y0, Size - 1) - y0 + 1;
        }

        // The blueprint is centred on the mouse and kept on the map.
        private void StampOrigin(float px, float py, out int x, out int y)
        {
            x = Mathf.Clamp(Mathf.RoundToInt(px - stamp.Width / 2f), 0, Size - stamp.Width);
            y = Mathf.Clamp(Mathf.RoundToInt(py - stamp.Height / 2f), 0, Size - stamp.Height);
        }

        private void HandleBlueprint(Mouse mouse, float px, float py, bool inside)
        {
            if (mouse.rightButton.wasPressedThisFrame)
            {
                copying = copyDragging = false;
                return;
            }

            if (Copying)
            {
                if (mouse.leftButton.wasPressedThisFrame && inside)
                {
                    copyDragging = true;
                    copyFrom = new Vector2(px, py);
                }
                if (!copyDragging) return;
                copyTo = new Vector2(px, py);
                if (mouse.leftButton.isPressed) return;

                copyDragging = false;
                CopyArea(out int x0, out int y0, out int width, out int height);
                if (width < 2 || height < 2) return; // a stray click
                blueprints.Add(Blueprints.Capture(grid, x0, y0, width, height));
                copying = false;
                Choose(blueprints.Count - 1);
                SaveBlueprints();
                Show("Saved blueprint " + blueprints.Count);
                return;
            }

            if (!mouse.leftButton.wasPressedThisFrame || !inside) return;
            StampOrigin(px, py, out int x, out int y);
            beforeEdit = FloorPlanFile.Write(grid);
            int skipped = Blueprints.Stamp(grid, stamp, x, y);
            Detect();
            CommitEdit();
            stampVersion++;
            if (skipped > 0 && FloorPlanFile.Write(grid) != beforeEdit)
                Show("Built, but " + skipped + " items did not fit");
        }

        // Tries the blueprint on a copy of the floor, to show the price and any objection.
        private void TryStamp(int x, int y)
        {
            string key = level + " " + x + " " + y + " " + stampVersion + " " + tenancy.Money + " " + tenancy.Day;
            if (key == previewKey) return;
            previewKey = key;

            string before = FloorPlanFile.Write(grid);
            FloorGrid trial = FloorPlanFile.Read(before);
            previewSkipped = Blueprints.Stamp(trial, stamp, x, y);
            FurnitureRules.RemoveCrossed(trial);
            RoomMap map = RoomDetector.Detect(trial);
            trial.Classes.Prune(map);
            Apartments.Normalize(trial, map);
            FloorGrid old = FloorPlanFile.Read(before);
            bool mine = WholeFloorOwned(old);
            if (mine) Career.ClearOutside(trial, map);
            previewRefusal = Refusal(old, trial, map, mine);
            previewCost = BuildCost(old, trial, out _);
            if (previewRefusal == null && previewCost > tenancy.Money) previewRefusal = "Not enough money";
        }

        private void DrawBlueprintPreview(float px, float py)
        {
            if (Copying)
            {
                if (!copyDragging) return;
                CopyArea(out int x0, out int y0, out int width, out int height);
                AddRect(x0, y0, x0 + width, y0 + height, DragBlue);
                return;
            }

            StampOrigin(px, py, out int x, out int y);
            TryStamp(x, y);
            var offset = new Vector2(x, y);
            Color tint = previewRefusal == null
                ? new Color(0.3f, 0.9f, 0.4f, 0.3f) : new Color(0.95f, 0.25f, 0.2f, 0.3f);
            AddRect(x, y, x + stamp.Width, y + stamp.Height, tint);

            foreach (Furniture f in stamp.Furniture)
            {
                Color color = FurnitureColor(f.Type);
                color.a = 0.75f;
                AddFurnitureShape(new Furniture(f.Type, f.X + x, f.Y + y, f.Rotation), color);
            }

            Color Line(Opening o) => o == Opening.Door ? DoorColor : o == Opening.Window ? Glass : Preview;
            for (int i = 0; i <= stamp.Width; i++)
                for (int j = 0; j <= stamp.Height; j++)
                {
                    var from = offset + new Vector2(i, j);
                    if (i < stamp.Width && stamp.HasHorizontalWall(i, j))
                        AddLine(from, from + new Vector2(1, 0), 0.16f, Line(stamp.GetOpening(new Edge(true, i, j))));
                    if (j < stamp.Height && stamp.HasVerticalWall(i, j))
                        AddLine(from, from + new Vector2(0, 1), 0.16f, Line(stamp.GetOpening(new Edge(false, i, j))));
                    if (i < stamp.Width && j < stamp.Height && stamp.GetDiagonal(i, j) != Diagonal.None)
                    {
                        DiagonalEnds(i, j, stamp.GetDiagonal(i, j), out Vector2 a, out Vector2 b);
                        AddLine(offset + a, offset + b, 0.16f, Line(stamp.GetDiagonalOpening(i, j)));
                    }
                }
        }

        // The two rows under the tool buttons.
        private void DrawBlueprintBar()
        {
            if (GUILayout.Button(Mark(Copying) + "Copy an area")) copying = true;
            if (stamp == null)
            {
                GUILayout.Label("Drag over rooms, including their walls, to save a blueprint.");
                return;
            }
            if (GUILayout.Button("<")) { copying = false; Choose(chosenBlueprint - 1); }
            GUILayout.Label("Blueprint " + (chosenBlueprint + 1) + " of " + blueprints.Count
                + "  ·  " + stamp.Width + " × " + stamp.Height + " m");
            if (GUILayout.Button(">")) { copying = false; Choose(chosenBlueprint + 1); }
            if (GUILayout.Button("Rotate (R)")) TurnStamp();
            if (GUILayout.Button("Mirror (M)")) MirrorStamp();
            if (GUILayout.Button("Delete"))
            {
                blueprints.RemoveAt(chosenBlueprint);
                Choose(chosenBlueprint);
                SaveBlueprints();
            }

            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            string status = Copying ? "Drag over the area to copy.  Right click cancels."
                : previewKey == null ? "Left click builds it."
                : (previewCost >= 0 ? "Costs " + previewCost : "Refunds " + -previewCost)
                    + (previewSkipped > 0 ? "  ·  " + previewSkipped + " items will not fit" : "")
                    + "  ·  " + (previewRefusal ?? "Left click builds it");
            GUILayout.Label(status);
        }
    }
}
