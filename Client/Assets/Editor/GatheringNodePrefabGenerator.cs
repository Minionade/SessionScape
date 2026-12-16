using System.IO;
using UnityEditor;
using UnityEngine;

namespace SessionScape.Client.Assets.Editor
{
    public static class GatheringNodePrefabGenerator
    {
        private const string PrefabDirectory = "Client/Assets/Prefabs/GatheringNodes";
        private const string MaterialDirectory = "Client/Assets/Materials/GatheringNodes";
        private const string RegistryPath = "Client/Assets/Data/Asset Registry.asset";

        private static Material stoneMaterial;
        private static Material trunkMaterial;
        private static Material leafMaterial;
        private static Material waterMaterial;

        [MenuItem("SessionScape/Gathering/Generate Placeholder Node Prefabs")]
        public static void GeneratePlaceholderPrefabs()
        {
            EnsureFolder(PrefabDirectory);
            EnsureFolder(MaterialDirectory);

            stoneMaterial = GetOrCreateMaterial("Stone", new Color(0.38f, 0.39f, 0.40f));
            trunkMaterial = GetOrCreateMaterial("Trunk", new Color(0.30f, 0.17f, 0.08f));
            leafMaterial = GetOrCreateMaterial("Leaves", new Color(0.18f, 0.42f, 0.16f));
            waterMaterial = GetOrCreateMaterial("Water", new Color(0.12f, 0.48f, 0.72f));

            AssetRegistry registry = AssetDatabase.LoadAssetAtPath<AssetRegistry>(RegistryPath);
            if (registry == null)
            {
                Debug.LogError($"Could not find the Asset Registry at '{RegistryPath}'.");
                return;
            }

            if (registry.Entries == null)
                registry.Entries = new System.Collections.Generic.List<AssetRegistry.Entry>();

            int generatedCount = 0;

            foreach (GatheringNodeEntry entry in GatheringNodeCatalog.Entries)
            {
                GameObject prefab = CreatePrefab(entry);
                if (prefab == null)
                    continue;

                AssetRegistry.Entry registryEntry = registry.Entries.Find(
                    existing => existing.AssetId == entry.AssetId ||
                                existing.AssetLabel == entry.AssetLabel);

                if (registryEntry == null)
                {
                    registryEntry = new AssetRegistry.Entry();
                    registry.Entries.Add(registryEntry);
                }

                registryEntry.AssetId = entry.AssetId;
                registryEntry.AssetLabel = entry.AssetLabel;
                registryEntry.Prefab = prefab;

                generatedCount++;
            }

            EditorUtility.SetDirty(registry);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"Generated or refreshed {generatedCount} gathering node prefabs and updated the Asset Registry.");
        }

        private static GameObject CreatePrefab(GatheringNodeEntry entry)
        {
            GameObject root = new GameObject(entry.AssetLabel);

            WorldPropAsset worldAsset = root.AddComponent<WorldPropAsset>();
            SerializedObject serializedAsset = new SerializedObject(worldAsset);
            serializedAsset.FindProperty("assetId").intValue = entry.AssetId;
            serializedAsset.FindProperty("assetLabel").stringValue = entry.AssetLabel;
            serializedAsset.FindProperty("instanceId").intValue = 0;
            serializedAsset.ApplyModifiedPropertiesWithoutUndo();

            switch (entry.Skill)
            {
                case GatheringSkillCategory.Mining:
                    BuildMiningNode(root.transform, entry.AssetLabel);
                    break;

                case GatheringSkillCategory.Woodcutting:
                    BuildTreeNode(root.transform, entry.AssetLabel);
                    break;

                case GatheringSkillCategory.Fishing:
                    BuildFishingNode(root.transform, entry.AssetLabel);
                    break;
            }

            string prefabPath = $"{PrefabDirectory}/{entry.AssetLabel}.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);

            return prefab;
        }

        private static void BuildMiningNode(Transform parent, string assetLabel)
        {
            GameObject boulder = CreatePrimitive(
                PrimitiveType.Sphere,
                "Boulder",
                parent,
                new Vector3(0f, 0.42f, 0f),
                new Vector3(0.95f, 0.72f, 0.82f),
                stoneMaterial);

            Material oreMaterial = GetOreMaterial(assetLabel);

            CreatePrimitive(
                PrimitiveType.Sphere,
                "Ore Vein A",
                boulder.transform,
                new Vector3(-0.27f, 0.22f, -0.38f),
                new Vector3(0.25f, 0.16f, 0.12f),
                oreMaterial);

            CreatePrimitive(
                PrimitiveType.Sphere,
                "Ore Vein B",
                boulder.transform,
                new Vector3(0.25f, 0.05f, -0.35f),
                new Vector3(0.20f, 0.14f, 0.10f),
                oreMaterial);
        }

