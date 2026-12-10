using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// The player's lantern. The PS1 materials are UNLIT (their light is painted into the models' vertex colours),
/// so a normal Unity Light can't brighten them. This script sends the lantern's position, colour and range to
/// every shader as global values (_LanternPosition, _LanternColor, _LanternParams); the *_Lantern shader graphs
/// (Assets/Art/Shaders/Lantern/) add that light to the vertex colour. An optional real Point Light lights the
/// normal URP/Lit objects too. Put on the player.
/// </summary>
public class LanternLight : MonoBehaviour
{
    [Header("When it is lit")]
    [Tooltip("The lantern item (ITEM_Lantern). Empty = always available.")]
    [SerializeField] ItemData lanternItem;
    [Tooltip("Leave empty to use PlayerInventory on this object.")]
    [SerializeField] PlayerInventory inventory;
    [Tooltip("Lit when the scene starts (if the player has the lantern).")]
    [SerializeField] bool startOn = true;
    [Tooltip("Key to switch the lantern on / off. None = always on while carried.")]
    [SerializeField] Key toggleKey = Key.F;

    [Header("Position")]
    [Tooltip("Where the lantern is held: offset from the camera (right, up, forward), in metres.")]
    [SerializeField] Vector3 holdOffset = new Vector3(0.25f, -0.35f, 0.4f);
    [Tooltip("Leave empty to use the main camera.")]
    [SerializeField] Transform viewCamera;
    [Tooltip("Optional: the lantern model in the hand (Hand > … > Lantern). While it is shown the light comes from it; while the hand has put it away (pills, throw) Hold Offset is used.")]
    [SerializeField] Transform lightSource;

    [Header("Light")]
    [SerializeField] Color color = new Color(1f, 0.72f, 0.42f);
    [Tooltip("Brightness added to the dark vertex colours (1 = a white surface shows its full texture right next to the lantern).")]
    [SerializeField, Range(0f, 3f)] float intensity = 1.1f;
    [Tooltip("How far the light reaches (m).")]
    [SerializeField, Range(1f, 30f)] float range = 9f;
    [Tooltip("Fade shape: 1 = even fade to the edge, 2 = bright near you and fades fast.")]
    [SerializeField, Range(0.3f, 4f)] float falloff = 1.6f;
    [Tooltip("0 = smooth. 3–6 = PS1-style light steps (rings).")]
    [SerializeField, Range(0, 8)] int bands = 0;
    [Tooltip("0 = surfaces facing away stay dark, 1 = no shading by surface direction.")]
    [SerializeField, Range(0f, 1f)] float wrap = 0.35f;

    [Header("Flicker")]
    [Tooltip("How much the brightness flickers (0 = steady).")]
    [SerializeField, Range(0f, 0.5f)] float flickerAmount = 0.12f;
    [SerializeField, Range(0.1f, 20f)] float flickerSpeed = 7f;

    [Header("Real light for URP/Lit objects (tents, bags…)")]
    [Tooltip("Also creates a normal Point Light so non-PS1 materials are lit too.")]
    [SerializeField] bool addPointLight = true;
    [Tooltip("Point Light brightness compared to the PS1 light.")]
    [SerializeField, Range(0f, 5f)] float pointLightIntensity = 1.5f;

    [Header("Glow inside the lantern (optional)")]
    [Tooltip("The lantern model in the hand (its glass is swapped to Lit Glass Material while the lantern is lit).")]
    [SerializeField] Renderer glassRenderer;
    [Tooltip("Which material slot of the lantern model is the glass.")]
    [SerializeField, Min(0)] int glassMaterialIndex = 1;
    [Tooltip("Glass material used while lit (a soft see-through glow). Empty = the glass never changes.")]
    [SerializeField] Material litGlassMaterial;
    [Tooltip("Small fake flame inside the glass. Shown only while lit; flickers with the light.")]
    [SerializeField] Renderer flame;
    [SerializeField] Color flameColor = new Color(1f, 0.72f, 0.35f);
    [Tooltip("Flame brightness. About 1 = clearly visible; above ~1.5 it starts to glow (bloom).")]
    [SerializeField, Range(0f, 3f)] float flameBrightness = 1.15f;
    [Tooltip("How much the glass glow brightens and dims with the flicker.")]
    [SerializeField, Range(0f, 1f)] float glassGlow = 0.55f;

    [Header("Things right next to the lantern")]
    [Tooltip("Renderers so close to the light that they would glow (the hand holding the lantern). They get a dimmer lantern light.")]
    [SerializeField] Renderer[] dimRenderers;
    [Tooltip("Lantern light on the renderers above (0 = none, 1 = full).")]
    [SerializeField, Range(0f, 1f)] float dimRendererLight = 0.3f;

    [Header("Debug (live)")]
    [SerializeField] bool isOn;
    [SerializeField] bool isLit;

    static readonly int PositionId = Shader.PropertyToID("_LanternPosition");
    static readonly int ColorId = Shader.PropertyToID("_LanternColor");
    static readonly int ParamsId = Shader.PropertyToID("_LanternParams");

    Light pointLight;
    float seed;
    Material glassOffMaterial;
    bool glowShown;
    Vector3 flameBaseScale;
    MaterialPropertyBlock block;
    MaterialPropertyBlock dimBlock;
    bool flameIsParticles;
    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    /// <summary>Lantern switched on by the player (it also needs to be carried to light).</summary>
    public bool IsOn { get => isOn; set => isOn = value; }
    /// <summary>Actually giving light now.</summary>
    public bool IsLit => isLit;

