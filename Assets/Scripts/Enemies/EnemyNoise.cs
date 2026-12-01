using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Anything that reacts to noises (stone hits). Register with EnemyNoise.Register in OnEnable, Unregister in OnDisable.</summary>
public interface INoiseListener
{
    /// <summary>World position of the listener (distance check).</summary>
    Vector3 ListenerPosition { get; }
    /// <summary>Multiplies the noise range for this listener (1 = normal hearing).</summary>
    float HearingMultiplier { get; }
    /// <summary>Called when a noise is heard. Return true if the listener reacts.</summary>
    bool HearNoise(Vector3 position);
}

/// <summary>
/// Noises enemies can hear (GDD: stone throwing distracts enemies). No scene setup.
/// Stone throwing (Otto) calls EnemyNoise.Make(hitPoint, range) when the stone lands;
/// every listener (CultistAI) within range goes to check the spot.
/// </summary>
public static class EnemyNoise
{
    /// <summary>A noise was made (position, range) — for debug drawing or other systems.</summary>
    public static event Action<Vector3, float> OnNoise;

    static readonly List<INoiseListener> listeners = new List<INoiseListener>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        listeners.Clear();
        OnNoise = null;
    }

    public static void Register(INoiseListener listener)
    {
        if (listener != null && !listeners.Contains(listener)) listeners.Add(listener);
    }

    public static void Unregister(INoiseListener listener) => listeners.Remove(listener);

    /// <summary>
    /// Makes a noise at a world position. Listeners closer than range × their hearing multiplier
    /// (measured on the ground, height ignored) react. Returns how many reacted.
    /// </summary>
    public static int Make(Vector3 position, float range)
    {
        OnNoise?.Invoke(position, range);
        if (range <= 0f) return 0;
        int reacted = 0;
        foreach (var listener in listeners.ToArray())
        {
            if (listener is UnityEngine.Object o && o == null) { listeners.Remove(listener); continue; }
            Vector3 d = listener.ListenerPosition - position;
            d.y = 0f;
            float r = range * Mathf.Max(0f, listener.HearingMultiplier);
            if (d.sqrMagnitude > r * r) continue;
            try { if (listener.HearNoise(position)) reacted++; }
            catch (Exception e) { Debug.LogException(e); }
        }
        return reacted;
    }
}
