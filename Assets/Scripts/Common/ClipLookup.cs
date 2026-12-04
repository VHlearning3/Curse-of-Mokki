using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Finds an AudioClip in a Resources folder by its GDD name, like AudioManager does:
/// "SFX_WolfHowling" finds SFX_WolfHowling, or one of SFX_WolfHowling1 … SFX_WolfHowling9 at random.
/// For sounds that must loop or be stopped (AudioManager.PlaySFX can't stop a sound).
/// </summary>
public static class ClipLookup
{
    static readonly Dictionary<string, AudioClip[]> cache = new Dictionary<string, AudioClip[]>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => cache.Clear();

    /// <summary>All clips for a name: the exact clip and/or name1 … name9. Empty if none.</summary>
    public static AudioClip[] GetAll(string name)
    {
        if (string.IsNullOrEmpty(name)) return new AudioClip[0];
        if (cache.TryGetValue(name, out var clips)) return clips;
        var list = new List<AudioClip>();
        var exact = Resources.Load<AudioClip>(name);
        if (exact != null) list.Add(exact);
        for (int i = 1; i <= 9; i++)
        {
            var alt = Resources.Load<AudioClip>(name + i);
            if (alt != null) list.Add(alt);
        }
        if (list.Count == 0) Debug.LogWarning("[ClipLookup] No clip named '" + name + "' (or " + name + "1…9) in a Resources folder.");
        clips = list.ToArray();
        cache[name] = clips;
        return clips;
    }

    /// <summary>One clip for a name (random among the numbered alternatives), or null.</summary>
    public static AudioClip Get(string name)
    {
        var clips = GetAll(name);
        return clips.Length == 0 ? null : clips[Random.Range(0, clips.Length)];
    }
}
