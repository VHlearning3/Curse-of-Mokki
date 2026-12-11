using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The night when the player falls asleep (Cutscene_Sleep): a black screen where more and more red eyes open,
/// blink and stare, while the sleep sound plays to its very end (it may go on a little after the screen clears).
/// Call Play() (e.g. from Cutscene_Sleep > On Started). Draws its own overlay above ScreenFade, so nothing else is needed.
/// Hidden and paused while a menu is open.
/// </summary>
public class SleepNightmare : MonoBehaviour
{
    [Header("Timing (seconds)")]
    [Tooltip("How long the screen stays black with eyes (keep it the same as the Cutscene_Sleep timeline).")]
    [SerializeField, Min(0.5f)] float duration = 9f;
    [Tooltip("Black comes in over this time at the start.")]
    [SerializeField, Min(0f)] float blackFadeIn = 1f;
    [Tooltip("Black goes away over this time after Duration (the game picture comes back).")]
    [SerializeField, Min(0f)] float blackFadeOut = 1f;
    [Tooltip("When the first eyes open.")]
    [SerializeField, Min(0f)] float firstEyesAt = 1.2f;
    [Tooltip("When the most eyes are open.")]
    [SerializeField, Min(0f)] float allEyesAt = 7f;
    [Tooltip("All eyes close over this time just before Duration ends.")]
    [SerializeField, Min(0f)] float eyesCloseSeconds = 0.6f;

    [Header("Eyes")]
    [Tooltip("A pair of eyes on a transparent background (Assets/Art/Materials/Textures/SleepEyes.png).")]
    [SerializeField] Texture2D eyeTexture;
    [Tooltip("How many pairs of eyes are open at the most.")]
    [SerializeField, Min(1)] int maxEyes = 40;
    [Tooltip("Width of one pair of eyes, as a part of the screen height (smallest, biggest).")]
    [SerializeField] Vector2 eyeSize = new Vector2(0.07f, 0.24f);
    [Tooltip("Seconds one pair of eyes takes to open (fade in).")]
    [SerializeField] Vector2 openSeconds = new Vector2(0.3f, 1.2f);
    [Tooltip("Seconds between blinks of one pair.")]
    [SerializeField] Vector2 blinkEvery = new Vector2(1.2f, 4f);
    [Tooltip("How long a blink lasts.")]
    [SerializeField, Min(0.05f)] float blinkSeconds = 0.16f;
    [Tooltip("How much the eyes glow brighter and dimmer (0 = steady).")]
    [SerializeField, Range(0f, 1f)] float pulse = 0.3f;
    [Tooltip("Tilt of the eye pairs (degrees, random both ways).")]
    [SerializeField, Range(0f, 45f)] float tilt = 12f;
    [SerializeField] Color eyeColor = Color.white;

    [Header("Sound")]
    [Tooltip("Played once, to its end, when the night starts. Empty = found by the name below in Assets/Audio/Resources.")]
    [SerializeField] AudioClip sound;
    [SerializeField] string soundName = "SFX_MUSWhileSleep(9s)";
    [Tooltip("Follows the game's music volume.")]
    [SerializeField, Range(0f, 1f)] float volume = 1f;

    [Header("Screen")]
    [Tooltip("Above ScreenFade (100) so the eyes show on top of the black.")]
    [SerializeField] int sortingOrder = 120;

    [Header("Debug (live)")]
    [SerializeField] float time;
    [SerializeField] int openEyes;

    class Eye
    {
        public RawImage image;
        public float born;
        public float open;
        public float nextBlink;
        public float blinkStart = -10f;
        public float phase;
        public float speed;
        public float grow;
    }

    readonly List<Eye> eyes = new List<Eye>();
    Canvas canvas;
    Image black;
    RectTransform eyeLayer;
    AudioSource source;
    bool playing;
    bool paused;

    public bool IsPlaying => playing;

    void Awake()
    {
        if (sound == null && soundName.Length > 0) sound = ClipLookup.Get(soundName);
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = false;
        source.spatialBlend = 0f;
    }

    void OnDisable() => Stop();

    /// <summary>Starts the night: black screen, eyes and the sound.</summary>
    public void Play()
    {
        BuildOverlay();
        ClearEyes();
        time = 0f;
        playing = true;
        paused = false;
        canvas.enabled = true;
        SetBlack(0f);

        if (sound != null)
        {
            source.clip = sound;
            source.pitch = SoundSettings.Pitch(sound);
            source.volume = Volume();
            source.Play();
        }
    }

    /// <summary>Ends the night at once (the sound is stopped too).</summary>
    public void Stop()
    {
        playing = false;
        ClearEyes();
        if (canvas != null) canvas.enabled = false;
        if (source != null) source.Stop();
    }

    float Volume() => sound == null ? 0f : volume * GameSettings.EffectiveMusicVolume * SoundSettings.Volume(sound);

