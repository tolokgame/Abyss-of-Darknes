using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

[DisallowMultipleComponent]
[RequireComponent(typeof(TextMeshPro))]
public class FlashlightNote : MonoBehaviour
{
    // Keep this capacity in sync with FlashlightNote.shader.
    private const int MaxFlashlights = 8;
    private static readonly int FlashlightCountId = Shader.PropertyToID("_NoteFlashlightCount");
    private static readonly int FlashlightPositionsId = Shader.PropertyToID("_NoteFlashlightPositions");
    private static readonly int VisibleColorId = Shader.PropertyToID("_NoteVisibleColor");
    private static readonly int BeamSoftnessId = Shader.PropertyToID("_NoteBeamSoftness");
    private static readonly int RevealEnabledId = Shader.PropertyToID("_NoteRevealEnabled");

    [SerializeField] private Shader revealShader;
    [SerializeField] private Color visibleColor = Color.white;
    [Tooltip("Width of the transparent transition at the beam edge. Zero produces a hard edge.")]
    [SerializeField, Range(0f, 1f)] private float beamSoftness = 1f;

    private readonly Vector4[] flashlightPositions = new Vector4[MaxFlashlights];
    private readonly List<TMP_SubMesh> subMeshes = new List<TMP_SubMesh>();
    private readonly Dictionary<Material, Material> ownedMaterials = new Dictionary<Material, Material>();
    private TextMeshPro textMesh;
    private Renderer textRenderer;
    private MaterialPropertyBlock properties;

    private void Awake()
    {
        textMesh = GetComponent<TextMeshPro>();
        textRenderer = GetComponent<Renderer>();
        properties = new MaterialPropertyBlock();

        if (revealShader == null)
        {
            throw new System.InvalidOperationException("FlashlightNote requires its reveal shader.");
        }

        ApplyProperties(0);
    }

    private void OnEnable()
    {
        textMesh.OnPreRenderText += OnTextRebuilt;
        RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
        RefreshMaterials();
        ApplyProperties(0);
    }

    private void OnBeginCameraRendering(ScriptableRenderContext context, Camera camera)
    {
        // Capture positions after camera movement and shake, before URP uploads its light data.
        int count = 0;
        foreach (Flashlight source in Flashlight.ActiveFlashlights)
        {
            Light light = source.BeamLight;
            if (!light.isActiveAndEnabled || light.intensity <= 0f ||
                (light.cullingMask & (1 << gameObject.layer)) == 0)
            {
                continue;
            }

            if (count == MaxFlashlights)
            {
                throw new System.InvalidOperationException("FlashlightNote supports up to eight active flashlights.");
            }

            Vector3 position = light.transform.position;
            flashlightPositions[count] = new Vector4(position.x, position.y, position.z, 1f);
            count++;
        }

        ApplyProperties(count);
    }

    private void OnDisable()
    {
        RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
        // Unity can disable this component in Edit Mode before Awake has run.
        if (textMesh != null)
        {
            textMesh.OnPreRenderText -= OnTextRebuilt;
            ApplyProperties(0);
        }
    }

    private void OnDestroy()
    {
        foreach (KeyValuePair<Material, Material> entry in ownedMaterials)
        {
            if (textMesh != null && textMesh.fontSharedMaterial == entry.Value)
            {
                textMesh.fontSharedMaterial = entry.Key;
            }

            foreach (TMP_SubMesh subMesh in subMeshes)
            {
                if (subMesh != null && subMesh.sharedMaterial == entry.Value)
                {
                    subMesh.sharedMaterial = entry.Key;
                }
            }

            Destroy(entry.Value);
        }
    }

    private void OnTextRebuilt(TMP_TextInfo textInfo)
    {
        RefreshMaterials();
        // Rebuilt fallback-font submeshes need the same beam data before their first render.
        ApplyProperties((int)properties.GetFloat(FlashlightCountId));
    }

    private void RefreshMaterials()
    {
        textMesh.fontSharedMaterial = GetRevealMaterial(textMesh.fontSharedMaterial);
        GetComponentsInChildren(true, subMeshes);
        foreach (TMP_SubMesh subMesh in subMeshes)
        {
            subMesh.sharedMaterial = GetRevealMaterial(subMesh.sharedMaterial);
        }
    }

    private Material GetRevealMaterial(Material source)
    {
        if (source.shader == revealShader)
        {
            return source;
        }

        if (!ownedMaterials.TryGetValue(source, out Material material))
        {
            // Preserve each font atlas and its SDF settings without modifying shared font assets.
            material = new Material(source);
            material.name = source.name + " (Flashlight Note)";
            material.shader = revealShader;
            ownedMaterials.Add(source, material);
        }

        return material;
    }

    private void ApplyProperties(int flashlightCount)
    {
        properties.SetFloat(FlashlightCountId, flashlightCount);
        properties.SetVectorArray(FlashlightPositionsId, flashlightPositions);
        properties.SetColor(VisibleColorId, visibleColor);
        properties.SetFloat(BeamSoftnessId, beamSoftness);
        properties.SetFloat(RevealEnabledId, 1f);
        textRenderer.SetPropertyBlock(properties);
        foreach (TMP_SubMesh subMesh in subMeshes)
        {
            subMesh.renderer.SetPropertyBlock(properties);
        }
    }
}
