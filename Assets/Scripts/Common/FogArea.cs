using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Makes the fog thinner in one area, e.g. inside the cottage so the lake can be seen through the window,
/// or at the hole in the cave wall so the last room's bridge can be seen.
/// The area is a box (Center + Size, turns and scales with the object; light blue box in the Scene view).
/// Outside the box the fog thickens back to the scene's own fog density (Lighting window) over Fade Distance,
/// measured from the camera that is drawing the picture (player camera or a cutscene camera).
/// Optional Look Target: the fog is thin only while the camera also looks towards that point
/// (within Look Angle; fully thick again Look Fade Angle further).
/// Several FogAreas work together: the thinnest fog any of them asks for is used.
/// The scene's fog settings are not changed: they are read at start and put back when every FogArea is off.
/// If another script sets RenderSettings.fogDensity while this runs, that value becomes the new outside density.
/// </summary>
public class FogArea : MonoBehaviour
{
    static readonly List<FogArea> areas = new List<FogArea>();
    static float sceneDensity;
    static bool captured;
    static float current;
    static float velocity;
    static float lastWritten = -1f;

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

    [Header("Only while looking at (optional)")]
    [Tooltip("Empty = the fog is thin in the box whichever way the camera looks. Set = only while the camera looks towards this point.")]
    [SerializeField] Transform lookTarget;
    [Tooltip("Degrees between the view direction and the Look Target that still count as looking at it.")]
    [SerializeField, Range(1f, 90f)] float lookAngle = 25f;
    [Tooltip("Degrees past Look Angle over which the fog grows back.")]
    [SerializeField, Range(1f, 90f)] float lookFadeAngle = 20f;

    [Header("Optional")]
    [Tooltip("Camera whose position counts. Empty = the active camera with the highest Depth.")]
    [SerializeField] Camera viewCamera;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        areas.Clear();
        captured = false;
        lastWritten = -1f;
        velocity = 0f;
    }

    void OnEnable()
    {
        if (!captured)
        {
            sceneDensity = RenderSettings.fogDensity;
            current = sceneDensity;
            velocity = 0f;
            lastWritten = -1f;
            captured = true;
        }
        if (!areas.Contains(this)) areas.Add(this);
    }

    void OnDisable()
    {
        areas.Remove(this);
        if (areas.Count > 0 || !captured) return;
        // The last FogArea turned off: put the scene's density back, unless something else changed the fog meanwhile.
        if (lastWritten < 0f || Mathf.Approximately(RenderSettings.fogDensity, lastWritten))
            RenderSettings.fogDensity = sceneDensity;
        captured = false;
    }

    /// <summary>For UnityEvents: turn the thin fog on or off (e.g. off after a cutscene).</summary>
    public void SetThinFog(bool on) => enabled = on;

    void LateUpdate()
    {
        // One FogArea (the first one enabled) does the work for all of them, so they never fight over the fog.
        if (areas.Count == 0 || areas[0] != this) return;

        // Another script changed the fog (e.g. Otto's ending sets a morning fog): use that as the new outside value.
        if (lastWritten >= 0f && !Mathf.Approximately(RenderSettings.fogDensity, lastWritten))
        {
            sceneDensity = RenderSettings.fogDensity;
            current = Mathf.Min(current, sceneDensity);
        }

        float target = sceneDensity;
        float smooth = smoothTime;
        foreach (var area in areas)
        {
            if (area == null) continue;
            float wanted = area.WantedDensity();
            if (wanted < target)
            {
                target = wanted;
                smooth = area.smoothTime;
            }
        }

        current = smooth > 0f
            ? Mathf.SmoothDamp(current, target, ref velocity, smooth, Mathf.Infinity, Time.unscaledDeltaTime)
            : target;
        RenderSettings.fogDensity = current;
        lastWritten = RenderSettings.fogDensity;
    }

    /// <summary>The fog density this area asks for right now (the scene's density when the camera is far away).</summary>
    float WantedDensity()
    {
        Camera cam = viewCamera != null && viewCamera.isActiveAndEnabled ? viewCamera : ActiveCamera();
        if (cam == null || sceneDensity <= densityInside) return sceneDensity;

        float t = Mathf.Clamp01(DistanceOutside(cam.transform.position) / fadeDistance);
        if (lookTarget != null)
        {
            float angle = Vector3.Angle(cam.transform.forward, lookTarget.position - cam.transform.position);
            t = Mathf.Max(t, Mathf.Clamp01((angle - lookAngle) / lookFadeAngle));
        }
        t = t * t * (3f - 2f * t); // smoothstep
        // Blend in log space: fog density works like an exponent, so this looks even.
        float inside = Mathf.Max(densityInside, 0.00001f);
        return Mathf.Exp(Mathf.Lerp(Mathf.Log(inside), Mathf.Log(sceneDensity), t));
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
        if (lookTarget != null)
        {
            Gizmos.matrix = Matrix4x4.identity;
            Gizmos.DrawLine(transform.TransformPoint(center), lookTarget.position);
            Gizmos.DrawWireSphere(lookTarget.position, 1f);
        }
    }
}
