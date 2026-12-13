using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.ProBuilder;
using UnityEngine.SceneManagement;

public static class DecoratePrologue
{
    private const string PropsPath = "Assets/Multistory Dungeons 2/Prefabs/Props/";
    private const string MaterialPath = "Assets/Texture_and_materials/Paving_stone/Paving_stone(01)/Materials/";

    private static string PrefabPath(int part) => "Assets/Prototype Preffabs/PrologueAlpha/PrologueAlpha" + part + ".prefab";
    private static Material Wall => AssetDatabase.LoadAssetAtPath<Material>(MaterialPath + "Paving_stone(01)_Albedo.mat");
    private static Material Floor => AssetDatabase.LoadAssetAtPath<Material>(MaterialPath + "Paving_stone(01)_Ao.mat");
    private static Material Wood => AssetDatabase.LoadAssetAtPath<GameObject>(PropsPath + "Furniture/Bench_Wooden_01.prefab").GetComponentInChildren<MeshRenderer>().sharedMaterial;
    private static Material Metal => AssetDatabase.LoadAssetAtPath<GameObject>(PropsPath + "Candlestick_01.prefab").GetComponentInChildren<MeshRenderer>().sharedMaterial;
    private const string RubblePath = "Assets/Prefabs/LevelDecoration/Rubble";
    private static Mesh[] rubbleMeshes;
    private static Material[] rubbleMaterials;

    public static string Build(int part)
    {
        if (part < 1 || part > 10) throw new ArgumentOutOfRangeException(nameof(part));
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
                if (part == 2 && path.StartsWith("Corridor/")) continue;
                ApplyStone(mesh, path.StartsWith("Floor") || path.StartsWith("Stairs") ? Floor : Wall);
            }
            Transform deco = Group(root.transform, "Deco");
            deco.position = floor.center;
            float ceiling = 0f;
            foreach (MeshRenderer wall in root.transform.Find("Walls").GetComponentsInChildren<MeshRenderer>())
                ceiling = Mathf.Max(ceiling, wall.bounds.max.y - floor.center.y);
            if (part <= 4)
            {
                foreach (ProBuilderMesh mesh in root.GetComponentsInChildren<ProBuilderMesh>())
                {
                    string path = AnimationUtility.CalculateTransformPath(mesh.transform, root.transform);
                    if (!path.StartsWith("Corridor/")) ceiling = Mathf.Max(ceiling, mesh.GetComponent<MeshRenderer>().bounds.max.y - floor.center.y);
                }
            }

