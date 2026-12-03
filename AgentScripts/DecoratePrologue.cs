using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.ProBuilder;

public static class DecoratePrologue
{
    private const string PropsPath = "Assets/Multistory Dungeons 2/Prefabs/Props/";
    private const string MaterialPath = "Assets/Texture_and_materials/Paving_stone/Paving_stone(01)/Materials/";

    private static string PrefabPath(int part) => "Assets/Prototype Preffabs/PrologueAlpha/PrologueAlpha" + part + ".prefab";
    private static Material Wall => AssetDatabase.LoadAssetAtPath<Material>(MaterialPath + "Paving_stone(01)_Albedo.mat");
    private static Material Floor => AssetDatabase.LoadAssetAtPath<Material>(MaterialPath + "Paving_stone(01)_Ao.mat");
    private static Material Wood => AssetDatabase.LoadAssetAtPath<GameObject>(PropsPath + "Furniture/Bench_Wooden_01.prefab").GetComponentInChildren<MeshRenderer>().sharedMaterial;
    private static Material Metal => AssetDatabase.LoadAssetAtPath<GameObject>(PropsPath + "Candlestick_01.prefab").GetComponentInChildren<MeshRenderer>().sharedMaterial;

    public static string Build(int part)
    {
        if (part < 5 || part > 10) throw new ArgumentOutOfRangeException(nameof(part));
        PrefabStage stage = PrefabStageUtility.GetCurrentPrefabStage();
        if (stage != null)
        {
            if (stage.scene.isDirty) throw new InvalidOperationException("Save pending prefab edits first.");
            StageUtility.GoToMainStage();
        }
        GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath(part));
        try
        {
            Transform previous = root.transform.Find("Deco");
            if (previous != null) UnityEngine.Object.DestroyImmediate(previous.gameObject);
            Bounds floor = FloorBounds(root);
            foreach (ProBuilderMesh mesh in root.GetComponentsInChildren<ProBuilderMesh>(true))
            {
                string path = AnimationUtility.CalculateTransformPath(mesh.transform, root.transform);
                ApplyStone(mesh, path.StartsWith("Floor") || path.StartsWith("Stairs") ? Floor : Wall);
            }
            Transform deco = Group(root.transform, "Deco");
            deco.position = floor.center;
            float ceiling = 0f;
            foreach (MeshRenderer wall in root.transform.Find("Walls").GetComponentsInChildren<MeshRenderer>())
                ceiling = Mathf.Max(ceiling, wall.bounds.max.y - floor.center.y);

            switch (part)
            {
                case 8: StairHall(root, deco, ceiling); break;
                default: throw new NotSupportedException("Decoration is not implemented for this part yet.");
            }
            Box(deco, "Roof", new Vector3(0f, ceiling + 0.15f, 0f), new Vector3(floor.size.x, 0.3f, floor.size.z), Floor, true);
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath(part));
            return "Saved PrologueAlpha" + part;
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    private static Bounds FloorBounds(GameObject root)
    {
        MeshRenderer[] renderers = root.transform.Find("Floor").GetComponentsInChildren<MeshRenderer>();
        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        return bounds;
    }

    private static Transform Group(Transform parent, string name)
    {
        GameObject group = new GameObject(name);
        group.transform.SetParent(parent, false);
        return group.transform;
    }

    private static GameObject Prop(Transform parent, string name, float x, float z, float yaw = 0f,
        float scale = 1f, float bottom = 0f, float pitch = 0f, float roll = 0f, bool solid = true)
    {
        GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(PropsPath + name + ".prefab");
        if (asset == null) throw new InvalidOperationException("Missing decoration prefab: " + name);
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
        instance.transform.localPosition = new Vector3(x, 0f, z);
        instance.transform.localRotation = Quaternion.Euler(pitch, yaw, roll);
        instance.transform.localScale = Vector3.one * scale;
        MeshRenderer[] renderers = instance.GetComponentsInChildren<MeshRenderer>();
        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        Vector3 target = parent.TransformPoint(new Vector3(x, bottom, z));
        instance.transform.position += new Vector3(target.x - bounds.center.x, target.y + 0.005f - bounds.min.y, target.z - bounds.center.z);
        PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
        if (!solid)
        {
            foreach (Collider collider in instance.GetComponentsInChildren<Collider>())
            {
                collider.enabled = false;
                PrefabUtility.RecordPrefabInstancePropertyModifications(collider);
            }
        }
        return instance;
    }

