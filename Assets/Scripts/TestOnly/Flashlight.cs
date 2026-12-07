using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Light))]
public class Flashlight : MonoBehaviour
{
    private static readonly HashSet<Flashlight> activeFlashlights = new HashSet<Flashlight>();

    [Header("Controls")]
    [SerializeField] private KeyCode toggleKey = KeyCode.F;

    [Header("Beam")]
    [SerializeField, Min(0f)] private float range = 25f;
    [SerializeField, Range(1f, 179f)] private float spotAngle = 50f;
    [SerializeField, Range(0f, 179f)] private float innerSpotAngle = 22f;
    [SerializeField, Min(0f)] private float intensity = 100f;

    [Header("Sounds")]
    [SerializeField] private AudioClip flashlightSound;

    private Light flashlight;

    public static IReadOnlyCollection<Flashlight> ActiveFlashlights => activeFlashlights;
    public Light BeamLight => flashlight;

    private void Awake()
    {
        flashlight = GetComponent<Light>();
        flashlight.type = LightType.Spot;
        flashlight.range = range;
        flashlight.spotAngle = spotAngle;
        flashlight.innerSpotAngle = Mathf.Min(innerSpotAngle, spotAngle);
        flashlight.intensity = intensity;
        flashlight.enabled = false;
    }

    private void OnEnable()
    {
        activeFlashlights.Add(this);
    }

    private void OnDisable()
    {
        activeFlashlights.Remove(this);
        // Unity can disable this component in Edit Mode before Awake has run.
        if (flashlight != null)
        {
            flashlight.enabled = false;
        }
    }

    private void Update()
    {
        if (Input.GetKeyDown(toggleKey))
        {
            flashlight.enabled = !flashlight.enabled;
            if (flashlightSound != null)
            {
                AudioSource.PlayClipAtPoint(flashlightSound, transform.position);
            }
        }
    }
}
