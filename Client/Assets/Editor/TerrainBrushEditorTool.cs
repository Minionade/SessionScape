using SessionScape.Client.Assets.Scripts.World;
using SessionScape.Main.World;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.EditorTools;
using UnityEngine;

namespace SessionScape.Client.Assets.Editor
{
    /// <summary>
    /// Raise, lower, smooth and flatten terrain. Works across chunk borders without leaving seams.
    /// Drag to apply, hold Ctrl to lower while in Raise mode, Ctrl+scroll to resize.
    /// </summary>
    [EditorTool("Terrain Brush", typeof(ChunkObject))]
    public class TerrainBrushEditorTool : EditorTool
    {
        private enum Mode { Raise, Smooth, Flatten }

        private Mode mode = Mode.Raise;
        private float radius = 3f;
        private float strength = 0.15f;

        private bool isPainting;
        private float flattenHeight;
        private readonly Rect guiRect = new Rect(10, 10, 260, 100);

        public override GUIContent toolbarIcon => EditorGUIUtility.IconContent("TerrainInspector.TerrainToolRaise");

        public override void OnActivated() => Undo.undoRedoPerformed += RebuildAll;

        public override void OnWillBeDeactivated()
        {
            isPainting = false;
            Undo.undoRedoPerformed -= RebuildAll;
        }

        public override void OnToolGUI(EditorWindow window)
        {
            if (target is not ChunkObject selected || selected.Data == null)
                return;

            int controlId = GUIUtility.GetControlID(FocusType.Passive);
            HandleUtility.AddDefaultControl(controlId);

            List<ChunkObject> chunks = GetChunks(selected);
            Event current = Event.current;

            DrawSettings();

            if (guiRect.Contains(current.mousePosition))
                return;

            bool overTerrain = TryRaycast(chunks, current.mousePosition, out Vector3 point);

            if (overTerrain)
            {
                Handles.color = Color.cyan;
                Handles.DrawWireDisc(point, Vector3.up, radius);
            }

            if (current.type == EventType.ScrollWheel && current.control)
            {
                radius = Mathf.Clamp(radius - Mathf.Sign(current.delta.y) * 0.5f, 0.5f, 32f);
                current.Use();
            }
            else if (current.type == EventType.MouseDown && current.button == 0 && !current.alt && overTerrain)
            {
                isPainting = true;
                flattenHeight = point.y;
                Undo.IncrementCurrentGroup();
                Apply(chunks, point, current.control);
                current.Use();
            }
            else if (current.type == EventType.MouseDrag && isPainting && overTerrain)
            {
                Apply(chunks, point, current.control);
                current.Use();
            }
            else if (current.type == EventType.MouseUp && current.button == 0 && isPainting)
            {
                isPainting = false;
                current.Use();
            }

            if (current.type == EventType.MouseMove)
                SceneView.RepaintAll();
        }

        private void DrawSettings()
        {
            Handles.BeginGUI();
            GUILayout.BeginArea(guiRect, GUI.skin.box);
            mode = (Mode)EditorGUILayout.EnumPopup("Mode", mode);
            radius = EditorGUILayout.Slider("Radius", radius, 0.5f, 32f);
            strength = EditorGUILayout.Slider("Strength", strength, 0.01f, 1f);
            GUILayout.EndArea();
            Handles.EndGUI();
        }

        private static List<ChunkObject> GetChunks(ChunkObject selected)
        {
            MapBuilder map = selected.GetComponentInParent<MapBuilder>();

            if (map == null)
                return new List<ChunkObject> { selected };

            return new List<ChunkObject>(map.GetComponentsInChildren<ChunkObject>());
        }

        private static bool TryRaycast(List<ChunkObject> chunks, Vector2 mousePosition, out Vector3 point)
        {
            Ray ray = HandleUtility.GUIPointToWorldRay(mousePosition);
            float closest = float.MaxValue;
            point = default;

            foreach (ChunkObject chunk in chunks)
            {
                if (chunk.TryGetComponent(out MeshCollider collider) &&
                    collider.Raycast(ray, out RaycastHit hit, closest))
                {
                    closest = hit.distance;
                    point = hit.point;
                }
            }

            return closest < float.MaxValue;
        }

        private void Apply(List<ChunkObject> chunks, Vector3 center, bool lower)
        {
            // Border vertices exist in two or four chunks. Group the copies by world position.
            Dictionary<Vector2Int, List<(ChunkObject chunk, int index)>> vertices = new();
            int size = WorldConstants.ChunkSize;

            foreach (ChunkObject chunk in chunks)
            {
                if (chunk.Data == null)
                    continue;

                for (int x = 0; x <= size; x++)
                {
                    for (int z = 0; z <= size; z++)
                    {
                        Vector2Int key = new(chunk.Data.X * size + x, chunk.Data.Z * size + z);

                        if (!vertices.TryGetValue(key, out var copies))
                            vertices[key] = copies = new();

                        copies.Add((chunk, chunk.Data.GetVertexIndex(x, z)));
                    }
                }
            }

            // Work out every new height before writing, so smoothing is not order dependent.
            Dictionary<Vector2Int, float> heights = new();
            HashSet<ChunkObject> changed = new();

            foreach (var pair in vertices)
            {
                var (chunk, index) = pair.Value[0];
                Vector3 position = ChunkMathHelper.LocalVertexToWorldPosition(chunk.Data,
                    index % (size + 1), index / (size + 1));

                float distance = Vector2.Distance(new Vector2(position.x, position.z), new Vector2(center.x, center.z));

                if (distance > radius)
                    continue;

                float falloff = Mathf.SmoothStep(1f, 0f, distance / radius);
                float height = chunk.Data.Vertexmap[index].Height;

                switch (mode)
                {
                    case Mode.Raise:
                        height += (lower ? -strength : strength) * falloff;
                        break;
                    case Mode.Smooth:
                        height = Mathf.Lerp(height, NeighbourAverage(vertices, pair.Key, height), strength * falloff);
                        break;
                    case Mode.Flatten:
                        height = Mathf.Lerp(height, flattenHeight, strength * falloff);
                        break;
                }

                heights[pair.Key] = height;

                foreach (var copy in pair.Value)
                    changed.Add(copy.chunk);
            }

            foreach (ChunkObject chunk in changed)
                Undo.RecordObject(chunk, "Terrain Brush");

            foreach (var pair in heights)
            {
                foreach (var (chunk, index) in vertices[pair.Key])
                {
                    VertexData vertex = chunk.Data.Vertexmap[index];
                    vertex.Height = pair.Value;
                    chunk.Data.Vertexmap[index] = vertex;
                }
            }

            foreach (ChunkObject chunk in changed)
            {
                chunk.RebuildMesh();
                EditorUtility.SetDirty(chunk);
            }

            SceneView.RepaintAll();
        }

        private static float NeighbourAverage(Dictionary<Vector2Int, List<(ChunkObject chunk, int index)>> vertices,
            Vector2Int key, float fallback)
        {
            float sum = 0f;
            int count = 0;

            foreach (Vector2Int offset in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
            {
                if (!vertices.TryGetValue(key + offset, out var copies))
                    continue;

                var (chunk, index) = copies[0];
                sum += chunk.Data.Vertexmap[index].Height;
                count++;
            }

            return count == 0 ? fallback : sum / count;
        }

        private void RebuildAll()
        {
            if (target is not ChunkObject selected)
                return;

            foreach (ChunkObject chunk in GetChunks(selected))
            {
                if (chunk.Data != null)
                    chunk.RebuildMesh();
            }
        }
    }
}
