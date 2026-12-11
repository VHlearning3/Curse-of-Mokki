using UnityEngine;

/// <summary>
/// Makes the fog thinner in one area, e.g. inside the cottage so the lake can be seen through the window.
/// The area is a box (Center + Size, turns and scales with the object; light blue box in the Scene view).
/// Outside the box the fog thickens back to the scene's own fog density (Lighting window) over Fade Distance,
/// measured from the camera that is drawing the picture (player camera or a cutscene camera).
/// The scene's fog settings are not changed: they are read at start and put back when this is turned off.
/// If another script sets RenderSettings.fogDensity while this runs, that value becomes the new outside density.
/// </summary>
public class FogArea : MonoBehaviour
{
    [Header("Area")]
    [SerializeField] Vector3 center = Vector3.zero;
    [SerializeField] Vector3 size = new Vector3(17f, 6f, 13f);

    [Header("Fog")]
    [Tooltip("Fog density inside the box. 0.0015 = lake clearly visible, 0.002 = lake in light haze, 0.003 = barely visible.")]
    [SerializeField, Min(0f)] float densityInside = 0.0015f;
    [Tooltip("Metres outside the box over which the fog grows back to the scene's density.")]
    [SerializeField, Min(0.1f)] float fadeDistance = 25f;
    [Tooltip("Seconds to smooth sudden jumps (camera cuts, teleports). 0 = instant.")]
    [SerializeField, Min(0f)] float smoothTime = 0.4f;

    [Header("Optional")]
    [Tooltip("Camera whose position counts. Empty = the active camera with the highest Depth.")]
    [SerializeField] Camera viewCamera;

    float sceneDensity;
    float current;
    float velocity;
    float lastWritten = -1f;
    bool captured;

    void OnEnable()
    {
        if (!captured)
        {
            sceneDensity = RenderSettings.fogDensity;
            captured = true;
        }
        current = sceneDensity;
        velocity = 0f;
        lastWritten = -1f;
    }

    void OnDisable()
    {
        // Put the scene's density back, unless something else changed the fog meanwhile.
        if (captured && (lastWritten < 0f || Mathf.Approximately(RenderSettings.fogDensity, lastWritten)))
            RenderSettings.fogDensity = sceneDensity;
    }

    /// <summary>For UnityEvents: turn the thin fog on or off (e.g. off after a cutscene).</summary>
    public void SetThinFog(bool on) => enabled = on;

    void LateUpdate()
    {
        // Another script changed the fog (e.g. Otto's ending sets a morning fog): use that as the new outside value.
        if (lastWritten >= 0f && !Mathf.Approximately(RenderSettings.fogDensity, lastWritten))
        {
            sceneDensity = RenderSettings.fogDensity;
            current = Mathf.Min(current, sceneDensity);
        }

        Camera cam = viewCamera != null && viewCamera.isActiveAndEnabled ? viewCamera : ActiveCamera();
        float target = sceneDensity;
        if (cam != null && sceneDensity > densityInside)
        {
            float t = Mathf.Clamp01(DistanceOutside(cam.transform.position) / fadeDistance);
            t = t * t * (3f - 2f * t); // smoothstep
            // Blend in log space: fog density works like an exponent, so this looks even.
            float inside = Mathf.Max(densityInside, 0.00001f);
            target = Mathf.Exp(Mathf.Lerp(Mathf.Log(inside), Mathf.Log(sceneDensity), t));
        }

        current = smoothTime > 0f
            ? Mathf.SmoothDamp(current, target, ref velocity, smoothTime, Mathf.Infinity, Time.unscaledDeltaTime)
            : target;
        RenderSettings.fogDensity = current;
        lastWritten = RenderSettings.fogDensity;
    }

    /// <summary>0 inside the box, otherwise the distance in metres to the box.</summary>
    public float DistanceOutside(Vector3 worldPosition)
    {
        Vector3 local = transform.InverseTransformPoint(worldPosition) - center;
        Vector3 half = size * 0.5f;
        Vector3 clamped = new Vector3(
            Mathf.Clamp(local.x, -half.x, half.x),
            Mathf.Clamp(local.y, -half.y, half.y),
            Mathf.Clamp(local.z, -half.z, half.z));
        Vector3 closest = transform.TransformPoint(clamped + center);
        return Vector3.Distance(worldPosition, closest);
    }

    static Camera ActiveCamera()
    {
        Camera best = null;
        foreach (var c in Camera.allCameras)
        {
            if (c.targetTexture != null) continue;
            if (best == null || c.depth >= best.depth) best = c;
        }
        return best != null ? best : Camera.main;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = new Color(0.5f, 0.8f, 1f, 0.15f);
        Gizmos.DrawCube(center, size);
        Gizmos.color = new Color(0.5f, 0.8f, 1f, 0.9f);
        Gizmos.DrawWireCube(center, size);
    }
}
