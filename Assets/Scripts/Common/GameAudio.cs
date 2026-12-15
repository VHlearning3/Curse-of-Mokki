using UnityEngine;

/// <summary>
/// Picks the music and ambience that should play right now and tells AudioManager when that changes.
/// Order: main menu open → menu music; a cutscene with CutsceneMusic playing → its music;
/// otherwise the AudioZone the player stands in (highest Priority wins).
/// Put one in the game scene (MAIN SCENE > GameAudio).
/// </summary>
public class GameAudio : MonoBehaviour
{
    [Header("Main menu")]
    [Tooltip("Music while the main menu is open (name in Assets/Audio/Resources). Empty = none.")]
    [SerializeField] string menuMusic = "SFX_MUSMainMenu";
    [Tooltip("Ambience while the main menu is open. Empty = none.")]
    [SerializeField] string menuAmbience = "";

    [Header("Outside every zone")]
    [Tooltip("On = keep the sounds of the last zone the player was in. Off = use the two below.")]
    [SerializeField] bool keepLastZone = true;
    [SerializeField] string defaultMusic = "";
    [SerializeField] string defaultAmbience = "";

    [Header("Music that plays only once")]
    [Tooltip("These tracks play to their end once and then stop (no loop) until another track has played, e.g. SFX_MUSIntro: plays from the intro until the player goes to sleep or the song ends.")]
    [SerializeField] string[] playOnceMusic = { "SFX_MUSIntro" };

    [Header("Now (read only)")]
    [SerializeField] string playingMusic;
    [SerializeField] string playingAmbience;
    [SerializeField] AudioZone currentZone;

    Transform player;
    string onceTrack;        // play-once track that is playing now
    float onceEndsAt;        // unscaled time when it has played to its end
    string onceFinished;     // play-once track that has finished: not started again
    string zoneMusic;
    string zoneAmbience;
    bool applied;

    void OnDisable() => applied = false;

    void Update()
    {
        var audio = AudioManager.Instance;
        if (audio == null) return;

        if (player == null)
        {
            var movement = FindFirstObjectByType<PlayerMovement>();
            if (movement != null) player = movement.transform;
        }

        currentZone = player != null ? AudioZone.Find(player.position) : null;
        if (currentZone != null)
        {
            zoneMusic = currentZone.Music;
            zoneAmbience = currentZone.Ambience;
        }
        else if (!keepLastZone || zoneMusic == null)
        {
            zoneMusic = defaultMusic;
            zoneAmbience = defaultAmbience;
        }

        string music = zoneMusic;
        string ambience = zoneAmbience;

        var cutscene = CutsceneMusic.Playing;
        if (cutscene != null)
        {
            music = cutscene.Music;
            if (cutscene.OverrideAmbience) ambience = cutscene.Ambience;
        }

        if (MainMenu.IsOpen)
        {
            music = menuMusic;
            ambience = menuAmbience;
        }

        music ??= "";
        ambience ??= "";
        music = PlayOnce(music);

        if (!applied || music != playingMusic)
        {
            playingMusic = music;
            if (music.Length == 0) audio.StopMusic();
            else audio.PlayMusic(music);
        }
        if (!applied || ambience != playingAmbience)
        {
            playingAmbience = ambience;
            if (ambience.Length == 0) audio.StopAmbience();
            else audio.PlayAmbience(ambience);
        }
        applied = true;
    }

    /// <summary>Play-once tracks: started once, stopped (silence) once they have played to their end.</summary>
    string PlayOnce(string music)
    {
        if (music.Length == 0 || System.Array.IndexOf(playOnceMusic, music) < 0)
        {
            if (music.Length > 0) onceFinished = null; // another track played: the play-once track may play again later
            onceTrack = null;
            return music;
        }
        if (music == onceFinished) return "";
        if (music != onceTrack)
        {
            onceTrack = music;
            var clip = ClipLookup.Get(music);
            float length = clip != null ? clip.length / Mathf.Max(0.01f, SoundSettings.Pitch(clip)) : float.PositiveInfinity;
            onceEndsAt = Time.unscaledTime + length - 1.6f; // stop just before the loop point (AudioManager fades 1.5 s)
            return music;
        }
        if (Time.unscaledTime >= onceEndsAt)
        {
            onceFinished = music;
            onceTrack = null;
            return "";
        }
        return music;
    }
}