    private static void Lamp(Transform parent, float x, float z, bool burning = true, float bottom = 0f, float scale = 1.3f)
    {
        GameObject instance = Prop(parent, "Candlestick_Floor_02_Lit", x, z, 0f, scale, bottom);
        foreach (Light light in instance.GetComponentsInChildren<Light>())
        {
            light.enabled = burning;
            light.range = 9f;
            PrefabUtility.RecordPrefabInstancePropertyModifications(light);
        }
        if (!burning)
        {
            foreach (ParticleSystem flame in instance.GetComponentsInChildren<ParticleSystem>())
            {
                flame.gameObject.SetActive(false);
                PrefabUtility.RecordPrefabInstancePropertyModifications(flame.gameObject);
            }
        }
    }

    private static void Box(Transform parent, string name, Vector3 center, Vector3 size, Material material, bool solid = false, float yaw = 0f, float roll = 0f)
    {
        GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(parent, false);
        box.transform.localPosition = center;
        box.transform.localScale = size;
        box.transform.localRotation = Quaternion.Euler(0f, yaw, roll);
        box.GetComponent<MeshRenderer>().sharedMaterial = material;
        if (!solid) UnityEngine.Object.DestroyImmediate(box.GetComponent<Collider>());
    }

    private static void Rod(Transform parent, string name, Vector3 start, Vector3 end, float width, Material material)
    {
        GameObject rod = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        rod.name = name;
        rod.transform.SetParent(parent, false);
        rod.transform.localPosition = (start + end) * 0.5f;
        rod.transform.localRotation = Quaternion.FromToRotation(Vector3.up, end - start);
        rod.transform.localScale = new Vector3(width, Vector3.Distance(start, end) * 0.5f, width);
        rod.GetComponent<MeshRenderer>().sharedMaterial = material;
        UnityEngine.Object.DestroyImmediate(rod.GetComponent<Collider>());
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
        PrefabUtility.RecordPrefabInstancePropertyModifications(mesh);
        PrefabUtility.RecordPrefabInstancePropertyModifications(mesh.GetComponent<MeshRenderer>());
    }

    private static void ReplaceBlock(MeshRenderer prototype)
    {
        prototype.enabled = false;
        foreach (Collider collider in prototype.GetComponents<Collider>()) collider.enabled = false;
    }

