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
            Transform oldDecoration = root.transform.Find("Deco");
            if (oldDecoration != null) UnityEngine.Object.DestroyImmediate(oldDecoration.gameObject);
            foreach (ProBuilderMesh mesh in root.GetComponentsInChildren<ProBuilderMesh>(true))
            {
                bool isFloor = mesh.transform.IsChildOf(root.transform.Find("Floor"));
                ApplyStone(mesh, isFloor ? floorMaterial : wallMaterial);
            }

            Transform decoration = Group(root.transform, "Deco");
            Transform store = Group(decoration, "SideStore");
            Add(store, "Furniture/Cupboard_01", -25f, 5.04f, 25f, 1f, 0f, 0f, 90f);
            Add(store, "Barrels_Preset_01", -33.1f, 5.75f, 4f, 1.2f);
            Add(store, "Jugs_Preset_03", -31.1f, 6.08f, -15f);
            Add(store, "Bucket_01", -29.9f, 6.1f, 8f);

            Transform entrance = Group(decoration, "EntranceStorage");
            Add(entrance, "Barrels_Preset_03", -31.0f, -5.95f, 8f, 1.3f);
            Add(entrance, "Jug_02", -28.95f, -6.15f, -15f, 1.2f);
            Add(entrance, "Jug_03", -28.25f, -5.7f, 42f, 1f, 0f, 0f, 90f);
            Add(entrance, "Furniture/Ladder_01", -25.1f, -4.2f, 27f, 1.25f, 0f, 90f);

            Transform benches = Group(decoration, "WallBenches");
            Add(benches, "Furniture/Bench_Wooden_01", -16f, 5.8f, 17f, 1.35f);
            Add(benches, "Furniture/Bench_Wooden_01", -11f, 3.4f, -24f, 1.35f, 0f, 95f);
            Add(benches, "Jug_02", -9.2f, 5.6f, 52f, 1f, 0f, 0f, 90f);
            Add(benches, "Furniture/Bench_Wooden_01", 7.5f, -3.2f, 27f, 1.35f, 0f, 165f);
            Add(benches, "Furniture/Bench_Wooden_01", 24.7f, 4f, -40f, 1.35f, 0f, -95f);

            Transform supplies = Group(decoration, "WallSupplies");
            Add(supplies, "Furniture/Cupboard_01", -18.5f, 3.7f, 25f, 1f, 0f, 0f, 90f);
            Add(supplies, "Furniture/Cupboard_02", -3f, -3.6f, 65f, 1f, 0f, 90f);
            Add(supplies, "Furniture/Cupboard_03", 16f, 3.8f, -30f, 1f, 0f, 0f, 90f);
            Add(supplies, "Barrel_01", -0.8f, 4.65f, -18f, 1.2f, 0f, 0f, 90f);
            Add(supplies, "Barrel_02", 1.5f, 3.25f, 48f, 1.2f, 0f, 0f, 90f);
            Add(supplies, "Barrel_01", 2.9f, 5.6f, 26f, 1.2f);
            Add(supplies, "Jug_01", 3.8f, 4.4f, 35f, 1.1f, 0f, 0f, 90f);
            Add(supplies, "Jugs_Preset_02", 18.5f, 6f, -8f, 1.1f);
            Add(supplies, "Barrel_01", 20.8f, 4.15f, 32f, 1.2f, 0f, 0f, 90f);
            Add(supplies, "Jug_03", -19.5f, -5.45f, 46f, 1.1f, 0f, 0f, 90f);
            Add(supplies, "Bucket_01", -17.7f, -4.6f, -28f, 1f, 0f, 110f);
            Add(supplies, "Barrels_Preset_01", -11.6f, -5.75f, -6f, 1.25f);
            Add(supplies, "Jug_03", -9.35f, -6.17f, 30f, 1f, 0f, 0f, 90f);

            Transform counter = Group(decoration, "ServiceCounter");
            const float counterTop = 0.705f;
            Add(counter, "Books And Alchemy/Books_Preset_05", 2.25f, -6.12f, -12f, 1f, counterTop);
            Add(counter, "Books And Alchemy/Paper_02", 3.05f, -5.96f, 18f, 1.2f, counterTop);
            Add(counter, "Books And Alchemy/Cup_01", 3.55f, -5.7f, 35f, 1f, counterTop, 0f, 90f);
            Extinguish(Add(counter, "Candle_03", 1.55f, -6.32f, 0f, 1f, counterTop));
            Add(counter, "Bucket_01", 11.3f, -6.25f, 20f, 1f, counterTop);
            Add(counter, "Jug_02", 12.2f, -6.17f, -8f, 1f, counterTop);
            Extinguish(Add(counter, "Candle_02", 18.7f, -6.32f, 0f, 1f, counterTop, 0f, 90f));
            Add(counter, "Jug_03", 20.2f, -6.16f, 12f, 1f, counterTop, 0f, 90f);
            Add(counter, "Books And Alchemy/Bottle_01", 21.5f, -5.7f, 0f, 1f, counterTop, 0f, 90f);

            Transform exit = Group(decoration, "ExitStorage");
            Add(exit, "Barrels_Preset_04", 30.4f, -5.94f, -4f, 1.25f);
            Add(exit, "Furniture/Cupboard_01", 28.8f, -3.6f, -20f, 1f, 0f, 90f);
            Add(exit, "Bucket_01", 32.9f, -4.3f, 63f, 1f, 0f, 0f, 95f);
            Add(exit, "Furniture/Cupboard_01", 31.7f, 6.24f, 90f);
            Add(exit, "Jug_02", 29.7f, 5.3f, 58f, 1.1f, 0f, 0f, 90f);
            Add(exit, "Barrel_02", 30.7f, 2.9f, -32f, 1.2f, 0f, 0f, 90f);

            Transform debris = Group(decoration, "SpilledContents");
            Add(debris, "Books And Alchemy/Books_Preset_01", -27f, 3.7f, 33f);
            Add(debris, "Books And Alchemy/Book_04", -24.2f, 3.43f, -20f);
            Add(debris, "Books And Alchemy/Book_06", -20.2f, 2.1f, 35f);
            Add(debris, "Books And Alchemy/Book_01", -17f, 2f, -42f);
            Add(debris, "Books And Alchemy/Books_Preset_05", -16f, 3.1f, 70f);
            Add(debris, "Books And Alchemy/Book_02", -4.7f, -2.1f, -35f);
            Add(debris, "Books And Alchemy/Book_03", -1.4f, -2.2f, 61f);
            Add(debris, "Books And Alchemy/Books_Preset_01", 13.1f, 3f, 43f);
            Add(debris, "Books And Alchemy/Book_06", 15.3f, 1.45f, -29f);
            Add(debris, "Books And Alchemy/Book_04", 18.6f, 2f, 16f);
            Add(debris, "Books And Alchemy/Book_02", 27.3f, -1.9f, 66f);
            Add(debris, "Books And Alchemy/Books_Preset_05", 30.3f, -2f, 26f);
            Add(debris, "Books And Alchemy/Bottle_01", 22.8f, -4.2f, 50f, 1f, 0f, 0f, 90f);
            Add(debris, "Books And Alchemy/Cup_01", 4.1f, -4.3f, 34f, 1f, 0f, 0f, 90f);
            float[,] papers =
            {
                { -19f, 1.2f, 23f }, { -17.2f, 0.4f, -45f }, { -13f, -0.8f, 62f },
                { -4f, -1f, -23f }, { 2.4f, -3.6f, 19f }, { 6.1f, -0.5f, 67f },
                { 13f, 1f, -32f }, { 17.2f, 0.3f, 42f }, { 19f, 1.3f, -11f },
                { 26.4f, -0.8f, 68f }, { 28.4f, -1.4f, -29f }, { 31.5f, 0.5f, 37f }
            };
            for (int i = 0; i < papers.GetLength(0); i++)
                Add(debris, "Books And Alchemy/Paper_02", papers[i, 0], papers[i, 1], papers[i, 2], 1.4f);

            Transform lighting = Group(decoration, "Lighting");
            AddLight(lighting, -33.4f, -4.7f, true);
            AddLight(lighting, -30.4f, 4.75f, false);
            AddLight(lighting, -20.5f, 2.8f, false, 50f, 88f);
            AddLight(lighting, -18.2f, -5.9f, true);
            AddLight(lighting, -7.9f, 5.9f, false, 12f);
            AddLight(lighting, -0.6f, -3.5f, false, -35f, 92f);
            AddLight(lighting, 5.3f, 5.9f, true);
            AddLight(lighting, 10.2f, -3.6f, false, 18f, 90f);
            AddLight(lighting, 21.6f, 2.4f, true);
            AddLight(lighting, 25.7f, -4.9f, false, 37f);
            AddLight(lighting, 33.6f, 4.8f, true);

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
            return "Chaotic transition corridor saved with toppled furniture, spilled belongings and failed lights.";
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void AddLight(Transform parent, float x, float z, bool burning, float yaw = 0f, float pitch = 0f)
    {
        GameObject candle = Add(parent, "Candlestick_Floor_02_Lit", x, z, yaw, 1f, 0f, pitch);
        Light light = candle.GetComponentInChildren<Light>();
        light.range = 6f;
        PrefabUtility.RecordPrefabInstancePropertyModifications(light);
        if (!burning) Extinguish(candle);
    }

    private static void Extinguish(GameObject candle)
    {
        foreach (Light light in candle.GetComponentsInChildren<Light>(true))
        {
            light.enabled = false;
            PrefabUtility.RecordPrefabInstancePropertyModifications(light);
        }
        foreach (ParticleSystem flame in candle.GetComponentsInChildren<ParticleSystem>(true))
        {
            flame.gameObject.SetActive(false);
            PrefabUtility.RecordPrefabInstancePropertyModifications(flame.gameObject);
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
        Vector3 placement = parent.TransformPoint(new Vector3(x, bottom, z));
        instance.transform.position += new Vector3(placement.x - bounds.center.x, placement.y + 0.005f - bounds.min.y, placement.z - bounds.center.z);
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