    void Awake()
    {
        if (inventory == null) inventory = GetComponent<PlayerInventory>();
        isOn = startOn;
        seed = Random.value * 100f;
        block = new MaterialPropertyBlock();
        dimBlock = new MaterialPropertyBlock();
        if (glassRenderer != null && glassMaterialIndex < glassRenderer.sharedMaterials.Length)
            glassOffMaterial = glassRenderer.sharedMaterials[glassMaterialIndex];
        if (flame != null)
        {
            flameIsParticles = flame is ParticleSystemRenderer;
            flameBaseScale = flame.transform.localScale;
            flame.enabled = false;
        }
        if (addPointLight)
        {
            var go = new GameObject("LanternPointLight");
            go.transform.SetParent(transform, false);
            pointLight = go.AddComponent<Light>();
            pointLight.type = LightType.Point;
            pointLight.shadows = LightShadows.None;
            pointLight.enabled = false;
        }
    }

    void OnDisable() { SendOff(); SetGlow(false, 1f); }
    void OnDestroy() => SendOff();

    void Update() => Tick(Time.time);

    /// <summary>One frame (separate from Update so tests can call it).</summary>
    void Tick(float time)
    {
        if (!MenuUtility.AnyMenuOpen && toggleKey != Key.None && Keyboard.current != null && Keyboard.current[toggleKey].wasPressedThisFrame)
            isOn = !isOn;

        bool carried = lanternItem == null || (inventory != null && inventory.Has(lanternItem));
        isLit = isOn && carried;
        if (!isLit) { SendOff(); SetGlow(false, 1f); return; }

        Vector3 pos = LightPosition();

        float flicker = 1f;
        if (flickerAmount > 0f)
        {
            float n = Mathf.PerlinNoise(seed, time * flickerSpeed) * 2f - 1f;   // -1 … 1
            flicker = 1f + n * flickerAmount;
        }
        Color c = color * (intensity * flicker);
        SetGlow(true, flicker);

        Shader.SetGlobalVector(PositionId, new Vector4(pos.x, pos.y, pos.z, 1f));
        Shader.SetGlobalVector(ColorId, new Vector4(c.r, c.g, c.b, 1f));
        Shader.SetGlobalVector(ParamsId, new Vector4(range, falloff, bands, wrap));
        DimNearRenderers(c);

        if (pointLight != null)
        {
            pointLight.enabled = true;
            pointLight.transform.position = pos;
            pointLight.color = color;
            pointLight.range = range;
            pointLight.intensity = pointLightIntensity * intensity * flicker;
        }
    }

    /// <summary>Shows or hides the flame and the glowing glass; while shown they follow the flicker.</summary>
    void SetGlow(bool on, float flicker)
    {
        if (on != glowShown)
        {
            glowShown = on;
            if (glassRenderer != null && litGlassMaterial != null && glassOffMaterial != null)
            {
                Material[] mats = glassRenderer.sharedMaterials;
                if (glassMaterialIndex < mats.Length)
                {
                    mats[glassMaterialIndex] = on ? litGlassMaterial : glassOffMaterial;
                    glassRenderer.sharedMaterials = mats;
                }
            }
            if (flame != null) flame.enabled = on;
        }
        if (!on) return;

        // A particle flame (e.g. flamelyhty) animates itself; only the old mesh flame is tinted and stretched here.
        if (flame != null && !flameIsParticles)
        {
            block.SetColor(BaseColorId, flameColor * (flameBrightness * flicker));
            flame.SetPropertyBlock(block);
            flame.transform.localScale = new Vector3(flameBaseScale.x, flameBaseScale.y * (0.85f + 0.3f * (flicker - 0.5f)), flameBaseScale.z);
        }
        if (glassRenderer != null && litGlassMaterial != null)
        {
            Color g = litGlassMaterial.HasProperty(BaseColorId) ? litGlassMaterial.GetColor(BaseColorId) : Color.white;
            float k = 1f + (flicker - 1f) * 3f * glassGlow;   // flicker ±12 % → glass ±20 %
            block.SetColor(BaseColorId, new Color(g.r * k, g.g * k, g.b * k, g.a));
            glassRenderer.SetPropertyBlock(block, glassMaterialIndex);
            block.Clear();
        }
    }

    /// <summary>The hand holding the lantern is a few centimetres from the light; give it a dimmer copy so it doesn't glow.</summary>
    void DimNearRenderers(Color lit)
    {
        if (dimRenderers == null) return;
        Color dim = lit * dimRendererLight;
        foreach (var r in dimRenderers)
        {
            if (r == null) continue;
            r.GetPropertyBlock(dimBlock);
            dimBlock.SetVector(ColorId, new Vector4(dim.r, dim.g, dim.b, 1f));
            r.SetPropertyBlock(dimBlock);
        }
    }

    /// <summary>Where the light is: the hand's lantern if it is shown, otherwise Hold Offset from the camera.</summary>
    Vector3 LightPosition()
    {
        if (lightSource != null && lightSource.gameObject.activeInHierarchy)
        {
            Renderer r = lightSource.GetComponent<Renderer>();
            return r != null ? r.bounds.center : lightSource.position;
        }
        Transform cam = viewCamera != null ? viewCamera : (Camera.main != null ? Camera.main.transform : transform);
        return cam.TransformPoint(holdOffset);
    }

    void SendOff()
    {
        Shader.SetGlobalVector(PositionId, Vector4.zero);
        if (pointLight != null) pointLight.enabled = false;
    }

    void OnDrawGizmosSelected()
    {
        Transform cam = viewCamera != null ? viewCamera : (Camera.main != null ? Camera.main.transform : transform);
        Gizmos.color = color;
        Gizmos.DrawWireSphere(cam.TransformPoint(holdOffset), range);
    }
}
