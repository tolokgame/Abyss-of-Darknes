using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.ProBuilder;
using UnityEngine.SceneManagement;

public static class DecorateFirstLevelPart6
{
    public const string PrefabPath = "Assets/Prototype Preffabs/levelPrototypes/FirstLevelPart6.prefab";
    private const string PropsPath = "Assets/Multistory Dungeons 2/Prefabs/Props/";
    private const string MaterialPath = "Assets/Texture_and_materials/Paving_stone/Paving_stone(01)/Materials/";

    public static string Build()
    {
        PrefabStage stage = PrefabStageUtility.GetCurrentPrefabStage();
        if (stage != null && stage.assetPath == PrefabPath)
        {
            if (stage.scene.isDirty) throw new InvalidOperationException("Save pending prefab edits before rebuilding decoration.");
            StageUtility.GoToMainStage();
        }

        Material wallMaterial = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath + "Paving_stone(01)_Albedo.mat");
        Material floorMaterial = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath + "Paving_stone(01)_Ao.mat");
        GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            foreach (ProBuilderMesh mesh in root.GetComponentsInChildren<ProBuilderMesh>(true))
            {
                bool isFloor = mesh.transform.IsChildOf(root.transform.Find("Floor"));
                ApplyStone(mesh, isFloor ? floorMaterial : wallMaterial);
            }

            Transform oldDecoration = root.transform.Find("Deco");
            if (oldDecoration != null) UnityEngine.Object.DestroyImmediate(oldDecoration.gameObject);
            Transform decoration = Group(root.transform, "Deco");
            Transform store = Group(decoration, "SideStore");
            Add(store, "Furniture/Cupboard_01", -24.4f, 6.24f, 90f);
            Add(store, "Barrels_Preset_01", -33.1f, 5.75f, 4f, 1.2f);
            Add(store, "Jugs_Preset_03", -31.1f, 6.08f, -15f);
            Add(store, "Bucket_01", -24.5f, 4.4f, 8f);

            Transform entrance = Group(decoration, "EntranceStorage");
            Add(entrance, "Barrels_Preset_03", -31.0f, -5.95f, 8f, 1.3f);
            Add(entrance, "Jug_02", -28.95f, -6.15f, -15f, 1.2f);
            Add(entrance, "Jug_03", -28.25f, -6.3f, 12f);
            Add(entrance, "Furniture/Ladder_01", -25.1f, -6.28f, 0f, 1.25f, 0f, 10f);

            Transform benches = Group(decoration, "WallBenches");
            Add(benches, "Furniture/Bench_Wooden_01", -16f, 5.95f, 0f, 1.35f);
            Add(benches, "Furniture/Bench_Wooden_01", -11.5f, 5.95f, -2f, 1.35f);
            Add(benches, "Jug_02", -9.2f, 6.22f, 10f);
            Add(benches, "Furniture/Bench_Wooden_01", 9f, 5.95f, 2f, 1.35f);
            Add(benches, "Furniture/Bench_Wooden_01", 26f, 5.95f, -3f, 1.35f);

            Transform supplies = Group(decoration, "WallSupplies");
            Add(supplies, "Furniture/Cupboard_02", -3.0f, 6.24f, 90f);
            Add(supplies, "Barrels_Preset_04", 0.1f, 6.02f, 180f, 1.15f);
            Add(supplies, "Jug_01", 2.8f, 6.15f, -12f, 1.1f);
            Add(supplies, "Jugs_Preset_02", 17.7f, 6.13f, -8f, 1.1f);
            Add(supplies, "Barrel_01", 19.9f, 6.12f, 8f, 1.2f);
            Add(supplies, "Jug_03", -19.5f, -6.25f, 0f, 1.1f);
            Add(supplies, "Bucket_01", -18.7f, -6.13f, -8f);
            Add(supplies, "Barrels_Preset_01", -11.6f, -5.75f, -6f, 1.25f);
            Add(supplies, "Jug_03", -9.35f, -6.17f, 30f, 1f, 0f, 0f, 90f);

            Transform counter = Group(decoration, "ServiceCounter");
            const float counterTop = 0.705f;
            Add(counter, "Books And Alchemy/Books_Preset_05", 2.25f, -6.12f, -12f, 1f, counterTop);
            Add(counter, "Books And Alchemy/Paper_02", 3.05f, -5.96f, 18f, 1.2f, counterTop);
            Add(counter, "Books And Alchemy/Cup_01", 3.55f, -6.34f, -15f, 1f, counterTop);
            Add(counter, "Candle_03", 1.55f, -6.32f, 0f, 1f, counterTop);
            Add(counter, "Bucket_01", 11.3f, -6.25f, 20f, 1f, counterTop);
            Add(counter, "Jug_02", 12.2f, -6.17f, -8f, 1f, counterTop);
            Add(counter, "Candle_02", 18.7f, -6.32f, 0f, 1f, counterTop);
            Add(counter, "Jug_03", 20.2f, -6.16f, 12f, 1f, counterTop);
            Add(counter, "Jug_02", 20.85f, -6.25f, -18f, 1f, counterTop);
            Add(counter, "Books And Alchemy/Bottle_01", 21.5f, -6.4f, 0f, 1f, counterTop);

            Transform exit = Group(decoration, "ExitStorage");
            Add(exit, "Barrels_Preset_04", 30.4f, -5.94f, -4f, 1.25f);
            Add(exit, "Bucket_01", 32.9f, -6.15f, 10f);
            Add(exit, "Furniture/Cupboard_01", 31.7f, 6.24f, 90f);
            Add(exit, "Jug_02", 29.7f, 6.15f, 18f, 1.1f);

            Transform lighting = Group(decoration, "Lighting");
            float[,] lights =
            {
                { -33.4f, -4.7f }, { -30.4f, 4.75f }, { -20.7f, 5.8f },
                { -18.2f, -5.9f }, { -7.9f, 5.9f }, { -1.6f, -5.9f },
                { 5.3f, 5.9f }, { 10f, -4.9f }, { 21.6f, 5.9f },
                { 25.7f, -4.9f }, { 33.6f, 4.8f }
            };
            for (int i = 0; i < lights.GetLength(0); i++)
            {
                GameObject candle = Add(lighting, "Candlestick_Floor_02_Lit", lights[i, 0], lights[i, 1], 0f);
                Light light = candle.GetComponentInChildren<Light>();
                light.range = 6f;
                PrefabUtility.RecordPrefabInstancePropertyModifications(light);
            }

            Transform architecture = Group(decoration, "StoneSupports");
            float[] supports = { -20f, -8f, 4f, 16f, 28f };
            foreach (float x in supports)
            {
                StoneBlock(architecture, "NorthPier", new Vector3(x, 2.99f, 6.72f), new Vector3(0.6f, 5.98f, 0.34f), wallMaterial);
                float baseHeight = x >= 0f && x <= 25f ? 0.7f : 0f;
                StoneBlock(architecture, "SouthPier", new Vector3(x, (5.98f + baseHeight) * 0.5f, -6.72f), new Vector3(0.6f, 5.98f - baseHeight, 0.34f), wallMaterial);
                StoneBlock(architecture, "CeilingRib", new Vector3(x, 5.78f, 0f), new Vector3(0.6f, 0.4f, 13.8f), wallMaterial);
            }
            StoneBlock(decoration, "Roof", new Vector3(0f, 6.12f, 0f), new Vector3(72.72f, 0.26f, 15.8f), floorMaterial);

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            return "Corridor decoration saved with wall storage, benches, candlesticks, stone supports and a ceiling.";
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static Transform Group(Transform parent, string name)
    {
        GameObject group = new GameObject(name);
        group.transform.SetParent(parent, false);
        return group.transform;
    }

    private static GameObject Add(Transform parent, string name, float x, float z, float yaw,
        float scale = 1f, float bottom = 0f, float pitch = 0f, float roll = 0f)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PropsPath + name + ".prefab");
        if (prefab == null) throw new InvalidOperationException("Missing decoration prefab: " + name);
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        instance.transform.localPosition = new Vector3(x, 0f, z);
        instance.transform.localRotation = Quaternion.Euler(pitch, yaw, roll);
        instance.transform.localScale = Vector3.one * scale;
        MeshRenderer[] renderers = instance.GetComponentsInChildren<MeshRenderer>();
        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        instance.transform.position += Vector3.up * (parent.TransformPoint(new Vector3(0f, bottom, 0f)).y + 0.005f - bounds.min.y);
        PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
        return instance;
    }

    private static void StoneBlock(Transform parent, string name, Vector3 position, Vector3 size, Material material)
    {
        ProBuilderMesh mesh = ShapeGenerator.GenerateCube(PivotLocation.Center, size);
        SceneManager.MoveGameObjectToScene(mesh.gameObject, parent.gameObject.scene);
        mesh.name = name;
        mesh.transform.SetParent(parent, false);
        mesh.transform.localPosition = position;
        ApplyStone(mesh, material);
        mesh.gameObject.AddComponent<BoxCollider>().size = size;
    }

    private static void ApplyStone(ProBuilderMesh mesh, Material material)
    {
        foreach (Face face in mesh.faces)
        {
            AutoUnwrapSettings uv = face.uv;
            uv.useWorldSpace = true;
            uv.fill = AutoUnwrapSettings.Fill.Tile;
            uv.scale = Vector2.one;
            face.uv = uv;
            face.manualUV = false;
        }
        mesh.GetComponent<MeshRenderer>().sharedMaterial = material;
        mesh.ToMesh();
        mesh.Refresh();
        EditorUtility.SetDirty(mesh);
    }
}
