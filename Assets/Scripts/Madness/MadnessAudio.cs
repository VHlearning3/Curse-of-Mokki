using UnityEngine;

/// <summary>
/// Madness sounds (GDD SFX_Madness: "whispering… effect when madness is high"), on the player:
/// - Whisper: loops, fades in from Whisper Start % and is loudest at 100 % madness.
/// - Heartbeat (SFX_HeartBeat): loops from Heartbeat Start % madness (quiet), louder and faster until Heartbeat Full % (loudest and fastest from there on).
/// Per sound file volume / pitch: Assets/Audio/Resources/SoundSettings.
/// - During a madness attack (MadnessEpisode) the heartbeat is heard at least at Episode Heartbeat Volume.
/// Volumes follow the game's SFX volume; paused while a menu is open; silent after death.
/// Needs PlayerMadness on the same object (or set it).
/// </summary>
public class MadnessAudio : MonoBehaviour
{
    [Tooltip("Leave empty to use PlayerMadness on this object.")]
    [SerializeField] PlayerMadness madness;

    [Header("Whisper (SFX_Madness)")]
    [Tooltip("Empty = found by name 'SFX_Madness' in Assets/Audio/Resources.")]
    [SerializeField] AudioClip whisperClip;
    [SerializeField] bool whisperEnabled = true;
    [Tooltip("Madness % where the whisper starts to be heard.")]
    [SerializeField, Range(0f, 100f)] float whisperStartPercent = 60f;
    [Tooltip("Volume at 100 % madness.")]
    [SerializeField, Range(0f, 1f)] float whisperMaxVolume = 0.7f;

    [Header("Heartbeat (SFX_HeartBeat)")]
    [Tooltip("Empty = found by name 'SFX_HeartBeat' in Assets/Audio/Resources.")]
    [SerializeField] AudioClip heartbeatClip;
    [SerializeField] bool heartbeatEnabled = true;
    [Tooltip("Madness % where the heartbeat starts, quietly (sanity = 100 − madness, so 20 = sanity 80).")]
    [SerializeField, Range(0f, 100f)] float heartbeatStartPercent = 20f;
    [Tooltip("Madness % where the heartbeat is at its loudest and fastest (80 = the danger zone, where a hit kills). It stays there above this.")]
    [SerializeField, Range(0f, 100f)] float heartbeatFullPercent = 80f;
    [Tooltip("Volume at Heartbeat Start % and at Heartbeat Full %.")]
    [SerializeField] Vector2 heartbeatVolume = new Vector2(0.1f, 1f);
    [Tooltip("Playback speed at Heartbeat Start % and at Heartbeat Full % (faster = quicker beats, slightly higher).")]
    [SerializeField] Vector2 heartbeatSpeed = new Vector2(1f, 1.4f);

    [Header("Heartbeat during a madness attack")]
    [Tooltip("On = while a madness attack plays (MadnessEpisode, e.g. the sanity lost spots in the forest) the heartbeat is heard at least this loud, even at low madness.")]
    [SerializeField] bool heartbeatDuringEpisode = true;
    [SerializeField, Range(0f, 1f)] float episodeHeartbeatVolume = 0.8f;
    [Tooltip("Playback speed of the heartbeat during an attack (if madness alone isn't already faster).")]
    [SerializeField, Min(0.1f)] float episodeHeartbeatSpeed = 1.25f;
    [Tooltip("Leave empty to use MadnessEpisode on this object.")]
    [SerializeField] MadnessEpisode episode;

    [Header("Fading")]
    [Tooltip("How fast the volumes follow madness (per second). Lower = smoother.")]
    [SerializeField, Min(0.1f)] float fadeSpeed = 1.5f;

    [Header("Debug (live)")]
    [SerializeField, Range(0f, 1f)] float whisperVolumeNow;
    [SerializeField, Range(0f, 1f)] float heartbeatVolumeNow;

    /// <summary>Heartbeat volume now (0–1, before the game's SFX volume). 0 = no heartbeat.</summary>
    public float HeartbeatVolume => heartbeatVolumeNow;
    /// <summary>True while the heartbeat sound is playing (not paused).</summary>
    public bool HeartbeatPlaying => heartbeatSource != null && heartbeatSource.isPlaying;
    /// <summary>Playback position in the heartbeat clip (seconds), for syncing a HUD heart to the beats.</summary>
    public float HeartbeatClipTime => heartbeatSource != null ? heartbeatSource.time : 0f;

