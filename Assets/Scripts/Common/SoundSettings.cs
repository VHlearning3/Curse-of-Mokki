using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Per sound file settings: volume, pitch and random pitch for every clip in Assets/Audio/Resources.
/// The asset is Assets/Audio/Resources/SoundSettings.asset (select it to tune; its Inspector lists every sound file
/// with sliders, a play button and the file's loudness). Volume multiplies the volume the playing script uses
/// (1 = unchanged), so one file can be made quieter or the pitch changed without touching any script or scene.
/// Scripts ask SoundSettings.Volume(clip) / Pitch(clip) / PitchVariation(clip, theirOwnValue).
/// </summary>
[CreateAssetMenu(menuName = "Curse of Mokki/Sound Settings", fileName = "SoundSettings")]
public class SoundSettings : ScriptableObject
{
    [Serializable]
    public class Entry
    {
        public AudioClip clip;
        [Tooltip("Multiplies the volume the playing script uses. 1 = unchanged, 0 = silent, above 1 = louder than the file (up to 4×; " +
                 "only where the playing script can boost, e.g. CultistSounds; others stop at 1).")]
        [Range(0f, 4f)] public float volume = 1f;
        [Tooltip("Playback speed / pitch. 1 = unchanged, 0.5 = an octave lower and slower, 2 = an octave higher and faster.")]
        [Range(0.5f, 2f)] public float pitch = 1f;
        [Tooltip("On = use Random Pitch below instead of the playing script's own random pitch.")]
        public bool overrideRandomPitch;
        [Tooltip("Random pitch change each time it plays (± this much, e.g. 0.05 = ±5 %).")]
        [Range(0f, 0.3f)] public float randomPitch = 0.05f;
    }

    public const string ResourcePath = "SoundSettings";
    public const string SoundFolder = "Assets/Audio/Resources";

    [SerializeField] List<Entry> sounds = new List<Entry>();

    public List<Entry> Sounds => sounds;

    static SoundSettings instance;
    static bool loaded;
    Dictionary<AudioClip, Entry> lookup;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        instance = null;
        loaded = false;
    }

    /// <summary>The settings asset (Assets/Audio/Resources/SoundSettings), or null if there is none.</summary>
    public static SoundSettings Instance
    {
        get
        {
            if (!loaded || instance == null)
            {
                loaded = true;
                instance = Resources.Load<SoundSettings>(ResourcePath);
            }
            return instance;
        }
    }

    /// <summary>The settings of one sound file, or null.</summary>
    public static Entry Find(AudioClip clip)
    {
        var s = Instance;
        if (s == null || clip == null) return null;
        if (s.lookup == null)
        {
            s.lookup = new Dictionary<AudioClip, Entry>();
            foreach (var e in s.sounds)
                if (e != null && e.clip != null) s.lookup[e.clip] = e;
        }
        return s.lookup.TryGetValue(clip, out var entry) ? entry : null;
    }

    /// <summary>Volume multiplier of a sound file (1 if it has no settings). Can be above 1 (boost, see AudioGain).</summary>
    public static float Volume(AudioClip clip) => Find(clip)?.volume ?? 1f;

    /// <summary>Pitch of a sound file (1 if it has no settings).</summary>
    public static float Pitch(AudioClip clip) => Find(clip)?.pitch ?? 1f;

    /// <summary>Random pitch for a sound file: its own value if set, otherwise the script's value.</summary>
    public static float RandomPitch(AudioClip clip, float scriptValue)
    {
        var e = Find(clip);
        return e != null && e.overrideRandomPitch ? e.randomPitch : scriptValue;
    }

    void OnValidate() => lookup = null; // edited in the Inspector (also live in Play Mode)
    void OnEnable() => lookup = null;
}

#if UNITY_EDITOR
[UnityEditor.CustomEditor(typeof(SoundSettings))]
public class SoundSettingsEditor : UnityEditor.Editor
{
    static readonly Dictionary<AudioClip, string> loudness = new Dictionary<AudioClip, string>();
    static GameObject previewObject;
    static AudioSource previewSource;
    string filter = "";
    bool? audioManagerUsesSettings;

    void OnEnable()
    {
        Sync((SoundSettings)target);
        var script = UnityEditor.AssetDatabase.FindAssets("AudioManager t:MonoScript");
        audioManagerUsesSettings = false;
        foreach (var guid in script)
        {
            var path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
            if (System.IO.Path.GetFileNameWithoutExtension(path) == "AudioManager" &&
                System.IO.File.ReadAllText(path).Contains("SoundSettings."))
                audioManagerUsesSettings = true;
        }
    }

    void OnDisable() => StopPreview();

    /// <summary>Adds every sound file in Assets/Audio/Resources, drops removed ones, sorts by name.</summary>
    static void Sync(SoundSettings s)
    {
        var clips = new List<AudioClip>();
        foreach (var guid in UnityEditor.AssetDatabase.FindAssets("t:AudioClip", new[] { SoundSettings.SoundFolder }))
        {
            var clip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(UnityEditor.AssetDatabase.GUIDToAssetPath(guid));
            if (clip != null) clips.Add(clip);
        }
        bool changed = s.Sounds.RemoveAll(e => e == null || e.clip == null) > 0;
        foreach (var clip in clips)
        {
            if (s.Sounds.Exists(e => e.clip == clip)) continue;
            s.Sounds.Add(new SoundSettings.Entry { clip = clip });
            changed = true;
        }
        if (!changed) return;
        s.Sounds.Sort((a, b) => string.Compare(a.clip.name, b.clip.name, StringComparison.OrdinalIgnoreCase));
        UnityEditor.EditorUtility.SetDirty(s);
    }