    void Update()
    {
        bool menu = MenuUtility.AnyMenuOpen;
        if (menu != paused)
        {
            paused = menu;
            if (canvas != null) canvas.enabled = playing && !paused;
            if (paused) source.Pause(); else source.UnPause();
        }
        if (source.isPlaying) source.volume = Volume();
        if (!playing || paused) return;

        time += Time.deltaTime;
        float end = duration + blackFadeOut;

        float blackIn = blackFadeIn > 0f ? Mathf.Clamp01(time / blackFadeIn) : 1f;
        float blackOut = time <= duration ? 1f : blackFadeOut > 0f ? 1f - Mathf.Clamp01((time - duration) / blackFadeOut) : 0f;
        SetBlack(blackIn * blackOut);

        float closeStart = duration - eyesCloseSeconds;
        float allEyes = time < closeStart ? 1f : eyesCloseSeconds > 0f ? Mathf.Clamp01((duration - time) / eyesCloseSeconds) : 0f;

        if (time >= firstEyesAt && time < closeStart)
        {
            float grow = allEyesAt > firstEyesAt ? Mathf.Clamp01((time - firstEyesAt) / (allEyesAt - firstEyesAt)) : 1f;
            int wanted = Mathf.CeilToInt(maxEyes * grow * grow);
            while (eyes.Count < wanted) eyes.Add(MakeEye());
        }

        UpdateEyes(allEyes);
        openEyes = eyes.Count;

        if (time >= end)
        {
            playing = false;
            ClearEyes();
            canvas.enabled = false;
        }
    }

    void UpdateEyes(float allEyes)
    {
        foreach (var e in eyes)
        {
            float age = time - e.born;
            float opened = e.open > 0f ? Mathf.Clamp01(age / e.open) : 1f;

            if (time >= e.nextBlink)
            {
                e.blinkStart = time;
                e.nextBlink = time + blinkSeconds + Random.Range(blinkEvery.x, blinkEvery.y);
            }
            float blink = Mathf.Clamp01((time - e.blinkStart) / blinkSeconds);
            float lid = 1f - Mathf.Sin(blink * Mathf.PI) * 0.92f; // 1 open → 0.08 shut → 1

            float glow = 1f - pulse * 0.5f * (1f + Mathf.Sin(time * e.speed + e.phase));
            var c = eyeColor;
            c.a *= opened * allEyes * glow;
            e.image.color = c;

            float scale = 1f + e.grow * age;
            e.image.rectTransform.localScale = new Vector3(scale, scale * lid * Mathf.Lerp(0.2f, 1f, opened), 1f);
        }
    }

    Eye MakeEye()
    {
        var go = new GameObject("Eyes", typeof(RectTransform), typeof(RawImage));
        var rt = (RectTransform)go.transform;
        rt.SetParent(eyeLayer, false);
        var image = go.GetComponent<RawImage>();
        image.texture = eyeTexture;
        image.raycastTarget = false;
        image.color = new Color(1f, 1f, 1f, 0f);

        Vector2 screen = new Vector2(Screen.width, Screen.height) / Mathf.Max(0.01f, canvas.scaleFactor);
        float width = screen.y * Random.Range(eyeSize.x, eyeSize.y);
        float aspect = eyeTexture != null ? (float)eyeTexture.height / eyeTexture.width : 0.55f;
        rt.sizeDelta = new Vector2(width, width * aspect);
        rt.anchoredPosition = FreeSpot(screen, width);
        rt.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-tilt, tilt));
        rt.SetAsFirstSibling(); // new (often small, far away) eyes behind the older ones

        return new Eye
        {
            image = image,
            born = time,
            open = Random.Range(openSeconds.x, openSeconds.y),
            nextBlink = time + Random.Range(blinkEvery.x, blinkEvery.y),
            phase = Random.Range(0f, Mathf.PI * 2f),
            speed = Random.Range(2f, 5f),
            grow = Random.Range(0f, 0.03f),
        };
    }

    /// <summary>A random place on screen, trying not to sit right on top of another pair.</summary>
    Vector2 FreeSpot(Vector2 screen, float width)
    {
        Vector2 best = Vector2.zero;
        float bestGap = -1f;
        for (int i = 0; i < 12; i++)
        {
            var p = new Vector2(Random.Range(-0.46f, 0.46f) * screen.x, Random.Range(-0.42f, 0.42f) * screen.y);
            float gap = float.MaxValue;
            foreach (var e in eyes)
                gap = Mathf.Min(gap, Vector2.Distance(p, e.image.rectTransform.anchoredPosition) - (width + e.image.rectTransform.sizeDelta.x) * 0.5f);
            if (gap > 0f) return p;
            if (gap > bestGap) { bestGap = gap; best = p; }
        }
        return best;
    }

    void SetBlack(float alpha)
    {
        if (black != null) black.color = new Color(0f, 0f, 0f, alpha);
    }

    void ClearEyes()
    {
        foreach (var e in eyes) if (e.image != null) Destroy(e.image.gameObject);
        eyes.Clear();
        openEyes = 0;
    }

    void BuildOverlay()
    {
        if (canvas != null) return;
        var root = new GameObject("SleepNightmareOverlay (runtime)", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        root.transform.SetParent(transform, false);
        canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;

        black = MakeChild("Black", root.transform).gameObject.AddComponent<Image>();
        black.raycastTarget = false;
        eyeLayer = MakeChild("EyeLayer", root.transform);
    }

    static RectTransform MakeChild(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        return rt;
    }
}