    AudioSource whisperSource;
    AudioSource heartbeatSource;
    bool paused;

    void Awake()
    {
        if (madness == null) madness = GetComponent<PlayerMadness>();
        if (episode == null) episode = GetComponent<MadnessEpisode>();
        if (whisperClip == null) whisperClip = ClipLookup.Get("SFX_Madness");
        if (heartbeatClip == null) heartbeatClip = ClipLookup.Get("SFX_HeartBeat");
        whisperSource = MakeSource("MadnessWhisper", whisperClip);
        heartbeatSource = MakeSource("MadnessHeartbeat", heartbeatClip);
    }

    AudioSource MakeSource(string name, AudioClip clip)
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.clip = clip;
        source.loop = true;
        source.playOnAwake = false;
        source.spatialBlend = 0f; // 2D, "inside the head"
        source.volume = 0f;
        return source;
    }

    void OnDisable()
    {
        whisperVolumeNow = heartbeatVolumeNow = 0f;
        if (whisperSource != null) whisperSource.Stop();
        if (heartbeatSource != null) heartbeatSource.Stop();
    }

    void Update() => Tick(Time.unscaledDeltaTime);

    /// <summary>One frame (separate from Update so tests can step time).</summary>
    void Tick(float dt)
    {
        if (madness == null) return;

        bool menu = MenuUtility.AnyMenuOpen;
        if (menu != paused)
        {
            paused = menu;
            if (paused) { whisperSource.Pause(); heartbeatSource.Pause(); }
            else { whisperSource.UnPause(); heartbeatSource.UnPause(); }
        }
        if (paused) return;

        float m = madness.Madness;          // 0 … 100
        bool alive = !madness.IsDead;

        float whisperTarget = whisperEnabled && alive ? Ramp(m, whisperStartPercent) * whisperMaxVolume : 0f;
        float heartT = Ramp(m, heartbeatStartPercent, heartbeatFullPercent);
        bool heartOn = heartbeatEnabled && alive && m >= heartbeatStartPercent;
        float heartTarget = heartOn ? Mathf.Lerp(heartbeatVolume.x, heartbeatVolume.y, heartT) : 0f;
        float heartSpeed = Mathf.Lerp(heartbeatSpeed.x, heartbeatSpeed.y, heartT);
        if (heartbeatDuringEpisode && heartbeatEnabled && alive && episode != null && episode.IsPlaying)
        {
            heartTarget = Mathf.Max(heartTarget, episodeHeartbeatVolume);
            heartSpeed = Mathf.Max(heartSpeed, episodeHeartbeatSpeed);
        }

        whisperVolumeNow = Mathf.MoveTowards(whisperVolumeNow, whisperTarget, fadeSpeed * dt);
        heartbeatVolumeNow = Mathf.MoveTowards(heartbeatVolumeNow, heartTarget, fadeSpeed * dt);

        float sfx = GameSettings.EffectiveSfxVolume;
        Apply(whisperSource, whisperVolumeNow * sfx * SoundSettings.Volume(whisperClip));
        Apply(heartbeatSource, heartbeatVolumeNow * sfx * SoundSettings.Volume(heartbeatClip));
        whisperSource.pitch = SoundSettings.Pitch(whisperClip);
        heartbeatSource.pitch = heartSpeed * SoundSettings.Pitch(heartbeatClip);
    }

    /// <summary>0 at start%, 1 at 100 %.</summary>
    static float Ramp(float madnessValue, float startPercent) => Ramp(madnessValue, startPercent, PlayerMadness.MaxMadness);

    /// <summary>0 at start%, 1 at full% and above.</summary>
    static float Ramp(float madnessValue, float startPercent, float fullPercent)
    {
        if (fullPercent <= startPercent) return madnessValue >= startPercent ? 1f : 0f;
        return Mathf.Clamp01((madnessValue - startPercent) / (fullPercent - startPercent));
    }

    static void Apply(AudioSource source, float volume)
    {
        if (source == null || source.clip == null) return;
        source.volume = volume;
        if (volume > 0.001f) { if (!source.isPlaying) source.Play(); }
        else if (source.isPlaying) source.Stop();
    }
}
