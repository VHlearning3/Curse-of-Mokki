using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Playables;

/// <summary>
/// Music while a cutscene plays (while its PlayableDirector is playing). GameAudio picks it up;
/// when the cutscene ends the music of the player's AudioZone comes back.
/// Put it on the cutscene object next to CutscenePlayer.
/// </summary>
public class CutsceneMusic : MonoBehaviour
{
    static readonly List<CutsceneMusic> all = new List<CutsceneMusic>();

    [SerializeField] PlayableDirector director;
    [Tooltip("Music during the cutscene (name in Assets/Audio/Resources). Empty = no music during the cutscene.")]
    [SerializeField] string music = "";
    [Tooltip("On = also change the ambience during the cutscene (the one below, empty = none). Off = the zone's ambience keeps playing.")]
    [SerializeField] bool overrideAmbience = false;
    [SerializeField] string ambience = "";

    public string Music => music;
    public bool OverrideAmbience => overrideAmbience;
    public string Ambience => ambience;

    /// <summary>A cutscene with CutsceneMusic that is playing now, or null.</summary>
    public static CutsceneMusic Playing
    {
        get
        {
            foreach (var c in all)
                if (c != null && c.director != null && c.director.state == PlayState.Playing) return c;
            return null;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => all.Clear();

    void Reset() => director = GetComponent<PlayableDirector>();

    void OnEnable()
    {
        if (!all.Contains(this)) all.Add(this);
    }

    void OnDisable() => all.Remove(this);
}