    public override void OnInspectorGUI()
    {
        var s = (SoundSettings)target;
        serializedObject.Update();

        UnityEditor.EditorGUILayout.HelpBox(
            "One row per sound file in Assets/Audio/Resources (new files appear here by themselves).\n" +
            "Volume multiplies the volume the playing script uses (1 = unchanged). Pitch 1 = unchanged. " +
            "Volume above 1 makes the sound louder than the file (up to 4×), but only where the playing script can boost it " +
            "(CultistSounds); sounds played by AudioManager stop at 1.\n" +
            "Random Pitch overrides the script's own random pitch when ticked.\n" +
            "▶ plays the file with these settings. 'avg / peak' is the file's own loudness: files around avg −22 dB match each other.",
            UnityEditor.MessageType.Info);
        if (audioManagerUsesSettings == false)
            UnityEditor.EditorGUILayout.HelpBox(
                "AudioManager does not read these settings yet, so sounds played through it (footsteps, stones, pills, doors, music, ambience…) " +
                "ignore them for now. Sounds played by WolfChase and MadnessAudio already use them. See 'Requests' in the Claude log.",
                UnityEditor.MessageType.Warning);

        UnityEditor.EditorGUILayout.BeginHorizontal();
        filter = UnityEditor.EditorGUILayout.TextField("Search", filter);
        if (GUILayout.Button("Measure loudness", GUILayout.Width(130))) MeasureAll(s);
        if (GUILayout.Button("■ Stop", GUILayout.Width(60))) StopPreview();
        UnityEditor.EditorGUILayout.EndHorizontal();
        UnityEditor.EditorGUILayout.Space(4);

        var list = serializedObject.FindProperty("sounds");
        for (int i = 0; i < list.arraySize; i++)
        {
            var e = list.GetArrayElementAtIndex(i);
            var clip = e.FindPropertyRelative("clip").objectReferenceValue as AudioClip;
            if (clip == null) continue;
            if (!string.IsNullOrEmpty(filter) && clip.name.IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0) continue;

            UnityEditor.EditorGUILayout.BeginVertical(UnityEditor.EditorStyles.helpBox);
            UnityEditor.EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("▶", GUILayout.Width(26))) Preview(clip, s.Sounds[i]);
            UnityEditor.EditorGUILayout.LabelField(clip.name + "   (" + clip.length.ToString("0.0") + " s)", UnityEditor.EditorStyles.boldLabel);
            loudness.TryGetValue(clip, out var l);
            GUILayout.Label(l ?? "", UnityEditor.EditorStyles.miniLabel, GUILayout.Width(150));
            if (GUILayout.Button("Reset", UnityEditor.EditorStyles.miniButton, GUILayout.Width(44)))
            {
                e.FindPropertyRelative("volume").floatValue = 1f;
                e.FindPropertyRelative("pitch").floatValue = 1f;
                e.FindPropertyRelative("overrideRandomPitch").boolValue = false;
                e.FindPropertyRelative("randomPitch").floatValue = 0.05f;
            }
            UnityEditor.EditorGUILayout.EndHorizontal();
            UnityEditor.EditorGUILayout.PropertyField(e.FindPropertyRelative("volume"));
            UnityEditor.EditorGUILayout.PropertyField(e.FindPropertyRelative("pitch"));
            UnityEditor.EditorGUILayout.BeginHorizontal();
            var ov = e.FindPropertyRelative("overrideRandomPitch");
            ov.boolValue = UnityEditor.EditorGUILayout.ToggleLeft("Own random pitch", ov.boolValue, GUILayout.Width(140));
            using (new UnityEditor.EditorGUI.DisabledScope(!ov.boolValue))
                UnityEditor.EditorGUILayout.PropertyField(e.FindPropertyRelative("randomPitch"), GUIContent.none);
            UnityEditor.EditorGUILayout.EndHorizontal();
            UnityEditor.EditorGUILayout.EndVertical();
        }

        serializedObject.ApplyModifiedProperties();
    }

    static void MeasureAll(SoundSettings s)
    {
        foreach (var e in s.Sounds)
        {
            if (e?.clip == null) continue;
            var data = new float[e.clip.samples * e.clip.channels];
            if (!e.clip.GetData(data, 0)) { loudness[e.clip] = "can't read"; continue; }
            double sum = 0; float peak = 0f;
            foreach (float v in data) { sum += v * v; float a = Mathf.Abs(v); if (a > peak) peak = a; }
            float rms = (float)Math.Sqrt(sum / Math.Max(1, data.Length));
            loudness[e.clip] = "avg " + Db(rms) + " / peak " + Db(peak) + " dB";
        }
    }

    static string Db(float v) => (20f * Mathf.Log10(Mathf.Max(v, 1e-6f))).ToString("0");

    static void Preview(AudioClip clip, SoundSettings.Entry e)
    {
        if (previewSource == null)
        {
            previewObject = UnityEditor.EditorUtility.CreateGameObjectWithHideFlags("SoundSettingsPreview", HideFlags.HideAndDontSave, typeof(AudioSource));
            previewSource = previewObject.GetComponent<AudioSource>();
            previewSource.playOnAwake = false;
            previewSource.spatialBlend = 0f;
        }
        previewSource.Stop();
        previewSource.clip = clip;
        float variation = e.overrideRandomPitch ? e.randomPitch : 0f;
        previewSource.pitch = e.pitch * (1f + UnityEngine.Random.Range(-variation, variation));
        previewSource.volume = Mathf.Min(1f, e.volume);
        var gain = previewObject.GetComponent<AudioGain>();
        if (gain == null) gain = previewObject.AddComponent<AudioGain>();
        gain.gain = Mathf.Max(1f, e.volume);
        previewSource.Play();
    }

    static void StopPreview()
    {
        if (previewSource != null) previewSource.Stop();
    }
}
#endif
