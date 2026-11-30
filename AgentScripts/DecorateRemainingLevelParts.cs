using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.ProBuilder;
using UnityEngine.SceneManagement;

public static class LevelDecorationTools
{
    public static string Path(int part) => "Assets/Prototype Preffabs/levelPrototypes/FirstLevelPart" + part + ".prefab";
    public static Material Wall => AssetDatabase.LoadAssetAtPath<Material>("Assets/Texture_and_materials/Paving_stone/Paving_stone(01)/Materials/Paving_stone(01)_Albedo.mat");
    public static Material Floor => AssetDatabase.LoadAssetAtPath<Material>("Assets/Texture_and_materials/Paving_stone/Paving_stone(01)/Materials/Paving_stone(01)_Ao.mat");

    public static GameObject Open(int part)
    {
        PrefabStage stage = PrefabStageUtility.GetCurrentPrefabStage();
        if (stage != null)
        {
            if (stage.scene.isDirty) throw new InvalidOperationException("Save pending prefab edits first.");
            StageUtility.GoToMainStage();
        }
        GameObject root = PrefabUtility.LoadPrefabContents(Path(part));
        Transform old = root.transform.Find("Deco");
        if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
        foreach (ProBuilderMesh mesh in root.GetComponentsInChildren<ProBuilderMesh>(true))
        {
            bool floor = mesh.transform.IsChildOf(root.transform.Find("Floor")) || mesh.name.StartsWith("Stairs");
            StoneMaterial(mesh, floor ? Floor : Wall);
        }
        return root;
    }

    public static Transform Group(Transform parent, string name)
    {
        GameObject group = new GameObject(name);
        group.transform.SetParent(parent, false);
        return group.transform;
    }

    public static GameObject Prop(Transform parent, string name, float x, float z, float yaw = 0f,
        float scale = 1f, float bottom = 0f, float pitch = 0f, float roll = 0f)
    {
        string path = "Assets/Multistory Dungeons 2/Prefabs/Props/" + name + ".prefab";
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null) throw new InvalidOperationException("Missing decoration asset: " + path);
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        instance.transform.localPosition = new Vector3(x, 0f, z);
        instance.transform.localRotation = Quaternion.Euler(pitch, yaw, roll);
        instance.transform.localScale = Vector3.one * scale;
        MeshRenderer[] renderers = instance.GetComponentsInChildren<MeshRenderer>();
        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        Vector3 target = parent.TransformPoint(new Vector3(x, bottom, z));
        instance.transform.position += new Vector3(target.x - bounds.center.x, target.y + 0.005f - bounds.min.y, target.z - bounds.center.z);
        PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
        return instance;
    }

    public static void Lamp(Transform parent, float x, float z, float bottom = 0f, float range = 7f)
    {
        GameObject candle = Prop(parent, "Candlestick_Floor_02_Lit", x, z, 0f, 1f, bottom);
        Light light = candle.GetComponentInChildren<Light>();
        light.range = range;
        PrefabUtility.RecordPrefabInstancePropertyModifications(light);
    }

    public static void Glow(Transform parent, string name, Vector3 position, Color color, float intensity, float range)
    {
        Transform holder = Group(parent, name);
        holder.localPosition = position;
        Light light = holder.gameObject.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.range = range;
    }

    public static void Block(Transform parent, string name, Vector3 position, Vector3 size, Material material)
    {
        ProBuilderMesh mesh = ShapeGenerator.GenerateCube(PivotLocation.Center, size);
        SceneManager.MoveGameObjectToScene(mesh.gameObject, parent.gameObject.scene);
        mesh.name = name;
        mesh.transform.SetParent(parent, false);
        mesh.transform.localPosition = position;
        StoneMaterial(mesh, material);
        mesh.gameObject.AddComponent<BoxCollider>().size = size;
    }

    private static void StoneMaterial(ProBuilderMesh mesh, Material material)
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

    public static string Save(GameObject root, int part)
    {
        PrefabUtility.SaveAsPrefabAsset(root, Path(part));
        return "Saved FirstLevelPart" + part;
    }

    public static string Preview(int part, float x, float y, float z, float pitch, float yaw, float size)
    {
        PrefabStage stage = PrefabStageUtility.OpenPrefab(Path(part));
        SceneView view = SceneView.lastActiveSceneView;
        view.sceneLighting = false;
        view.sceneViewState.showFog = false;
        view.drawGizmos = false;
        view.showGrid = false;
        Selection.activeObject = null;
        view.LookAt(stage.prefabContentsRoot.transform.TransformPoint(new Vector3(x, y, z)), Quaternion.Euler(pitch, yaw, 0f), size, false, true);
        view.Repaint();
        return "Previewing part " + part;
    }

    public static string Capture(int part, string label)
    {
        bool fog = RenderSettings.fog;
        RenderTexture previous = RenderTexture.active;
        Camera source = SceneView.lastActiveSceneView.camera;
        RenderTexture oldTarget = source.targetTexture;
        RenderTexture target = RenderTexture.GetTemporary(1600, 1000, 24);
        Texture2D pixels = new Texture2D(1600, 1000, TextureFormat.RGB24, false);
        try
        {
            RenderSettings.fog = false;
            source.targetTexture = target;
            source.Render();
            RenderTexture.active = target;
            pixels.ReadPixels(new Rect(0, 0, 1600, 1000), 0, 0);
            pixels.Apply();
            string path = "Library/LevelDecoration/part" + part + "-" + label + ".png";
            File.WriteAllBytes(path, pixels.EncodeToPNG());
            return path;
        }
        finally
        {
            RenderSettings.fog = fog;
            source.targetTexture = oldTarget;
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            UnityEngine.Object.DestroyImmediate(pixels);
        }
    }
}


