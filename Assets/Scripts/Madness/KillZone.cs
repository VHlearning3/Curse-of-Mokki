using UnityEngine;

/// <summary>
/// Instant death area, e.g. the pit under the bridge in the god chamber.
/// The area is a box (Center + Size, turns and scales with the object; red box in the Scene view).
/// When the player is inside and not dead yet, PlayerMadness.TakeHit(Damage) kills them
/// (the normal death screen and save point respawn follow). Works again after every respawn.
/// </summary>
public class KillZone : MonoBehaviour
{
    [Header("Area")]
    [SerializeField] Vector3 center = Vector3.zero;
    [SerializeField] Vector3 size = new Vector3(10f, 10f, 10f);

    [Header("Death")]
    [Tooltip("Madness added in one hit. Big enough to kill from any madness value.")]
    [SerializeField, Min(1f)] float damage = 1000f;
    [Tooltip("Leave empty to find the player's PlayerMadness.")]
    [SerializeField] PlayerMadness madness;

    void Start()
    {
        if (madness == null) madness = FindFirstObjectByType<PlayerMadness>();
    }

    void Update()
    {
        if (madness == null || madness.IsDead) return;
        if (!Contains(madness.transform.position)) return;
        madness.TakeHit(damage);
    }

    /// <summary>True if the world position is inside the box.</summary>
    public bool Contains(Vector3 worldPosition)
    {
        Vector3 p = transform.InverseTransformPoint(worldPosition) - center;
        Vector3 half = size * 0.5f;
        return Mathf.Abs(p.x) <= half.x && Mathf.Abs(p.y) <= half.y && Mathf.Abs(p.z) <= half.z;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = new Color(1f, 0.1f, 0.1f, 0.15f);
        Gizmos.DrawCube(center, size);
        Gizmos.color = new Color(1f, 0.1f, 0.1f, 0.9f);
        Gizmos.DrawWireCube(center, size);
    }
}
