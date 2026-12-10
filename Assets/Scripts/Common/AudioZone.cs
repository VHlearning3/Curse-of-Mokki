using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Playables;

/// <summary>
/// An area with its own ambience and music. GameAudio plays them while the player is inside.
/// The area is a box (Center + Size, turns and scales with the object; teal box in the Scene view).
/// Where zones overlap, the highest Priority wins (cottage inside the forest).
/// Optional: after a cutscene has started, the zone switches to other sounds (cottage after the night).
/// </summary>
public class AudioZone : MonoBehaviour
{
    static readonly List<AudioZone> zones = new List<AudioZone>();

    [Header("Sounds (names in Assets/Audio/Resources, empty = none)")]
    [Tooltip("Ambience loop, e.g. SFX_AMBForest. Empty = no ambience here.")]
    [SerializeField] string ambience = "";
    [Tooltip("Music, e.g. SFX_MUSSnowStorm. Empty = no music here.")]
    [SerializeField] string music = "";

    [Header("Area")]
    [Tooltip("Where zones overlap, the highest number wins (forest 0, cave 5, cottage / chamber 10).")]
    [SerializeField] int priority = 0;
    [SerializeField] Vector3 center = Vector3.zero;
    [SerializeField] Vector3 size = new Vector3(10f, 5f, 10f);

    [Header("After a cutscene (optional)")]
    [Tooltip("Once this cutscene has started, the zone uses the two sounds below instead.")]
    [SerializeField] PlayableDirector changeAfter;
    [SerializeField] string ambienceAfter = "";
    [SerializeField] string musicAfter = "";
    [Tooltip("Read only: true once the cutscene above has started.")]
    [SerializeField] bool changed;

    public string Ambience => changed ? ambienceAfter : ambience;
    public string Music => changed ? musicAfter : music;
    public int Priority => priority;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => zones.Clear();

    void OnEnable()
    {
        changed = false;
        if (!zones.Contains(this)) zones.Add(this);
    }

    void OnDisable() => zones.Remove(this);

    void Update()
    {
        if (!changed && changeAfter != null && changeAfter.state == PlayState.Playing) changed = true;
    }

    public bool Contains(Vector3 worldPosition)
    {
        Vector3 p = transform.InverseTransformPoint(worldPosition) - center;
        Vector3 half = size * 0.5f;
        return Mathf.Abs(p.x) <= half.x && Mathf.Abs(p.y) <= half.y && Mathf.Abs(p.z) <= half.z;
    }

    /// <summary>The zone with the highest priority that contains the position, or null.</summary>
    public static AudioZone Find(Vector3 worldPosition)
    {
        AudioZone best = null;
        foreach (var zone in zones)
        {
            if (zone == null || !zone.Contains(worldPosition)) continue;
            if (best == null || zone.priority >= best.priority) best = zone;
        }
        return best;
    }

    void OnDrawGizmos() => DrawBox(0.08f);
    void OnDrawGizmosSelected() => DrawBox(0.2f);

    void DrawBox(float fill)
    {
        Gizmos.matrix = transform.localToWorldMatrix;
        var color = new Color(0.2f, 0.9f, 0.85f, fill);
        Gizmos.color = color;
        Gizmos.DrawCube(center, size);
        color.a = 0.9f;
        Gizmos.color = color;
        Gizmos.DrawWireCube(center, size);
    }
}
