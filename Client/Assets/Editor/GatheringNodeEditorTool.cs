using System.Collections.Generic;
using SessionScape.Client.Assets.Scripts.World;
using SessionScape.Main.World;
using UnityEditor;
using UnityEditor.EditorTools;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SessionScape.Client.Assets.Editor
{
    /// <summary>
    /// Places server-recognized gathering resources directly onto a selected chunk.
    /// Select a ChunkObject, activate this tool, choose a resource, then click the terrain.
    /// </summary>
    [EditorTool("Gathering Node Painter", typeof(ChunkObject))]
    public class GatheringNodeEditorTool : EditorTool
    {
        private const string AssetRegistryPath = "Client/Assets/Data/Asset Registry.asset";

        private ChunkObject chunk;
        private AssetRegistry assetRegistry;

        private GatheringSkillCategory selectedSkill = GatheringSkillCategory.Mining;
        private int selectedEntryIndex;
        private float rotationY;
        private bool placementEnabled = true;

        private readonly List<GatheringNodeEntry> filteredEntries = new();

        private static readonly Rect PanelRect = new Rect(10f, 10f, 310f, 190f);

        public override GUIContent toolbarIcon =>
            EditorGUIUtility.IconContent("Prefab Icon");

        public override void OnToolGUI(EditorWindow window)
        {
            chunk = target as ChunkObject;
            if (chunk == null || chunk.Data == null)
                return;

            if (assetRegistry == null)
                assetRegistry = AssetDatabase.LoadAssetAtPath<AssetRegistry>(AssetRegistryPath);

            HandleUtility.AddDefaultControl(GUIUtility.GetControlID(FocusType.Passive));

            DrawToolPanel();
            HandlePlacementInput();
        }

        public override void OnActivated()
        {
            chunk = target as ChunkObject;
            assetRegistry = AssetDatabase.LoadAssetAtPath<AssetRegistry>(AssetRegistryPath);
            selectedEntryIndex = 0;
        }

        private void DrawToolPanel()
        {
            Handles.BeginGUI();
            GUILayout.BeginArea(PanelRect, EditorStyles.helpBox);

            GUILayout.Label("Gathering Node Painter", EditorStyles.boldLabel);

            selectedSkill = (GatheringSkillCategory)EditorGUILayout.EnumPopup(
                "Skill",
                selectedSkill);

            RefreshFilteredEntries();

            if (filteredEntries.Count == 0)
            {
                EditorGUILayout.HelpBox("No gathering nodes are configured for this skill.", MessageType.Warning);
            }
            else
            {
                selectedEntryIndex = Mathf.Clamp(selectedEntryIndex, 0, filteredEntries.Count - 1);

                string[] labels = new string[filteredEntries.Count];
                for (int i = 0; i < filteredEntries.Count; i++)
                    labels[i] = filteredEntries[i].AssetLabel;

                selectedEntryIndex = EditorGUILayout.Popup(
                    "Resource",
                    selectedEntryIndex,
                    labels);
            }

            rotationY = EditorGUILayout.Slider("Rotation", rotationY, 0f, 360f);
            placementEnabled = EditorGUILayout.Toggle("Place on Click", placementEnabled);

            GUILayout.Space(4f);

            if (GUILayout.Button("Generate / Refresh Placeholder Prefabs"))
            {
                GatheringNodePrefabGenerator.GeneratePlaceholderPrefabs();
                assetRegistry = AssetDatabase.LoadAssetAtPath<AssetRegistry>(AssetRegistryPath);
            }

            EditorGUILayout.HelpBox(
                placementEnabled
                    ? "Click a tile in the Scene view to place the selected node."
                    : "Placement is paused. Existing nodes can still be selected normally.",
                MessageType.Info);

            GUILayout.EndArea();
            Handles.EndGUI();
        }

        private void RefreshFilteredEntries()
        {
            filteredEntries.Clear();

            foreach (GatheringNodeEntry entry in GatheringNodeCatalog.Entries)
            {
                if (entry.Skill == selectedSkill)
                    filteredEntries.Add(entry);
            }

            if (selectedEntryIndex >= filteredEntries.Count)
                selectedEntryIndex = 0;
        }

        private void HandlePlacementInput()
        {
            Event current = Event.current;

            if (!placementEnabled ||
                current.type != EventType.MouseDown ||
                current.button != 0 ||
                PanelRect.Contains(current.mousePosition) ||
                filteredEntries.Count == 0)
            {
                return;
            }

            if (TryPlaceSelectedNode(current.mousePosition))
                current.Use();
        }

        private bool TryPlaceSelectedNode(Vector2 mousePosition)
        {
            if (assetRegistry == null)
            {
                Debug.LogError($"Could not load the Asset Registry at '{AssetRegistryPath}'.");
                return false;
            }

            GatheringNodeEntry entry = filteredEntries[selectedEntryIndex];

            if (!assetRegistry.TryGetPrefab(entry.AssetId, out GameObject prefab) || prefab == null)
            {
                Debug.LogError(
                    $"No prefab is registered for '{entry.AssetLabel}'. " +
                    "Use Generate / Refresh Placeholder Prefabs in the tool panel first.");
                return false;
            }

            if (chunk.MeshCollider == null)
                chunk.TryGetComponent(out MeshCollider meshCollider);

            MeshCollider collider = chunk.MeshCollider;
            if (collider == null)
            {
                chunk.TryGetComponent(out collider);
            }

            if (collider == null)
            {
                Debug.LogError("The selected chunk has no MeshCollider. Rebuild its mesh before placing nodes.");
                return false;
            }

            Ray ray = HandleUtility.GUIPointToWorldRay(mousePosition);
            if (!collider.Raycast(ray, out RaycastHit hit, 10000f))
                return false;

            Vector3 placementPosition = GetTileCenterPosition(hit.point);

            GameObject instance = PrefabUtility.InstantiatePrefab(
                prefab,
                chunk.transform) as GameObject;

            if (instance == null)
                return false;

            Undo.RegisterCreatedObjectUndo(instance, $"Place {entry.AssetLabel}");
            instance.transform.position = placementPosition;
            instance.transform.rotation = Quaternion.Euler(0f, rotationY, 0f);
            instance.transform.localScale = Vector3.one;

            EditorUtility.SetDirty(chunk);
            EditorSceneManager.MarkSceneDirty(chunk.gameObject.scene);
            Selection.activeGameObject = instance;

            SceneView.RepaintAll();
            return true;
        }

        private Vector3 GetTileCenterPosition(Vector3 hitPosition)
        {
            float tileSize = WorldConstants.TileSize;
            float chunkWorldSize = WorldConstants.ChunkSize * tileSize;
            float halfChunkSize = chunkWorldSize * 0.5f;

            float localX = hitPosition.x - chunk.transform.position.x + halfChunkSize;
            float localZ = hitPosition.z - chunk.transform.position.z + halfChunkSize;

            int tileX = Mathf.Clamp(
                Mathf.FloorToInt(localX / tileSize),
                0,
                WorldConstants.ChunkSize - 1);

            int tileZ = Mathf.Clamp(
                Mathf.FloorToInt(localZ / tileSize),
                0,
                WorldConstants.ChunkSize - 1);

            float worldX = chunk.transform.position.x - halfChunkSize + (tileX + 0.5f) * tileSize;
            float worldZ = chunk.transform.position.z - halfChunkSize + (tileZ + 0.5f) * tileSize;
            float worldY = chunk.transform.position.y + chunk.Data.GetTileHeight(tileX, tileZ);

            return new Vector3(worldX, worldY, worldZ);
        }
    }
}