public static class DecorateFirstLevelPart5
{
    public static string Build()
    {
        GameObject root = LevelDecorationTools.Open(5);
        try
        {
            Transform deco = LevelDecorationTools.Group(root.transform, "Deco");
            Transform shelves = LevelDecorationTools.Group(deco, "ForbiddenLibrary");
            float[] columns = { -28f, -20f, -12f, 0f, 12f, 20f, 28f };
            for (int i = 0; i < columns.Length; i++)
            {
                LevelDecorationTools.Prop(shelves, "Furniture/Cupboard_Big_Preset_0" + (i % 3 + 1), columns[i], 17.3f, 90f, 1.35f);
                LevelDecorationTools.Prop(shelves, "Furniture/Cupboard_Preset_0" + (i % 5 + 1), columns[i], -17.3f, -90f, 1.35f);
            }
            foreach (float z in new[] { -12f, 12f })
            {
                LevelDecorationTools.Prop(shelves, "Furniture/Cupboard_Preset_02", -34.1f, z, 0f, 1.35f);
                LevelDecorationTools.Prop(shelves, "Furniture/Cupboard_Big_Preset_02", 34.1f, z, 180f, 1.35f);
            }
            LevelDecorationTools.Prop(shelves, "Furniture/Cupboard_01", -22f, 12.8f, 25f, 1f, 0f, 0f, 90f);
            LevelDecorationTools.Prop(shelves, "Furniture/Bench_Wooden_01", 23f, -12.5f, -24f, 1.3f, 0f, 150f);

            Transform aftermath = LevelDecorationTools.Group(deco, "FailedRitual");
            for (int i = 0; i < 18; i++)
            {
                float x = -28f + (i % 6) * 10.5f;
                float z = i < 6 ? -13.2f : i < 12 ? 13.1f : -15.3f;
                LevelDecorationTools.Prop(aftermath, "Books And Alchemy/Book_0" + (i % 6 + 1), x + Mathf.Sin(i * 2f), z + Mathf.Cos(i), i * 47f, 1.4f);
                LevelDecorationTools.Prop(aftermath, "Books And Alchemy/Potion_0" + (i % 4 + 1), x + 1.1f, z - 0.9f, i * 31f, 1.4f, 0f, 0f, i % 3 == 0 ? 90f : 0f);
            }
            for (int i = 0; i < 10; i++)
            {
                float x = -30f + i * 6.5f;
                LevelDecorationTools.Prop(aftermath, "Books And Alchemy/Paper_02", x, i % 2 == 0 ? 11.3f : -11.5f, i * 37f, 1.6f);
            }
            LevelDecorationTools.Prop(aftermath, "Furniture/Table_Preset_06", -28f, -12f, 18f, 1.5f);
            LevelDecorationTools.Prop(aftermath, "Furniture/Table_Preset_05", 27f, 12.3f, -16f, 1.5f);
            LevelDecorationTools.Prop(aftermath, "Books And Alchemy/Retort_Preset_01", 24f, -15f, -20f, 1.5f);

            Transform altar = LevelDecorationTools.Group(deco, "CandlePentagram");
            Vector2 center = new Vector2(0.03f, -0.86f);
            Vector2[] tips = new Vector2[5];
            for (int i = 0; i < 5; i++)
            {
                float angle = (90f + i * 72f) * Mathf.Deg2Rad;
                tips[i] = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 1.3f;
            }
            List<Vector2> placedCandles = new List<Vector2>();
            for (int edge = 0; edge < 5; edge++)
            {
                for (int step = 0; step < 8; step++)
                {
                    Vector2 point = Vector2.Lerp(tips[edge], tips[(edge + 2) % 5], step / 8f);
                    bool overlaps = placedCandles.Exists(placed => Vector2.Distance(placed, point) < 0.14f);
                    if (overlaps) continue;
                    placedCandles.Add(point);
                    GameObject candle = LevelDecorationTools.Prop(altar, step % 2 == 0 ? "Candle_03" : "Candle_02", point.x, point.y, edge * 72f, 0.65f, 13.45f);
                    foreach (Light light in candle.GetComponentsInChildren<Light>())
                    {
                        light.intensity = 0.08f;
                        light.range = 0.65f;
                        PrefabUtility.RecordPrefabInstancePropertyModifications(light);
                    }
                }
                float angle = (90f + edge * 72f) * Mathf.Deg2Rad;
                LevelDecorationTools.Lamp(altar, center.x + Mathf.Cos(angle) * 3.8f, center.y + Mathf.Sin(angle) * 3.8f, 11.4f, 5f);
            }
            LevelDecorationTools.Prop(altar, "Books And Alchemy/Book_06", center.x, center.y, 15f, 1.2f, 13.45f);
            LevelDecorationTools.Glow(altar, "RitualGlow", new Vector3(0f, 14.6f, -0.86f), new Color(1f, 0.37f, 0.17f), 3f, 7f);

            Transform lights = LevelDecorationTools.Group(deco, "Lighting");
            foreach (float x in new[] { -30f, -16f, 16f, 30f })
            {
                LevelDecorationTools.Lamp(lights, x, 15f);
                LevelDecorationTools.Lamp(lights, x, -15f);
            }
            LevelDecorationTools.Lamp(lights, -11f, -6f);
            LevelDecorationTools.Lamp(lights, 11f, 6f);

            Transform structure = LevelDecorationTools.Group(deco, "UpperChamber");
            LevelDecorationTools.Block(structure, "NorthUpperWall", new Vector3(0f, 11.4f, 19.14f), new Vector3(72.72f, 10.8f, 1.02f), LevelDecorationTools.Wall);
            LevelDecorationTools.Block(structure, "SouthUpperWall", new Vector3(0f, 11.4f, -19.14f), new Vector3(72.72f, 10.8f, 1.02f), LevelDecorationTools.Wall);
            LevelDecorationTools.Block(structure, "WestUpperWall", new Vector3(-35.85f, 11.4f, 0f), new Vector3(1.02f, 10.8f, 39.44f), LevelDecorationTools.Wall);
            LevelDecorationTools.Block(structure, "EastUpperWall", new Vector3(35.85f, 11.4f, 0f), new Vector3(1.02f, 10.8f, 39.44f), LevelDecorationTools.Wall);
            LevelDecorationTools.Block(structure, "Roof", new Vector3(0f, 16.95f, 0f), new Vector3(72.72f, 0.3f, 39.5f), LevelDecorationTools.Floor);
            return LevelDecorationTools.Save(root, 5);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }
}