        private static void BuildTreeNode(Transform parent, string assetLabel)
        {
            float canopyHeight = assetLabel == "magic_tree" ? 2.0f : 1.55f;
            Material canopyMaterial = assetLabel == "magic_tree"
                ? GetOrCreateMaterial("MagicLeaves", new Color(0.42f, 0.22f, 0.66f))
                : leafMaterial;

            CreatePrimitive(
                PrimitiveType.Cylinder,
                "Trunk",
                parent,
                new Vector3(0f, 0.85f, 0f),
                new Vector3(0.24f, 0.85f, 0.24f),
                trunkMaterial);

            CreatePrimitive(
                PrimitiveType.Sphere,
                "Canopy",
                parent,
                new Vector3(0f, canopyHeight, 0f),
                new Vector3(1.15f, 1.05f, 1.15f),
                canopyMaterial);

            CreatePrimitive(
                PrimitiveType.Sphere,
                "Canopy Upper",
                parent,
                new Vector3(0.1f, canopyHeight + 0.48f, 0.08f),
                new Vector3(0.78f, 0.78f, 0.78f),
                canopyMaterial);
        }

        private static void BuildFishingNode(Transform parent, string assetLabel)
        {
            CreatePrimitive(
                PrimitiveType.Cylinder,
                "Water Marker",
                parent,
                new Vector3(0f, 0.025f, 0f),
                new Vector3(1.15f, 0.025f, 1.15f),
                waterMaterial);

            Material markerMaterial = GetOrCreateMaterial(
                "FishingMarker",
                new Color(0.35f, 0.82f, 0.92f));

            CreatePrimitive(
                PrimitiveType.Sphere,
                "Fishing Marker",
                parent,
                new Vector3(0f, 0.34f, 0f),
                new Vector3(0.24f, 0.24f, 0.24f),
                markerMaterial);

            if (assetLabel.Contains("harpoon") || assetLabel.Contains("shark"))
            {
                CreatePrimitive(
                    PrimitiveType.Cylinder,
                    "Marker Pole",
                    parent,
                    new Vector3(0.52f, 0.48f, 0f),
                    new Vector3(0.035f, 0.48f, 0.035f),
                    trunkMaterial);
            }
        }

        private static GameObject CreatePrimitive(
            PrimitiveType primitiveType,
            string objectName,
            Transform parent,
            Vector3 localPosition,
            Vector3 localScale,
            Material material)
        {
            GameObject child = GameObject.CreatePrimitive(primitiveType);
            child.name = objectName;
            child.transform.SetParent(parent, false);
            child.transform.localPosition = localPosition;
            child.transform.localScale = localScale;

            Renderer renderer = child.GetComponent<Renderer>();
            if (renderer != null)
                renderer.sharedMaterial = material;

            return child;
        }

        private static Material GetOreMaterial(string assetLabel)
        {
            Color color = new Color(0.78f, 0.43f, 0.18f);

            if (assetLabel == "tin_rock")
                color = new Color(0.68f, 0.70f, 0.72f);
            else if (assetLabel == "iron_rock")
                color = new Color(0.63f, 0.30f, 0.22f);
            else if (assetLabel == "coal_rock")
                color = new Color(0.12f, 0.13f, 0.15f);
            else if (assetLabel == "mithril_rock")
                color = new Color(0.25f, 0.55f, 0.83f);
            else if (assetLabel == "adamantite_rock")
                color = new Color(0.24f, 0.62f, 0.35f);
            else if (assetLabel == "runite_rock")
                color = new Color(0.25f, 0.78f, 0.78f);

            return GetOrCreateMaterial("Ore_" + assetLabel, color);
        }

        private static Material GetOrCreateMaterial(string materialName, Color color)
        {
            string path = $"{MaterialDirectory}/{materialName}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);

            if (material != null)
                return material;

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                shader = Shader.Find("Standard");
            if (shader == null)
                shader = Shader.Find("Unlit/Color");

            material = new Material(shader)
            {
                name = materialName,
                color = color
            };

            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;

            string parentPath = Path.GetDirectoryName(path).Replace("\\", "/");
            string folderName = Path.GetFileName(path);

            if (!AssetDatabase.IsValidFolder(parentPath))
                EnsureFolder(parentPath);

            AssetDatabase.CreateFolder(parentPath, folderName);
        }
    }
}