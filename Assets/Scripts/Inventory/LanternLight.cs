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

    [Header("Debug (live)")]
    [SerializeField] bool isOn;
    [SerializeField] bool isLit;

    static readonly int PositionId = Shader.PropertyToID("_LanternPosition");
    static readonly int ColorId = Shader.PropertyToID("_LanternColor");
    static readonly int ParamsId = Shader.PropertyToID("_LanternParams");

    Light pointLight;
    float seed;

    /// <summary>Lantern switched on by the player (it also needs to be carried to light).</summary>
    public bool IsOn { get => isOn; set => isOn = value; }
    /// <summary>Actually giving light now.</summary>
    public bool IsLit => isLit;

    void Awake()
    {
        if (inventory == null) inventory = GetComponent<PlayerInventory>();
        isOn = startOn;
        seed = Random.value * 100f;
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

    void OnDisable() => SendOff();
    void OnDestroy() => SendOff();

    void Update() => Tick(Time.time);

    /// <summary>One frame (separate from Update so tests can call it).</summary>
    void Tick(float time)
    {
        if (!MenuUtility.AnyMenuOpen && toggleKey != Key.None && Keyboard.current != null && Keyboard.current[toggleKey].wasPressedThisFrame)
            isOn = !isOn;

        bool carried = lanternItem == null || (inventory != null && inventory.Has(lanternItem));
        isLit = isOn && carried;
        if (!isLit) { SendOff(); return; }

        Transform cam = viewCamera != null ? viewCamera : (Camera.main != null ? Camera.main.transform : transform);
        Vector3 pos = cam.TransformPoint(holdOffset);

        float flicker = 1f;
        if (flickerAmount > 0f)
        {
            float n = Mathf.PerlinNoise(seed, time * flickerSpeed) * 2f - 1f;   // -1 … 1
            flicker = 1f + n * flickerAmount;
        }
        Color c = color * (intensity * flicker);

        Shader.SetGlobalVector(PositionId, new Vector4(pos.x, pos.y, pos.z, 1f));
        Shader.SetGlobalVector(ColorId, new Vector4(c.r, c.g, c.b, 1f));
        Shader.SetGlobalVector(ParamsId, new Vector4(range, falloff, bands, wrap));

        if (pointLight != null)
        {
            pointLight.enabled = true;
            pointLight.transform.position = pos;
            pointLight.color = color;
            pointLight.range = range;
            pointLight.intensity = pointLightIntensity * intensity * flicker;
        }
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
