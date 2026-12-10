using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AudioManager : MonoBehaviour
{
    private static AudioManager instance;
    private static bool quitting;

    public static AudioManager Instance
    {
        get
        {
            if (instance == null && !quitting)
            {
                instance = FindFirstObjectByType<AudioManager>();
                if (instance == null)
                {
                    instance = new GameObject("AudioManager").AddComponent<AudioManager>();
                }
                instance.Initialize();
            }
            return instance;
        }
    }

    [Header("Clips")]
    [Tooltip("Optional. Clips in a Resources folder are loaded by themselves; add clips here only if they live somewhere else.")]
    [SerializeField] private List<AudioClip> extraClips = new List<AudioClip>();

    [Header("Tuning")]
    [Tooltip("Seconds a music or ambience change takes to fade.")]
    [SerializeField] private float fadeTime = 1.5f;
    [Tooltip("Random pitch change on each SFX so repeated steps don't sound identical. 0 = off.")]
    [Range(0f, 0.3f)] [SerializeField] private float sfxPitchVariation = 0.05f;
    [Tooltip("Distance in meters where a 3D sound is no longer heard.")]
    [SerializeField] private float sfx3DMaxDistance = 25f;

    private readonly Dictionary<string, List<AudioClip>> library = new Dictionary<string, List<AudioClip>>();
    private readonly HashSet<string> warnedMissing = new HashSet<string>();
    private readonly HashSet<AudioSource> fading = new HashSet<AudioSource>();

    private const int SfxSourceCount = 6;
    private readonly List<AudioSource> sfxSources = new List<AudioSource>();
    private int nextSfxSource;
    private readonly Dictionary<string, AudioClip> lastPlayed = new Dictionary<string, AudioClip>();
    private AudioSource musicSource;
    private AudioSource ambienceSource;
    private Coroutine musicFade;
    private Coroutine ambienceFade;
    private bool initialized;

    // ----- Setup -----

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        instance = null;
        quitting = false;
    }

    private static void OnQuitting()
    {
        quitting = true;
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        Initialize();
    }

    private void Initialize()
    {
        if (initialized)
        {
            return;
        }
        initialized = true;

        Application.quitting -= OnQuitting;
        Application.quitting += OnQuitting;

        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);

        for (int i = 0; i < SfxSourceCount; i++)
        {
            sfxSources.Add(CreateSource("SFX " + i, false));
        }
        musicSource = CreateSource("Music", true);
        ambienceSource = CreateSource("Ambience", true);

        BuildLibrary();

        GameSettings.OnChanged += ApplyVolumes;
        ApplyVolumes();
    }

    private void OnDestroy()
    {
        if (initialized)
        {
            GameSettings.OnChanged -= ApplyVolumes;
        }
        if (instance == this)
        {
            instance = null;
        }
    }

    private AudioSource CreateSource(string sourceName, bool loop)
    {
        var child = new GameObject(sourceName);
        child.transform.SetParent(transform, false);
        var source = child.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = loop;
        source.spatialBlend = 0f;
        return source;
    }

    private void BuildLibrary()
    {
        library.Clear();
        foreach (var clip in Resources.LoadAll<AudioClip>(""))
        {
            AddToLibrary(clip);
        }
        foreach (var clip in extraClips)
        {
            AddToLibrary(clip);
        }
    }

    private void AddToLibrary(AudioClip clip)
    {
        if (clip == null)
        {
            return;
        }

        string key = clip.name.TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9');
        if (key.Length == 0)
        {
            key = clip.name;
        }

        if (!library.TryGetValue(key, out var list))
        {
            list = new List<AudioClip>();
            library.Add(key, list);
        }
        if (!list.Contains(clip))
        {
            list.Add(clip);
        }
    }

    private AudioClip GetClip(string clipName)
    {
        if (library.TryGetValue(clipName, out var list) && list.Count > 0)
        {
            AudioClip clip = list[UnityEngine.Random.Range(0, list.Count)];
            if (list.Count > 1)
            {
                lastPlayed.TryGetValue(clipName, out var last);
                while (clip == last)
                {
                    clip = list[UnityEngine.Random.Range(0, list.Count)];
                }
            }
            lastPlayed[clipName] = clip;
            return clip;
        }

        if (warnedMissing.Add(clipName))
        {
            Debug.LogWarning($"AudioManager: no clip named '{clipName}'. Put the sound file in Assets/Audio/Resources.", this);
        }
        return null;
    }

    public bool HasClip(string clipName) => library.ContainsKey(clipName);

    // ----- Sound effects -----

    public void PlaySFX(string clipName, float volumeScale = 1f, float pitchVariation = -1f)
    {
        var clip = GetClip(clipName);
        if (clip == null)
        {
            return;
        }
        if (pitchVariation < 0f)
        {
            pitchVariation = sfxPitchVariation;
        }
        pitchVariation = SoundSettings.RandomPitch(clip, pitchVariation);
        volumeScale *= SoundSettings.Volume(clip);

        AudioSource source = sfxSources[nextSfxSource];
        nextSfxSource = (nextSfxSource + 1) % sfxSources.Count;

        source.pitch = SoundSettings.Pitch(clip) * (1f + UnityEngine.Random.Range(-pitchVariation, pitchVariation));
        source.PlayOneShot(clip, volumeScale);
    }

    public void PlaySFXAt(string clipName, Vector3 position, float volumeScale = 1f)
    {
        var clip = GetClip(clipName);
        if (clip == null)
        {
            return;
        }

        var temp = new GameObject("SFX_" + clip.name);
        temp.transform.position = position;
        var source = temp.AddComponent<AudioSource>();
        source.clip = clip;
        source.spatialBlend = 1f;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.minDistance = 1f;
        source.maxDistance = sfx3DMaxDistance;
        float pitchVariation = SoundSettings.RandomPitch(clip, sfxPitchVariation);
        source.pitch = SoundSettings.Pitch(clip) * (1f + UnityEngine.Random.Range(-pitchVariation, pitchVariation));
        source.volume = GameSettings.EffectiveSfxVolume * volumeScale * SoundSettings.Volume(clip);
        source.Play();
        Destroy(temp, clip.length / Mathf.Max(0.01f, source.pitch) + 0.1f);
    }

    // ----- Music and ambience -----

    public void PlayMusic(string clipName)
    {
        StartFade(ref musicFade, musicSource, GetClip(clipName), () => GameSettings.EffectiveMusicVolume);
    }

    public void StopMusic()
    {
        StartFade(ref musicFade, musicSource, null, () => GameSettings.EffectiveMusicVolume);
    }

    public void PlayAmbience(string clipName)
    {
        StartFade(ref ambienceFade, ambienceSource, GetClip(clipName), () => GameSettings.EffectiveSfxVolume);
    }

    public void StopAmbience()
    {
        StartFade(ref ambienceFade, ambienceSource, null, () => GameSettings.EffectiveSfxVolume);
    }

    private void StartFade(ref Coroutine running, AudioSource source, AudioClip next, Func<float> targetVolume)
    {
        if (next != null && source.clip == next && source.isPlaying)
        {
            return;
        }

        if (running != null)
        {
            StopCoroutine(running);
        }
        running = StartCoroutine(FadeTo(source, next, targetVolume));
    }

    private IEnumerator FadeTo(AudioSource source, AudioClip next, Func<float> targetVolume)
    {
        fading.Add(source);

        if (source.isPlaying && fadeTime > 0f)
        {
            float start = source.volume;
            for (float t = 0f; t < fadeTime; t += Time.unscaledDeltaTime)
            {
                source.volume = Mathf.Lerp(start, 0f, t / fadeTime);
                yield return null;
            }
        }

        source.Stop();
        source.clip = next;
        if (next == null)
        {
            source.volume = targetVolume();
            fading.Remove(source);
            yield break;
        }

        source.pitch = SoundSettings.Pitch(next);
        source.volume = 0f;
        source.Play();
        for (float t = 0f; t < fadeTime; t += Time.unscaledDeltaTime)
        {
            source.volume = Mathf.Lerp(0f, targetVolume() * SoundSettings.Volume(next), t / fadeTime);
            yield return null;
        }
        source.volume = targetVolume() * SoundSettings.Volume(next);
        fading.Remove(source);
    }

    // ----- Volume -----

    private void ApplyVolumes()
    {
        if (sfxSources.Count == 0)
        {
            return;
        }

        foreach (AudioSource source in sfxSources)
        {
            source.volume = GameSettings.EffectiveSfxVolume;
        }
        if (!fading.Contains(musicSource))
        {
            musicSource.volume = GameSettings.EffectiveMusicVolume * SoundSettings.Volume(musicSource.clip);
        }
        if (!fading.Contains(ambienceSource))
        {
            ambienceSource.volume = GameSettings.EffectiveSfxVolume * SoundSettings.Volume(ambienceSource.clip);
        }
    }
}