            switch (part)
            {
                case 1: CleanEntrance(root, deco); break;
                case 2: PrayerHall(root, deco); break;
                case 3: AssemblyHall(root, deco); ceiling = 18.51f; break;
                case 4:
                    Lamp(deco, -5.3f, -18f);
                    Lamp(deco, 5.3f, 15f);
                    break;
                case 5: MonsterAftermath(deco); break;
                case 6: CollapsedPassage(root, deco); break;
                case 7: CollapsedHall(root, deco); break;
                case 8: StairHall(root, deco, ceiling); break;
                case 9: AbandonedSupplies(root, deco); break;
                case 10: OrderedLibrary(root, deco); break;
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
        if (name == "Roof")
        {
            ProBuilderMesh roof = ShapeGenerator.GenerateCube(PivotLocation.Center, size);
            SceneManager.MoveGameObjectToScene(roof.gameObject, parent.gameObject.scene);
            roof.name = name;
            roof.transform.SetParent(parent, false);
            roof.transform.localPosition = center;
            ApplyStone(roof, material);
            roof.gameObject.AddComponent<BoxCollider>().size = size;
            return;
        }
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

    private static void Extinguish(GameObject instance)
    {
        foreach (Light light in instance.GetComponentsInChildren<Light>())
        {
            light.enabled = false;
            PrefabUtility.RecordPrefabInstancePropertyModifications(light);
        }
        foreach (ParticleSystem flame in instance.GetComponentsInChildren<ParticleSystem>())
        {
            flame.gameObject.SetActive(false);
            PrefabUtility.RecordPrefabInstancePropertyModifications(flame.gameObject);
        }
    }

    private static void Scatter(Transform parent, float x, float z, int seed, float bottom = 0f)
    {
        Prop(parent, "Books And Alchemy/Book_0" + (seed % 6 + 1), x, z, seed * 47f, 1.3f, bottom, solid: false);
        Prop(parent, "Books And Alchemy/Book_0" + ((seed + 2) % 6 + 1), x + 0.8f, z + 0.6f, seed * 29f, 1.1f, bottom, solid: false);
        Prop(parent, "Books And Alchemy/Potion_0" + (seed % 4 + 1), x - 0.6f, z + 0.5f, seed * 31f, 1.3f, bottom, roll: seed % 2 == 0 ? 90f : 0f, solid: false);
        Prop(parent, "Books And Alchemy/Paper_02", x + 0.35f, z - 0.75f, seed * 37f, 1.4f, bottom, solid: false);
    }

    private static void ReadingTable(Transform parent, float x, float z, float bottom = 0f)
    {
        GameObject table = Prop(parent, "Furniture/Table_01", x, z, 0f, 1.6f, bottom);
        float surface = table.GetComponent<MeshRenderer>().bounds.max.y - parent.position.y;
        Prop(parent, "Furniture/Chair_01", x - 1.7f, z, 0f, 1.3f, bottom);
        Prop(parent, "Furniture/Chair_01", x + 1.7f, z, 180f, 1.3f, bottom);
        Prop(parent, "Books And Alchemy/Book_01", x, z + 0.6f, 90f, 1.2f, surface, solid: false);
        Prop(parent, "Candlestick_01", x, z - 0.7f, 0f, 1f, surface, solid: false);
    }

    private static void CleanEntrance(GameObject root, Transform deco)
    {
        Transform layout = Group(deco, "OrderedEntranceRooms");
        layout.position = root.transform.position;
        Prop(layout, "Furniture/Cupboard_Preset_03", -64f, -8.8f, 0f, 1.4f);
        Prop(layout, "Furniture/Bench_Wooden_01", -60f, -6.1f, 0f, 1.4f);
        foreach (float x in new[] { -59f, -44f, -28f, -13f, 22f, 37f })
            Prop(layout, x == -44f ? "Furniture/Drawer_Preset_01" : x == 22f ? "Furniture/Shelf_Preset_02" : "Furniture/Cupboard_Preset_03", x, -41f, -90f, 1.45f);
        foreach (float x in new[] { -57f, -40f, -23f, -6f, 22f, 39f })
            Prop(layout, x == -40f ? "Furniture/Shelf_Preset_03" : x == 22f ? "Furniture/Cupboard_Preset_09" : "Furniture/Cupboard_Preset_05", x, 21.5f, 90f, 1.45f);
        foreach (float x in new[] { -42f, -30f, -7f })
            Prop(layout, "Furniture/Cupboard_Preset_03", x, 7f, 90f, 1.4f);
        foreach (float x in new[] { -41f, -25f, 4f, 18f, 28f })
            Prop(layout, "Furniture/Cupboard_Preset_05", x, -20f, -90f, 1.4f);
        foreach (float x in new[] { 18f, 28f })
            Prop(layout, "Furniture/Cupboard_Preset_03", x, 7f, 90f, 1.4f);
        ReadingTable(layout, -36f, -32.7f);
        Prop(layout, "Barrels_Preset_02", -13f, -39f, 0f, 1.45f);
        Prop(layout, "Treasure_Chest_01", -18f, -40.3f, 0f, 1.3f);
        ReadingTable(layout, 28f, -32.7f);
        ReadingTable(layout, -35f, -5f);
        ReadingTable(layout, -10f, -5f);
        ReadingTable(layout, -45f, 16f);
        Prop(layout, "Furniture/Bench_01", -5f, 18.6f, 180f, 1.5f);
        Prop(layout, "Furniture/Drawer_01", 0f, 19.5f, 180f, 1.4f);
        ReadingTable(layout, 26f, 16f);
        ReadingTable(layout, 22f, 0f);
        Prop(layout, "Barrels_Preset_01", 42f, -18f, 90f, 1.35f);

        Transform lights = Group(deco, "EntranceLighting");
        lights.position = root.transform.position;
        foreach (Vector2 point in new[]
        {
            new Vector2(-59f, -11.5f), new Vector2(-46f, -17f), new Vector2(-20f, -17f),
            new Vector2(7f, -17f), new Vector2(-46f, 4f), new Vector2(-20f, 4f),
            new Vector2(7f, 4f), new Vector2(-52f, -38f), new Vector2(-21f, -38f),
            new Vector2(15f, -38f), new Vector2(41f, -38f), new Vector2(-49f, 19f),
            new Vector2(-18f, 19f), new Vector2(14f, 19f), new Vector2(41f, 19f),
            new Vector2(31f, -18f), new Vector2(31f, 4f), new Vector2(41f, -8f)
        }) Lamp(lights, point.x, point.y);
    }

    private static ProBuilderMesh BeveledStone(Transform parent, string name, Vector3 center, Vector3 size, Material material)
    {
        float x = size.x * 0.5f;
        float z = size.z * 0.5f;
        float cut = Mathf.Min(x, z) * 0.22f;
        Vector2[] outline =
        {
            new Vector2(-x + cut, -z), new Vector2(x - cut, -z), new Vector2(x, -z + cut), new Vector2(x, z - cut),
            new Vector2(x - cut, z), new Vector2(-x + cut, z), new Vector2(-x, z - cut), new Vector2(-x, -z + cut)
        };
        List<Vector3> vertices = new List<Vector3>();
        for (int layer = 0; layer < 2; layer++)
            foreach (Vector2 point in outline) vertices.Add(new Vector3(point.x, (layer - 0.5f) * size.y, point.y));
        vertices.Add(new Vector3(0f, -size.y * 0.5f, 0f));
        vertices.Add(new Vector3(0f, size.y * 0.5f, 0f));
        List<Face> faces = new List<Face>();
        for (int i = 0; i < 8; i++)
        {
            int next = (i + 1) % 8;
            faces.Add(new Face(new[] { i, i + 8, next + 8, i, next + 8, next }));
            faces.Add(new Face(new[] { 16, i, next }));
            faces.Add(new Face(new[] { 17, next + 8, i + 8 }));
        }
        ProBuilderMesh mesh = CreateSeparatedMesh(vertices, faces);
        SceneManager.MoveGameObjectToScene(mesh.gameObject, parent.gameObject.scene);
        mesh.name = name;
        mesh.transform.SetParent(parent, false);
        mesh.transform.localPosition = center;
        ApplyStone(mesh, material);
        MeshCollider collider = mesh.gameObject.AddComponent<MeshCollider>();
        collider.sharedMesh = mesh.GetComponent<MeshFilter>().sharedMesh;
        collider.convex = true;
        return mesh;
    }

    private static ProBuilderMesh CreateSeparatedMesh(IList<Vector3> vertices, IList<Face> faces)
    {
        // Auto UVs need separate vertex indices on adjoining faces with different projection planes.
        List<Vector3> positions = new List<Vector3>();
        List<Face> separated = new List<Face>();
        foreach (Face face in faces)
        {
            Dictionary<int, int> remap = new Dictionary<int, int>();
            int[] indices = new int[face.indexes.Count];
            for (int i = 0; i < indices.Length; i++)
            {
                int original = face.indexes[i];
                if (!remap.TryGetValue(original, out int index))
                {
                    index = positions.Count;
                    positions.Add(vertices[original]);
                    remap.Add(original, index);
                }
                indices[i] = index;
            }
            separated.Add(new Face(indices));
        }
        return ProBuilderMesh.Create(positions, separated);
    }

    private static void ReliefDisk(Transform parent, string name, Vector3 center, float diameter, float thickness, Material material)
    {
        GameObject disk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        disk.name = name;
        disk.transform.SetParent(parent, false);
        disk.transform.localPosition = center;
        disk.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        disk.transform.localScale = new Vector3(diameter, thickness * 0.5f, diameter);
        disk.GetComponent<MeshRenderer>().sharedMaterial = material;
        UnityEngine.Object.DestroyImmediate(disk.GetComponent<Collider>());
    }

    public static string BuildPrayerAltar()
    {
        string folder = "Assets/Prefabs/LevelDecoration";
        Directory.CreateDirectory(folder);
        AssetDatabase.Refresh();
        string bronzePath = folder + "/PrayerAltarBronze.mat";
        Material bronze = AssetDatabase.LoadAssetAtPath<Material>(bronzePath);
        if (bronze == null)
        {
            bronze = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            bronze.name = "PrayerAltarBronze";
            bronze.SetColor("_BaseColor", new Color(0.3f, 0.21f, 0.085f));
            bronze.SetFloat("_Metallic", 0.65f);
            bronze.SetFloat("_Smoothness", 0.28f);
            AssetDatabase.CreateAsset(bronze, bronzePath);
        }
        GameObject altar = new GameObject("PrayerAltar");
        try
        {
            Transform model = altar.transform;
            BeveledStone(model, "Foundation", new Vector3(0f, 0.22f, 0f), new Vector3(12f, 0.44f, 9.5f), Floor);
            BeveledStone(model, "UpperPlinth", new Vector3(0f, 0.59f, 0f), new Vector3(11.4f, 0.3f, 8.9f), Wall);
            BeveledStone(model, "AltarFooting", new Vector3(0f, 0.97f, -0.6f), new Vector3(8.8f, 0.46f, 4.2f), Floor);
            foreach (float side in new[] { -1f, 1f })
            {
                BeveledStone(model, "ColumnFoot", new Vector3(side * 2.7f, 1.37f, -0.7f), new Vector3(1.9f, 0.34f, 2.3f), Wall);
                BeveledStone(model, "CarvedSupport", new Vector3(side * 2.7f, 2.35f, -0.7f), new Vector3(1.25f, 1.62f, 1.8f), Wall);
                BeveledStone(model, "ColumnCapital", new Vector3(side * 2.7f, 3.35f, -0.7f), new Vector3(2f, 0.38f, 2.4f), Floor);
                Box(model, "SupportInlay", new Vector3(side * 2.7f, 2.35f, -1.64f), new Vector3(0.16f, 1.3f, 0.06f), bronze);
            }
            BeveledStone(model, "OfferingStone", new Vector3(0f, 3.82f, -0.65f), new Vector3(9.1f, 0.56f, 3.6f), Floor);
            BeveledStone(model, "CarvedBackstone", new Vector3(0f, 4.1f, 2.6f), new Vector3(8.2f, 6.72f, 0.8f), Wall);
            BeveledStone(model, "BackstoneCornice", new Vector3(0f, 7.57f, 2.6f), new Vector3(9.1f, 0.34f, 1.2f), Floor);
            Vector3[] pedimentVertices =
            {
                new Vector3(-4.55f, 7.74f, 2f), new Vector3(4.55f, 7.74f, 2f), new Vector3(0f, 9.04f, 2f),
                new Vector3(-4.55f, 7.74f, 3.2f), new Vector3(4.55f, 7.74f, 3.2f), new Vector3(0f, 9.04f, 3.2f)
            };
            ProBuilderMesh pediment = CreateSeparatedMesh(pedimentVertices, new[]
            {
                new Face(new[] { 0, 2, 1 }), new Face(new[] { 3, 4, 5 }),
                new Face(new[] { 0, 1, 4, 0, 4, 3 }), new Face(new[] { 1, 2, 5, 1, 5, 4 }), new Face(new[] { 2, 0, 3, 2, 3, 5 })
            });
            pediment.name = "TriangularPediment";
            pediment.transform.SetParent(model, false);
            ApplyStone(pediment, Wall);
            ReliefDisk(model, "BronzeMedallionRim", new Vector3(0f, 5.6f, 2.08f), 2.8f, 0.18f, bronze);
            ReliefDisk(model, "StoneMedallionFace", new Vector3(0f, 5.6f, 1.93f), 2.35f, 0.12f, Floor);
            Box(model, "GeometricEmblem", new Vector3(0f, 5.6f, 1.83f), new Vector3(0.86f, 0.86f, 0.1f), bronze, roll: 45f);
            foreach (float side in new[] { -1f, 1f })
                Prop(model, "Candlestick_01", side * 3.35f, -0.65f, 0f, 1.4f, 4.1f, solid: false);
            string path = folder + "/PrayerAltar.prefab";
            PrefabUtility.SaveAsPrefabAsset(altar, path);
            return path;
        }
        finally { UnityEngine.Object.DestroyImmediate(altar); }
    }

    private static void PrayerHall(GameObject root, Transform deco)
    {
        string altarPath = "Assets/Prefabs/LevelDecoration/PrayerAltar.prefab";
        GameObject altarAsset = AssetDatabase.LoadAssetAtPath<GameObject>(altarPath);
        if (altarAsset == null)
        {
            BuildPrayerAltar();
            altarAsset = AssetDatabase.LoadAssetAtPath<GameObject>(altarPath);
        }
        Transform layout = Group(deco, "SymmetricPrayerHall");
        layout.position = root.transform.position;
        Bounds pedestal = root.transform.Find("ForStatue").GetComponent<MeshRenderer>().bounds;
        Vector3 center = root.transform.InverseTransformPoint(pedestal.center);
        float top = pedestal.max.y - root.transform.position.y;
        GameObject altar = (GameObject)PrefabUtility.InstantiatePrefab(altarAsset, layout);
        altar.transform.localPosition = new Vector3(center.x, top, center.z);
        altar.transform.localRotation = Quaternion.identity;
        PrefabUtility.RecordPrefabInstancePropertyModifications(altar.transform);

        float front = center.z - pedestal.extents.z;
        for (int i = 0; i < 16; i++)
        {
            float stepHeight = top * (i + 1) / 16f;
            float depth = (16 - i) * 0.38f;
            BeveledStone(layout, "PrayerStair" + (i + 1), new Vector3(center.x, stepHeight * 0.5f, front - depth * 0.5f), new Vector3(7.4f, stepHeight, depth), Floor);
        }
        foreach (float side in new[] { -1f, 1f })
        {
            Lamp(layout, center.x + side * 6.4f, center.z - 6.2f, bottom: top);
            Lamp(layout, center.x + side * 6.4f, center.z + 6.2f, bottom: top);
            Prop(layout, "Furniture/Bench_Wooden_01", center.x + side * 8.5f, front - 7.8f, 90f, 1.8f);
            Lamp(layout, center.x + side * 11f, front - 6.5f);
            Lamp(layout, center.x + side * 14.8f, center.z + 4.5f);
            Prop(layout, "Furniture/Cupboard_Preset_07", center.x + side * 19f, center.z + 8f, side < 0f ? 0f : 180f, 1.4f);
        }
    }

    private static void StoneBox(Transform parent, string name, Vector3 center, Vector3 size, Material material)
    {
        ProBuilderMesh mesh = ShapeGenerator.GenerateCube(PivotLocation.Center, size);
        SceneManager.MoveGameObjectToScene(mesh.gameObject, parent.gameObject.scene);
        mesh.name = name;
        mesh.transform.SetParent(parent, false);
        mesh.transform.localPosition = center;
        ApplyStone(mesh, material);
        mesh.gameObject.AddComponent<BoxCollider>().size = size;
    }

    private static void ResizeGeometry(GameObject root, ProBuilderMesh mesh, Bounds target)
    {
        Bounds current = mesh.GetComponent<MeshRenderer>().bounds;
        current.center = root.transform.InverseTransformPoint(current.center);
        List<Vector3> positions = new List<Vector3>();
        foreach (Vector3 vertex in mesh.positions)
        {
            Vector3 point = root.transform.InverseTransformPoint(mesh.transform.TransformPoint(vertex));
            Vector3 fraction = new Vector3((point.x - current.min.x) / current.size.x, (point.y - current.min.y) / current.size.y, (point.z - current.min.z) / current.size.z);
            Vector3 desired = target.min + Vector3.Scale(fraction, target.size);
            positions.Add(mesh.transform.InverseTransformPoint(root.transform.TransformPoint(desired)));
        }
        mesh.positions = positions;
        mesh.ToMesh();
        mesh.Refresh();
        MeshCollider collider = mesh.GetComponent<MeshCollider>();
        if (collider != null) collider.sharedMesh = mesh.GetComponent<MeshFilter>().sharedMesh;
        EditorUtility.SetDirty(mesh);
    }

    private static void GalleryRail(Transform parent, Vector3 start, Vector3 end)
    {
        Material bronze = AssetDatabase.LoadAssetAtPath<Material>("Assets/Prefabs/LevelDecoration/PrayerAltarBronze.mat");
        Vector3 delta = end - start;
        int spans = Mathf.CeilToInt(delta.magnitude / 4f);
        Rod(parent, "GalleryHandrail", start + Vector3.up * 1.1f, end + Vector3.up * 1.1f, 0.09f, bronze);
        Rod(parent, "GalleryLowerRail", start + Vector3.up * 0.45f, end + Vector3.up * 0.45f, 0.055f, bronze);
        for (int i = 0; i <= spans; i++)
        {
            Vector3 point = Vector3.Lerp(start, end, i / (float)spans);
            Box(parent, "GalleryBaluster", point + Vector3.up * 0.54f, new Vector3(0.1f, 1.08f, 0.1f), bronze, true);
        }
        Box(parent, "GalleryGuard", (start + end) * 0.5f + Vector3.up * 0.58f,
            Mathf.Abs(delta.x) > Mathf.Abs(delta.z) ? new Vector3(delta.magnitude, 1.16f, 0.12f) : new Vector3(0.12f, 1.16f, delta.magnitude), bronze);
        // The visible open railing has one simple collision shape along its full length.
        GameObject guard = parent.GetChild(parent.childCount - 1).gameObject;
        guard.GetComponent<MeshRenderer>().enabled = false;
        guard.AddComponent<BoxCollider>();
    }

    private static void AssemblyChandelier(Transform parent, MeshRenderer prototype)
    {
        Bounds bounds = prototype.bounds;
        Vector3 center = parent.InverseTransformPoint(bounds.center);
        prototype.enabled = false;
        Transform fixture = Group(parent, "AssemblyChandelier");
        fixture.localPosition = center;
        Material bronze = AssetDatabase.LoadAssetAtPath<Material>("Assets/Prefabs/LevelDecoration/PrayerAltarBronze.mat");
        float top = bounds.extents.y;
        Box(fixture, "LandingDeck", new Vector3(0f, top - 0.1f, 0f), new Vector3(bounds.size.x, 0.2f, bounds.size.z), Wood);
        foreach (float side in new[] { -1f, 1f })
        {
            Box(fixture, "BronzeFrame", new Vector3(side * (bounds.extents.x - 0.07f), top - 0.18f, 0f), new Vector3(0.14f, 0.3f, bounds.size.z), bronze);
            Box(fixture, "BronzeFrame", new Vector3(0f, top - 0.18f, side * (bounds.extents.z - 0.07f)), new Vector3(bounds.size.x, 0.3f, 0.14f), bronze);
            foreach (float other in new[] { -1f, 1f })
            {
                Vector3 corner = new Vector3(side * (bounds.extents.x - 0.32f), top, other * (bounds.extents.z - 0.32f));
                Rod(fixture, "Suspension", corner, new Vector3(corner.x * 0.35f, 18.5f - center.y, corner.z * 0.35f), 0.045f, bronze);
                Rod(fixture, "Underframe", new Vector3(0f, -top + 0.2f, 0f), corner + Vector3.down * 0.3f, 0.09f, bronze);
                Prop(fixture, "Candlestick_01", corner.x, corner.z, 0f, 0.8f, top, solid: false);
            }
        }
        Transform glow = Group(fixture, "WarmLight");
        glow.localPosition = new Vector3(0f, top + 0.4f, 0f);
        Light light = glow.gameObject.AddComponent<Light>();
        light.type = LightType.Point;
        light.range = 8f;
        light.intensity = 1.4f;
        light.color = new Color(1f, 0.75f, 0.45f);
    }

    private static void AssemblyHall(GameObject root, Transform deco)
    {
        Transform structure = Group(deco, "CompletedUpperStorey");
        structure.position = root.transform.position;
        string[] exterior = { "Wall (8)", "Wall (9)", "Wall (10)", "Wall (20)", "Wall (21)", "Wall (25)", "Wall (26)" };
        foreach (string name in exterior)
        {
            ProBuilderMesh mesh = root.transform.Find("Walls/" + name).GetComponent<ProBuilderMesh>();
            Bounds bounds = mesh.GetComponent<MeshRenderer>().bounds;
            bounds.center = root.transform.InverseTransformPoint(bounds.center);
            Vector3 minimum = bounds.min;
            Vector3 maximum = bounds.max;
            maximum.y = 18.5f;
            if (name == "Wall (26)") { minimum.z = -31.63f; maximum.z = -30.63f; }
            if (name == "Wall (25)") { minimum.z = -33.405f; maximum.z = 34.455f; }
            Bounds target = new Bounds();
            target.SetMinMax(minimum, maximum);
            ResizeGeometry(root, mesh, target);
        }
        foreach (string name in new[] { "Wall (22)", "Wall (23)" })
            ApplyStone(root.transform.Find("Walls/" + name).GetComponent<ProBuilderMesh>(), Floor);
        // Keep the lower walls inside the floor slab instead of coplanar with its walking surface.
        foreach (string name in new[] { "Wall (3)", "Wall (4)", "Wall (5)", "Wall (6)", "Wall (7)",
            "Wall (12)", "Wall (13)", "Wall (14)", "Wall (15)", "Wall (16)", "Wall (17)",
            "Wall (18)", "Wall (19)", "Wall (24)", "Wall (28)" })
        {
            ProBuilderMesh mesh = root.transform.Find("Walls/" + name).GetComponent<ProBuilderMesh>();
            Bounds target = mesh.GetComponent<MeshRenderer>().bounds;
            target.center = root.transform.InverseTransformPoint(target.center);
            Vector3 maximum = target.max;
            maximum.y = 8.98f;
            target.SetMinMax(target.min, maximum);
            ResizeGeometry(root, mesh, target);
        }
        ReplaceBlock(root.transform.Find("Walls/Wall (27)").GetComponent<MeshRenderer>());
        StoneBox(structure, "NorthWallJunction", new Vector3(45.385f, 9.18f, 32.18f), new Vector3(3.07f, 18.64f, 4.55f), Wall);
        StoneBox(structure, "SouthWallJunction", new Vector3(55.32f, 9.18f, -31.13f), new Vector3(22.94f, 18.64f, 4.55f), Wall);
        StoneBox(structure, "UpperEntranceHeader", new Vector3(-65.74f, 13.77f, -1.39f), new Vector3(4.55f, 9.46f, 31.38f), Wall);
        StoneBox(structure, "UpperExitHeader", new Vector3(69.6025f, 13.77f, 32.18f), new Vector3(12.165f, 9.46f, 4.55f), Wall);
        StoneBox(structure, "AnnexUpperFloor", new Vector3(59.7675f, 7.69f, 0.525f), new Vector3(31.835f, 2.7f, 58.76f), Floor);
        StoneBox(structure, "AnnexUpperPartition", new Vector3(59.25f, 13.77f, 0.525f), new Vector3(32.87f, 9.46f, 0.5f), Wall);
        StoneBox(structure, "StairLanding", new Vector3(43.115f, 9.04f, 1.286f), new Vector3(1.47f, 0.12f, 7.96f), Floor);
        StoneBox(structure, "SouthAnnexGalleryWall", new Vector3(43.85f, 13.77f, -8.2925f), new Vector3(0.5f, 9.46f, 17.635f), Wall);
        GalleryRail(structure, new Vector3(-53.2f, 9.04f, 13.19f), new Vector3(43.85f, 9.04f, 13.19f));
        GalleryRail(structure, new Vector3(-53.2f, 9.04f, -17.11f), new Vector3(43.85f, 9.04f, -17.11f));
        GalleryRail(structure, new Vector3(43.85f, 9.04f, 5.266f), new Vector3(43.85f, 9.04f, 13.19f));
        GalleryRail(structure, new Vector3(42.38f, 9.1f, -2.694f), new Vector3(43.85f, 9.1f, -2.694f));
        GalleryRail(structure, new Vector3(42.38f, 9.1f, 5.266f), new Vector3(43.85f, 9.1f, 5.266f));

        Transform chandeliers = Group(deco, "AssemblyChandeliers");
        chandeliers.position = root.transform.position;
        foreach (MeshRenderer prototype in root.transform.Find("Cubes").GetComponentsInChildren<MeshRenderer>()) AssemblyChandelier(chandeliers, prototype);

        Transform furniture = Group(deco, "AssemblyRooms");
        furniture.position = root.transform.position;
        foreach (float x in new[] { -59f, -47f, -34f, -22f, -8f, 7f, 23f, 38f, 54f, 70f })
            Prop(furniture, "Furniture/Cupboard_Preset_03", x, -27.5f, -90f, 1.5f);
        foreach (float x in new[] { -58f, -43f, -25f, -10f, 8f, 23f, 38f, 54f, 70f })
            Prop(furniture, "Furniture/Cupboard_Preset_05", x, 28f, 90f, 1.5f);
        foreach (float x in new[] { -52f, -38f, -17f, 11f, 32f, 55f, 71f }) ReadingTable(furniture, x, -23f);
        foreach (float x in new[] { -55f, -37f, -19f, 14f, 33f, 54f, 70f }) ReadingTable(furniture, x, 22.5f);
        ReadingTable(furniture, -38f, -0.5f);
        ReadingTable(furniture, -15f, -0.5f);
        foreach (float x in new[] { -49f, -35f, -21f, -7f, 7f, 21f, 35f, 53f, 70f })
            Prop(furniture, "Furniture/Cupboard_Preset_05", x, -27.5f, -90f, 1.5f, 9.04f);
        foreach (float x in new[] { -59f, -45f, -31f, -17f, -3f, 11f, 25f, 39f, 54f, 70f })
            Prop(furniture, "Furniture/Cupboard_Preset_03", x, 28f, 90f, 1.5f, 9.04f);
        foreach (float x in new[] { -50f, -27f, -3f, 22f, 53f, 70f }) ReadingTable(furniture, x, 20.4f, 9.04f);
        foreach (float x in new[] { -45f, -20f, 3f, 27f, 52f, 70f }) ReadingTable(furniture, x, -22.2f, 9.04f);
        Transform lights = Group(deco, "TwoStoreyLighting");
        lights.position = root.transform.position;
        foreach (float x in new[] { -60f, -31f, 0f, 29f, 59f })
        {
            Lamp(lights, x, 25f);
            Lamp(lights, x, -25.5f);
            Lamp(lights, x, 25f, bottom: 9.04f);
            Lamp(lights, x == -60f ? -52f : x, -25.5f, bottom: 9.04f);
        }
    }

    private static void MonsterAftermath(Transform deco)
    {
        Transform furniture = Group(deco, "RansackedLibrary");
        int index = 0;
        foreach (float x in new[] { -21f, -11f, -1f, 10f, 21f })
            Prop(furniture, "Furniture/Cupboard_Preset_0" + (++index), x, -13.4f, -90f, 1.5f);
        foreach (float x in new[] { -20f, -7f, 5f })
            Prop(furniture, "Furniture/Cupboard_Preset_03", x, 2.7f, 90f, 1.4f);
        foreach (float x in new[] { -7f, 0f, 6f, 17f, 24f })
            Prop(furniture, "Furniture/Cupboard_Big_Preset_02", x, 12.8f, 90f, 1.3f);
        Prop(furniture, "Furniture/Cupboard_Preset_05", 24.9f, 2f, 180f, 1.4f);
        Prop(furniture, "Furniture/Cupboard_01", -15f, -5f, 30f, 1.4f, roll: 90f);
        Prop(furniture, "Furniture/Cupboard_02", 3f, -9f, -28f, 1.3f, roll: 90f);
        Prop(furniture, "Furniture/Cupboard_01", -5f, 8.4f, 70f, 1.2f, roll: 90f);
        Prop(furniture, "Furniture/Table_01", -4f, -0.5f, 15f, 1.6f, pitch: 165f);
        Prop(furniture, "Furniture/Chair_01", -7f, -1f, -20f, 1.4f, roll: 90f);
        Prop(furniture, "Furniture/Bench_Wooden_01", 18f, 3f, -23f, 1.5f, pitch: 150f);
        Prop(furniture, "Barrels_Preset_02", -24f, 9.5f, 10f, 1.5f);
        Prop(furniture, "Furniture/Drawer_01", 21f, 8f, -15f, 1.5f);

        Transform debris = Group(deco, "MonsterTrail");
        Vector2[] clusters =
        {
            new Vector2(-18f, -6f), new Vector2(-11f, -4f), new Vector2(-4f, -6f),
            new Vector2(6f, -7f), new Vector2(15f, -10f), new Vector2(20f, -1f),
            new Vector2(17f, 5f), new Vector2(-9f, 9f), new Vector2(3f, 10f),
            new Vector2(-23f, 6.5f), new Vector2(-15f, 11f)
        };
        for (int i = 0; i < clusters.Length; i++) Scatter(debris, clusters[i].x, clusters[i].y, i);

        Transform lighting = Group(deco, "DamagedLighting");
        Lamp(lighting, -24f, -11f);
        Lamp(lighting, -13f, 1.8f, false);
        Lamp(lighting, 7.5f, -12f, false);
        Lamp(lighting, 22f, -8f);
        Lamp(lighting, 22f, 10f, false);
        Lamp(lighting, -21f, 12f);
        Lamp(lighting, 5f, 6.8f);
        Extinguish(Prop(lighting, "Candlestick_Floor_02_Lit", -10f, -7f, 24f, 1.3f, roll: 90f));
    }

    private static void CollapsedPassage(GameObject root, Transform deco)
    {
        foreach (MeshRenderer prototype in root.transform.Find("Obstacles").GetComponentsInChildren<MeshRenderer>()) ReplaceBlock(prototype);
        Transform collapse = Group(deco, "CollapsedMasonry");
        RubblePile(root, collapse, "EntryCollapse", new Vector2(-7.8f, -24f), new Vector2(3.8f, 5f), 3.4f, 67, 610);
        RubblePile(root, collapse, "WestCollapse", new Vector2(-7f, -9.8f), new Vector2(4f, 4.6f), 2.8f, 65, 611);
        RubblePile(root, collapse, "EastCollapse", new Vector2(7.6f, -5.8f), new Vector2(3.9f, 5f), 2.5f, 65, 612);
        RubblePile(root, collapse, "LowJumpCrossing", new Vector2(0f, -8.3f), new Vector2(5.1f, 2.2f), 1.05f, 46, 613);
        Prop(collapse, "Furniture/Cupboard_01", -8f, -24.5f, 37f, 1.25f, 0.35f, roll: 90f);
        Prop(collapse, "Furniture/Bench_Wooden_01", 8f, -5.5f, -32f, 1.35f, 0.3f, 145f);
        BrokenTimbers(collapse, new Vector2(-7f, -10f), 9, 621);
        BrokenTimbers(collapse, new Vector2(7f, -5f), 8, 622);

        Transform sides = Group(deco, "DamagedStorage");
        foreach (float z in new[] { -16f, -1f, 8f, 28f })
            Prop(sides, "Furniture/Cupboard_Preset_04", -10.3f, z, 0f, 1.4f);
        foreach (float z in new[] { -27f, -16f, 4f, 10f, 29f })
            Prop(sides, "Furniture/Cupboard_Preset_02", 10f, z, 180f, 1.35f);
        Prop(sides, "Furniture/Cupboard_01", -1f, 23f, -16f, 1.4f, roll: 90f);
        Prop(sides, "Furniture/Bench_Wooden_01", 4f, 29f, 20f, 1.5f, pitch: 160f);
        Prop(sides, "Barrels_Preset_02", 6.5f, 13f, 20f, 1.6f);
        Prop(sides, "Furniture/Drawer_01", -6f, 28.5f, 0f, 1.6f);
        for (int i = 0; i < 8; i++) Scatter(sides, i % 2 == 0 ? -7f : 7f, -28f + i * 7.8f, i + 6);

        Transform lights = Group(deco, "SurvivingLights");
        Lamp(lights, 8.5f, -30f);
        Lamp(lights, -10.5f, -14f, false);
        Lamp(lights, 10f, -3f);
        Lamp(lights, -9f, 14.5f);
        Lamp(lights, 7f, 30f, false);
        Lamp(lights, 8.5f, 26f);
        Extinguish(Prop(lights, "Candlestick_Floor_02_Lit", 2f, -14f, 40f, 1.3f, roll: 90f));
    }

    private static void CollapsedHall(GameObject root, Transform deco)
    {
        foreach (MeshRenderer prototype in root.transform.Find("Obstacles").GetComponentsInChildren<MeshRenderer>()) ReplaceBlock(prototype);
        Transform hurdles = Group(deco, "ScatteredCeilingCollapse");
        RubblePile(root, hurdles, "SouthwestFall", new Vector2(-12f, -9f), new Vector2(6f, 7.5f), 3.3f, 100, 710);
        RubblePile(root, hurdles, "WestLowCrossing", new Vector2(-9f, 1f), new Vector2(4.2f, 4f), 1.15f, 45, 711);
        RubblePile(root, hurdles, "NorthwestFall", new Vector2(-7f, 15f), new Vector2(5f, 3.8f), 2.2f, 55, 712);
        RubblePile(root, hurdles, "SoutheastFall", new Vector2(9f, -13f), new Vector2(6f, 3.6f), 2f, 55, 713);
        RubblePile(root, hurdles, "EastLowCrossing", new Vector2(3f, -2f), new Vector2(4.5f, 3f), 1.05f, 40, 714);
        RubblePile(root, hurdles, "NortheastFall", new Vector2(6f, 8f), new Vector2(6.8f, 8f), 3.2f, 110, 715);
        RubblePile(root, hurdles, "WestDebrisSkirt", new Vector2(-11f, -5f), new Vector2(7f, 11f), 0.25f, 45, 716);
        RubblePile(root, hurdles, "EastDebrisSkirt", new Vector2(6f, 1f), new Vector2(8f, 12f), 0.2f, 50, 717);
        Prop(hurdles, "Furniture/Cupboard_01", -12.5f, -11f, 43f, 1.15f, 0.35f, roll: 90f);
        Prop(hurdles, "Furniture/Bench_Wooden_01", 7f, 12f, -28f, 1.3f, 0.4f, 145f);
        BrokenTimbers(hurdles, new Vector2(-9f, -1f), 9, 730);
        BrokenTimbers(hurdles, new Vector2(5f, 2f), 9, 731);

        Transform furniture = Group(deco, "AbandonedReadingHall");
        foreach (float x in new[] { -16f, -2f, 13f })
            Prop(furniture, "Furniture/Cupboard_Preset_03", x, -18.5f, -90f, 1.4f);
        foreach (float x in new[] { -16f, -2f })
            Prop(furniture, "Furniture/Cupboard_Preset_05", x, 18.5f, 90f, 1.4f);
        foreach (float z in new[] { -12f, 1f, 12f })
            Prop(furniture, "Furniture/Cupboard_Big_Preset_01", 18.4f, z, 180f, 1.3f);
        Prop(furniture, "Furniture/Table_01", -3f, 11f, 12f, 1.5f, pitch: 165f);
        Prop(furniture, "Furniture/Chair_01", -1f, 8f, -40f, 1.3f, roll: 90f);
        Prop(furniture, "Furniture/Bench_Wooden_01", 13f, -7f, -22f, 1.6f, pitch: 150f);
        Prop(furniture, "Furniture/Drawer_01", 13f, 10f, 25f, 1.5f);
        Prop(furniture, "Barrels_Preset_02", -15f, -13f, -10f, 1.5f);
        for (int i = 0; i < 9; i++)
            Scatter(furniture, i % 3 == 0 ? -16f : i % 3 == 1 ? -2f : 13f, -12f + i / 3 * 12f, i + 10);

        Transform lights = Group(deco, "DamagedLighting");
        Lamp(lights, -17.5f, -16f);
        Lamp(lights, 0f, -16f, false);
        Lamp(lights, 17f, -16f);
        Lamp(lights, 0f, 15f);
        Lamp(lights, 17f, 15f);
        Lamp(lights, -17f, 10f, false);
        Extinguish(Prop(lights, "Candlestick_Floor_02_Lit", -3f, 4f, 35f, 1.2f, roll: 90f));
    }

    private static float Range(System.Random random, float min, float max)
    {
        return min + (float)random.NextDouble() * (max - min);
    }

    private static void PrepareRubbleAssets()
    {
        if (rubbleMeshes != null) return;
        Directory.CreateDirectory(RubblePath);
        AssetDatabase.Refresh();
        rubbleMeshes = new Mesh[5];
        for (int i = 0; i < rubbleMeshes.Length; i++)
        {
            string path = RubblePath + "/MasonryFragment" + (i + 1) + ".asset";
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                mesh = CreateFragmentMesh(i);
                AssetDatabase.CreateAsset(mesh, path);
            }
            rubbleMeshes[i] = mesh;
        }
        rubbleMaterials = new Material[3];
        rubbleMaterials[0] = Wall;
        for (int i = 1; i < rubbleMaterials.Length; i++)
        {
            string path = RubblePath + "/StoneShade" + i + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Wall);
                material.name = "StoneShade" + i;
                float shade = i == 1 ? 0.75f : 0.55f;
                material.SetColor("_Color", new Color(shade, shade, shade, 1f));
                AssetDatabase.CreateAsset(material, path);
            }
            rubbleMaterials[i] = material;
        }
        AssetDatabase.SaveAssets();
    }

    private static Mesh CreateFragmentMesh(int variant)
    {
        System.Random random = new System.Random(392 + variant * 97);
        Vector2[] outline =
        {
            new Vector2(-0.32f, -0.5f), new Vector2(0.24f, -0.5f),
            new Vector2(0.5f, -0.27f), new Vector2(0.5f, 0.29f),
            new Vector2(0.28f, 0.5f), new Vector2(-0.29f, 0.5f),
            new Vector2(-0.5f, 0.22f), new Vector2(-0.5f, -0.28f)
        };
        Vector3[] bottom = new Vector3[8];
        Vector3[] top = new Vector3[8];
        Vector3 upperCenter = Vector3.zero;
        Vector3 lowerCenter = Vector3.zero;
        for (int i = 0; i < 8; i++)
        {
            bottom[i] = new Vector3(outline[i].x + Range(random, -0.08f, 0.08f), Range(random, -0.5f, -0.34f), outline[i].y + Range(random, -0.07f, 0.07f));
            top[i] = new Vector3(outline[i].x * Range(random, 0.65f, 1.05f), Range(random, 0.28f, 0.5f), outline[i].y * Range(random, 0.65f, 1.05f));
            upperCenter += top[i] / 8f;
            lowerCenter += bottom[i] / 8f;
        }
        List<Vector3> vertices = new List<Vector3>();
        List<Vector2> uv = new List<Vector2>();
        List<int> triangles = new List<int>();
        for (int i = 0; i < 8; i++)
        {
            int next = (i + 1) % 8;
            FragmentTriangle(vertices, uv, triangles, upperCenter, top[next], top[i]);
            FragmentTriangle(vertices, uv, triangles, lowerCenter, bottom[i], bottom[next]);
            FragmentTriangle(vertices, uv, triangles, bottom[i], top[i], top[next]);
            FragmentTriangle(vertices, uv, triangles, bottom[i], top[next], bottom[next]);
        }
        Mesh mesh = new Mesh();
        mesh.name = "MasonryFragment" + (variant + 1);
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uv);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private static void FragmentTriangle(List<Vector3> vertices, List<Vector2> uv, List<int> indices, Vector3 a, Vector3 b, Vector3 c)
    {
        Vector3 normal = Vector3.Cross(b - a, c - a).normalized;
        int axis = Mathf.Abs(normal.y) > Mathf.Abs(normal.x) && Mathf.Abs(normal.y) > Mathf.Abs(normal.z) ? 1 : Mathf.Abs(normal.x) > Mathf.Abs(normal.z) ? 0 : 2;
        foreach (Vector3 point in new[] { a, b, c })
        {
            indices.Add(vertices.Count);
            vertices.Add(point);
            Vector2 coordinate = axis == 1 ? new Vector2(point.x, point.z) : axis == 0 ? new Vector2(point.z, point.y) : new Vector2(point.x, point.y);
            uv.Add(coordinate * 1.5f);
        }
    }

    private static float SurfaceHeight(Transform reference, List<Collider> surfaces, float x, float z)
    {
        Ray ray = new Ray(reference.TransformPoint(new Vector3(x, 60f, z)), Vector3.down);
        float height = 0f;
        foreach (Collider surface in surfaces)
        {
            if (surface.enabled && surface.Raycast(ray, out RaycastHit hit, 100f))
                height = Mathf.Max(height, hit.point.y - reference.position.y);
        }
        return height;
    }

    private static void RubblePile(GameObject root, Transform parent, string name, Vector2 center, Vector2 radii, float height, int count, int seed)
    {
        PrepareRubbleAssets();
        Transform pile = Group(parent, name);
        System.Random random = new System.Random(seed);
        List<Collider> ground = new List<Collider>(root.transform.Find("Floor").GetComponentsInChildren<Collider>());
        Transform stairs = root.transform.Find("Stairs");
        if (stairs != null) ground.AddRange(stairs.GetComponentsInChildren<Collider>());
        List<Collider> stones = new List<Collider>(parent.GetComponentsInChildren<MeshCollider>());
        Physics.SyncTransforms();
        for (int i = 0; i < count; i++)
        {
            float angle = Range(random, 0f, Mathf.PI * 2f);
            float radius = Mathf.Sqrt(Range(random, 0f, 1f)) * (i > count / 2 ? 0.82f : 1f);
            float x = center.x + Mathf.Cos(angle) * radius * radii.x;
            float z = center.y + Mathf.Sin(angle) * radius * radii.y;
            float groundHeight = SurfaceHeight(parent, ground, x, z);
            float supportHeight = Mathf.Max(groundHeight, SurfaceHeight(parent, stones, x, z));
            float allowance = height * Mathf.Pow(1f - radius, 0.7f) + 0.2f;
            float width = Range(random, 0.8f, 2.7f) * (1.2f - radius * 0.7f);
            float depth = Range(random, 0.8f, 2.6f) * (1.2f - radius * 0.7f);
            float thickness = Range(random, 0.35f, height > 2f ? 1.3f : 0.6f);
            GameObject stone = new GameObject(i % 6 == 0 ? "BrokenWallSlab" : "MasonryRubble");
            stone.transform.SetParent(pile, false);
            stone.AddComponent<MeshFilter>().sharedMesh = rubbleMeshes[random.Next(rubbleMeshes.Length)];
            MeshRenderer renderer = stone.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = rubbleMaterials[random.Next(rubbleMaterials.Length)];
            stone.transform.localPosition = new Vector3(x, 0f, z);
            stone.transform.localScale = new Vector3(width, thickness, depth);
            float tilt = height > 2f ? 32f : 12f;
            stone.transform.localRotation = Quaternion.Euler(Range(random, -tilt, tilt), Range(random, -180f, 180f), Range(random, -tilt, tilt));
            if (renderer.bounds.size.y > allowance) stone.transform.localScale *= allowance / renderer.bounds.size.y;
            float bottom = Mathf.Max(groundHeight, Mathf.Min(supportHeight, groundHeight + allowance - renderer.bounds.size.y));
            stone.transform.position += Vector3.up * (parent.position.y + bottom + 0.005f - renderer.bounds.min.y);
            MeshCollider collider = stone.AddComponent<MeshCollider>();
            collider.sharedMesh = stone.GetComponent<MeshFilter>().sharedMesh;
            collider.convex = true;
            stones.Add(collider);
            Physics.SyncTransforms();
        }
    }

    private static void BrokenTimbers(Transform parent, Vector2 center, int count, int seed)
    {
        System.Random random = new System.Random(seed);
        for (int i = 0; i < count; i++)
        {
            Vector3 position = new Vector3(center.x + Range(random, -3f, 3f), Range(random, 0.06f, 0.14f), center.y + Range(random, -3f, 3f));
            Vector3 size = new Vector3(Range(random, 1.2f, 3.8f), 0.12f, Range(random, 0.15f, 0.35f));
            Box(parent, "SplinteredTimber", position, size, Wood, true, Range(random, -180f, 180f), Range(random, -4f, 4f));
        }
    }

    private static void RaiseOnto(Transform item, GameObject support)
    {
        Bounds itemBounds = item.GetComponentInChildren<MeshRenderer>().bounds;
        Bounds surface = support.GetComponent<MeshRenderer>().bounds;
        item.position += Vector3.up * (surface.max.y + 0.01f - itemBounds.min.y);
        PrefabUtility.RecordPrefabInstancePropertyModifications(item);
    }

    private static void AbandonedSupplies(GameObject root, Transform deco)
    {
        Transform stores = Group(deco, "EvacuatedSupplyCache");
        Prop(stores, "Furniture/Cupboard_Preset_04", -17.5f, -17.5f, -90f, 1.4f);
        Prop(stores, "Furniture/Cupboard_Preset_02", -9f, -17.5f, -90f, 1.4f);
        foreach (float x in new[] { 1f, 8f, 15f })
            Prop(stores, "Furniture/Cupboard_Big_Preset_02", x, 17.5f, 90f, 1.3f);
        Prop(stores, "Furniture/Cupboard_Preset_03", -18f, 13.5f, 0f, 1.4f);
        Prop(stores, "Furniture/Shelf_Preset_02", 12.5f, -16f, 180f, 1.3f);
        Prop(stores, "Furniture/Table_Preset_06", 9f, -6f, 90f, 1.5f);
        Prop(stores, "Barrel_01", 7f, -18f, 12f, 1.7f);
        Prop(stores, "Barrels_Preset_02", 18f, 5f, 10f, 1.6f);
        Prop(stores, "Barrels_Preset_03", 17.8f, 12f, -12f, 1.5f);
        Prop(stores, "Jugs_Preset_02", 3f, 12f, 25f, 1.8f);
        Prop(stores, "Treasure_Chest_01", 12f, 13f, -10f, 1.6f);
        Prop(stores, "Treasure_Chest_Base_02", 0f, 15f, 5f, 1.6f);
        Prop(stores, "Barrel_02", 11f, 8f, 20f, 1.6f, roll: 90f);
        Prop(stores, "Furniture/Cupboard_01", 8f, 5f, 17f, 1.4f, roll: 90f);
        Prop(stores, "Furniture/Cupboard_02", -7f, 4f, -30f, 1.4f, roll: 90f);
        Prop(stores, "Furniture/Cupboard_01", -13f, -10f, -13f, 1.35f, roll: 90f);
        Prop(stores, "Furniture/Bench_Wooden_01", -3f, 9f, 28f, 1.5f, pitch: 160f);

        Transform paper = root.transform.Find("PlaceHolderas/NotePlaceHolder");
        Vector3 notePosition = deco.InverseTransformPoint(paper.position);
        GameObject noteTable = Prop(stores, "Furniture/Table_01", notePosition.x, notePosition.z, 0f, 1.5f);
        RaiseOnto(paper, noteTable);
        Prop(stores, "Books And Alchemy/Book_01", notePosition.x, notePosition.z + 1f, 90f, 1.1f, 1.215f, solid: false);

        Transform abandoned = Group(deco, "ScatteredSupplies");
        Vector2[] clusters =
        {
            new Vector2(-15f, -12f), new Vector2(-10f, -7f), new Vector2(-5f, 2f),
            new Vector2(6f, 7f), new Vector2(14f, 7f), new Vector2(3f, 11f),
            new Vector2(7f, -14f), new Vector2(-16f, 16f)
        };
        for (int i = 0; i < clusters.Length; i++) Scatter(abandoned, clusters[i].x, clusters[i].y, i + 20);
        Prop(abandoned, "Lantern_Handheld_01", 3f, 13f, 20f, 1.5f, solid: false);
        Prop(abandoned, "Bucket_01", 14f, 9f, -12f, 1.6f);
        Prop(abandoned, "Books And Alchemy/Potion_Red_01", 13f, 11f, 0f, 1.6f, solid: false);
        Prop(abandoned, "Books And Alchemy/Potion_Blue_01", 12f, 10.5f, 20f, 1.6f, roll: 90f, solid: false);

        Transform lights = Group(deco, "CacheLighting");
        Lamp(lights, 11f, -18f);
        Lamp(lights, -16f, -15f, false);
        Lamp(lights, -15f, 7f);
        Lamp(lights, 17f, 0f);
        Lamp(lights, 5f, 15f);
        Lamp(lights, -16f, 17f);
    }

    private static void OrderedLibrary(GameObject root, Transform deco)
    {
        GameObject reference = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prototype Preffabs/levelPrototypes/FirstLevelPart4.prefab");
        GameObject source = (GameObject)PrefabUtility.InstantiatePrefab(reference, root.scene);
        PrefabUtility.UnpackPrefabInstance(source, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
        try
        {
            Transform contents = source.transform.Find("Deco");
            UnityEngine.Object.DestroyImmediate(contents.Find("Roof").gameObject);
            while (contents.childCount > 0) contents.GetChild(0).SetParent(deco, false);
        }
        finally { UnityEngine.Object.DestroyImmediate(source); }

        Transform shelves = deco.Find("OrderedBookshelves");
        foreach (Transform shelf in shelves)
        {
            Vector3 position = shelf.localPosition;
            if (position.z > 15f) position.z += 0.75f;
            if (position.z < -15f && Mathf.Abs(position.x - 26f) < 0.2f) position.x -= 3f;
            shelf.localPosition = position;
            PrefabUtility.RecordPrefabInstancePropertyModifications(shelf);
        }

        Transform displays = deco.Find("QuietDisplays");
        Transform key = root.transform.Find("PlaceHolderas/KeyPlaceHolder");
        Vector3 keyPosition = deco.InverseTransformPoint(key.position);
        GameObject keyDesk = Prop(displays, "Furniture/Table_01", keyPosition.x, keyPosition.z, 0f, 1.5f);
        RaiseOnto(key, keyDesk);
        Prop(displays, "Books And Alchemy/Book_01", keyPosition.x, keyPosition.z + 1f, 90f, 1.1f, 1.215f, solid: false);

        Transform note = root.transform.Find("PlaceHolderas/NotePlaceHolder");
        Vector3 notePosition = deco.InverseTransformPoint(note.position);
        GameObject noteCabinet = Prop(displays, "Furniture/Drawer_01", notePosition.x, notePosition.z, -90f, 1.5f);
        RaiseOnto(note, noteCabinet);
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
                int seed = center.x < 0f ? 810 : 811;
                RubblePile(root, barricades, "CollapsedStairMasonry", new Vector2(center.x, center.z + 2f), new Vector2(3.85f, 5.4f), 4.7f, 105, seed);
                BrokenTimbers(barricades, new Vector2(center.x, center.z), 6, seed + 10);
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

    public static string IntegrateOpeningScene()
    {
        Scene scene = SceneManager.GetSceneByPath("Assets/Scenes/Prologue/Prologue.unity");
        if (!scene.isLoaded) throw new InvalidOperationException("Open the Prologue scene first.");
        int meshes = 0;
        int materials = 0;
        foreach (GameObject root in scene.GetRootGameObjects())
        foreach (Transform part in root.GetComponentsInChildren<Transform>(true))
        {
            if (part.name != "PrologueAlpha1" && part.name != "PrologueAlpha2" &&
                part.name != "PrologueAlpha3" && part.name != "PrologueAlpha4") continue;
            foreach (ProBuilderMesh mesh in part.GetComponentsInChildren<ProBuilderMesh>(true))
            {
                string path = AnimationUtility.CalculateTransformPath(mesh.transform, part);
                if (path.StartsWith("Corridor/")) continue;
                foreach (Component component in mesh.GetComponents<Component>())
                {
                    if (!(component is MeshFilter) && !(component is MeshCollider) && !(component is ProBuilderMesh)) continue;
                    UnityEngine.Object source = PrefabUtility.GetCorrespondingObjectFromSource(component);
                    if (source == null || AssetDatabase.GetAssetPath(source) != PrefabPath(int.Parse(part.name.Substring(13)))) continue;
                    SerializedProperty property = new SerializedObject(component).FindProperty("m_Mesh");
                    if (!property.prefabOverride) continue;
                    PrefabUtility.RevertPropertyOverride(property, InteractionMode.AutomatedAction);
                    meshes++;
                }
                MeshRenderer renderer = mesh.GetComponent<MeshRenderer>();
                if (renderer.sharedMaterial == null || renderer.sharedMaterial.name != "ProBuilderDefault") continue;
                Undo.RecordObject(renderer, "Apply opening corridor stone material");
                renderer.sharedMaterial = Wall;
                if (PrefabUtility.IsPartOfPrefabInstance(renderer)) PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                materials++;
            }
        }
        EditorSceneManager.MarkSceneDirty(scene);
        return "Updated open scene without saving unrelated pending edits: " + meshes + " mesh overrides, " + materials + " materials.";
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
        Dictionary<Renderer, bool> markers = new Dictionary<Renderer, bool>();
        try
        {
            if (overview) roof.forceRenderingOff = true;
            foreach (Transform marker in stage.prefabContentsRoot.GetComponentsInChildren<Transform>(true))
            {
                if (marker.name.IndexOf("PlaceHolder", StringComparison.OrdinalIgnoreCase) < 0) continue;
                foreach (Renderer renderer in marker.GetComponentsInChildren<Renderer>(true))
                {
                    if (!markers.ContainsKey(renderer)) markers.Add(renderer, renderer.forceRenderingOff);
                    renderer.forceRenderingOff = true;
                }
            }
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
            foreach (KeyValuePair<Renderer, bool> marker in markers) marker.Key.forceRenderingOff = marker.Value;
            RenderSettings.fog = fog;
            camera.targetTexture = oldTarget;
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            UnityEngine.Object.DestroyImmediate(pixels);
        }
    }
}
