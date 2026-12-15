using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Area where cultists never chase the player (Vili 2026-12-15: the cave's last room).
/// While the player is inside: no cultist can see the player, and every chase, attack and search
/// stops at once (they go back to their patrol). Cultists never walk into the area, and noises
/// (thrown stones) inside it are ignored. A box (Center + Size, turns and scales with the object;
/// green box in the Scene view).
/// </summary>
public class CultistSafeZone : MonoBehaviour
{
    static readonly List<CultistSafeZone> zones = new List<CultistSafeZone>();

    [SerializeField] Vector3 center = Vector3.zero;
    [SerializeField] Vector3 size = new Vector3(20f, 10f, 20f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => zones.Clear();

    void OnEnable()
    {
        if (!zones.Contains(this)) zones.Add(this);
    }

    void OnDisable() => zones.Remove(this);

    /// <summary>True if the world position is inside this box.</summary>
    public bool ContainsPoint(Vector3 worldPosition)
    {
        Vector3 p = transform.InverseTransformPoint(worldPosition) - center;
        Vector3 half = size * 0.5f;
        return Mathf.Abs(p.x) <= half.x && Mathf.Abs(p.y) <= half.y && Mathf.Abs(p.z) <= half.z;
    }

    /// <summary>True if the world position is inside any active safe zone.</summary>
    public static bool Contains(Vector3 worldPosition)
    {
        foreach (var zone in zones)
            if (zone != null && zone.ContainsPoint(worldPosition)) return true;
        return false;
    }

    void OnDrawGizmos() => DrawBox(0.06f);
    void OnDrawGizmosSelected() => DrawBox(0.2f);

    void DrawBox(float fill)
    {
        Gizmos.matrix = transform.localToWorldMatrix;
        var color = new Color(0.3f, 1f, 0.35f, fill);
        Gizmos.color = color;
        Gizmos.DrawCube(center, size);
        color.a = 0.9f;
        Gizmos.color = color;
        Gizmos.DrawWireCube(center, size);
    }
}