    private static void StairHall(GameObject root, Transform deco, float ceiling)
    {
        Transform chandeliers = Group(deco, "JumpChandeliers");
        Transform barricades = Group(deco, "StairBarricades");
        int platforms = 0;
        foreach (MeshRenderer prototype in root.transform.Find("Obstacles").GetComponentsInChildren<MeshRenderer>())
        {
            Bounds bounds = prototype.bounds;
            Vector3 center = deco.InverseTransformPoint(bounds.center);
            if (prototype.GetComponent<BoxCollider>() != null)
            {
                platforms++;
                prototype.enabled = false;
                Transform fixture = Group(chandeliers, "Chandelier" + platforms);
                fixture.localPosition = center;
                float top = bounds.extents.y;
                Box(fixture, "LandingDeck", new Vector3(0f, top - 0.1f, 0f), new Vector3(bounds.size.x, 0.2f, bounds.size.z), Wood);
                foreach (float side in new[] { -1f, 1f })
                {
                    Box(fixture, "IronRim", new Vector3(side * (bounds.extents.x - 0.07f), top - 0.2f, 0f), new Vector3(0.14f, 0.35f, bounds.size.z), Metal);
                    Box(fixture, "IronRim", new Vector3(0f, top - 0.2f, side * (bounds.extents.z - 0.07f)), new Vector3(bounds.size.x, 0.35f, 0.14f), Metal);
                    foreach (float other in new[] { -1f, 1f })
                    {
                        Vector3 corner = new Vector3(side * 1.12f, top, other * 1.27f);
                        Rod(fixture, "Suspension", corner, new Vector3(corner.x * 0.35f, ceiling - center.y, corner.z * 0.35f), 0.045f, Metal);
                        Rod(fixture, "LowerBrace", new Vector3(0f, -top + 0.15f, 0f), corner + Vector3.down * 0.35f, 0.09f, Metal);
                        Prop(fixture, "Candlestick_01", corner.x, corner.z, 0f, 0.85f, top, solid: false);
                    }
                }
                // The original platform collider still defines the exact landing footprint and height.
                Transform glow = Group(fixture, "WarmLight");
                glow.localPosition = new Vector3(0f, top + 0.5f, 0f);
                Light light = glow.gameObject.AddComponent<Light>();
                light.type = LightType.Point;
                light.range = 8f;
                light.intensity = 1.2f;
                light.color = new Color(1f, 0.7f, 0.38f);
            }
            else
            {
                ReplaceBlock(prototype);
                Transform barricade = Group(barricades, "BlockedStair");
                barricade.localPosition = new Vector3(center.x, 0f, center.z);
                foreach (float side in new[] { -1f, 1f })
                {
                    Prop(barricade, "Furniture/Cupboard_Big_Preset_01", side * 1.8f, 0f, 90f, 1.25f);
                    Prop(barricade, "Furniture/Cupboard_01", side * 1.65f, 0f, 90f, 1.15f, 3.78f, 90f);
                }
                Box(barricade, "BracingPlank", new Vector3(0f, 2.3f, -0.8f), new Vector3(7.2f, 0.2f, 0.16f), Wood, true, roll: 17f);
                Box(barricade, "BracingPlank", new Vector3(0f, 2.3f, -0.85f), new Vector3(7.2f, 0.2f, 0.16f), Wood, true, roll: -17f);
            }
        }
        if (platforms != 4) throw new InvalidOperationException("Expected four jump platforms in PrologueAlpha8.");
        Transform lights = Group(deco, "OrderedLighting");
        foreach (float side in new[] { -1f, 1f })
        {
            Lamp(lights, side * 12f, -20.7f, bottom: 9.21f);
            Lamp(lights, side * 12f, 20.7f, bottom: 9.21f);
            Lamp(lights, side * 16f, -2f);
        }
    }

    public static string Preview(int part, float x, float y, float z, float pitch, float yaw, float size)
    {
        PrefabStage stage = PrefabStageUtility.OpenPrefab(PrefabPath(part));
        SceneView view = SceneView.lastActiveSceneView;
        view.sceneLighting = false;
        view.sceneViewState.showFog = false;
        view.drawGizmos = false;
        view.showGrid = false;
        Selection.activeObject = null;
        view.LookAt(FloorBounds(stage.prefabContentsRoot).center + new Vector3(x, y, z), Quaternion.Euler(pitch, yaw, 0f), size, false, true);
        return "Previewing PrologueAlpha" + part;
    }

    public static string Capture(int part, bool overview = false)
    {
        PrefabStage stage = PrefabStageUtility.GetCurrentPrefabStage();
        Renderer roof = stage.prefabContentsRoot.transform.Find("Deco/Roof").GetComponent<Renderer>();
        bool hidden = roof.forceRenderingOff;
        bool fog = RenderSettings.fog;
        Camera camera = SceneView.lastActiveSceneView.camera;
        RenderTexture previous = RenderTexture.active;
        RenderTexture oldTarget = camera.targetTexture;
        RenderTexture target = RenderTexture.GetTemporary(1600, 1000, 24);
        Texture2D pixels = new Texture2D(1600, 1000, TextureFormat.RGB24, false);
        try
        {
            if (overview) roof.forceRenderingOff = true;
            RenderSettings.fog = false;
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            pixels.ReadPixels(new Rect(0f, 0f, 1600, 1000), 0, 0);
            pixels.Apply();
            string path = "Library/LevelDecoration/prologue" + part + (overview ? "-overview" : "-interior") + ".png";
            File.WriteAllBytes(path, pixels.EncodeToPNG());
            return path;
        }
        finally
        {
            roof.forceRenderingOff = hidden;
            RenderSettings.fog = fog;
            camera.targetTexture = oldTarget;
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            UnityEngine.Object.DestroyImmediate(pixels);
        }
    }
}
