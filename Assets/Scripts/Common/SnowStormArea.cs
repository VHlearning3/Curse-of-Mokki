using UnityEngine;

/// <summary>
/// Jesse's snowstorm (Assets/Art/VFX/SnowStorm.prefab) around the player: it follows the player and snows only
/// while the player is in one of the Snow Zones (the forest AudioZone). In a zone with a higher priority
/// (cottage, cave) it stops at once and starts again when the player is back outside.
/// Put it on the SnowStorm object in the scene.
/// </summary>
public class SnowStormArea : MonoBehaviour
{
    [Tooltip("AudioZones where it snows (MAIN SCENE: Zone_Forest). Inside any other zone the storm stops.")]
    [SerializeField] AudioZone[] snowZones;
    [Tooltip("Move this object to the player every frame (plus Offset). Off = leave it where it is.")]
    [SerializeField] bool followPlayer = true;
    [SerializeField] Vector3 offset = Vector3.zero;

    [Header("Now (read only)")]
    [SerializeField] bool snowing = true;

    ParticleSystem[] systems;
    Transform player;

    void Awake() => systems = GetComponentsInChildren<ParticleSystem>(true);

    void LateUpdate()
    {
        if (player == null)
        {
            var movement = FindFirstObjectByType<PlayerMovement>();
            if (movement == null) return;
            player = movement.transform;
        }

        if (followPlayer) transform.position = player.position + offset;

        var zone = AudioZone.Find(player.position);
        if (zone == null) return; // outside every zone: keep what it was
        bool snow = snowZones != null && System.Array.IndexOf(snowZones, zone) >= 0;
        if (snow == snowing) return;
        snowing = snow;
        foreach (var ps in systems)
        {
            if (ps == null) continue;
            if (snow) ps.Play(false);
            else ps.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }
}
