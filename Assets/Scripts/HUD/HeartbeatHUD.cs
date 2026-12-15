using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HUD heart (FINAL_UI/player_heart) at the left edge of the screen that beats in time with the heartbeat sound
/// (MadnessAudio): visible only while the heartbeat is heard, more opaque the louder it is, and it swells on
/// every beat of SFX_HeartBeat (Beat Times = where the beats are in the clip). Put it on HUD_Player.
/// </summary>
public class HeartbeatHUD : MonoBehaviour
{
    [Tooltip("The heart image.")]
    [SerializeField] Image heart;
    [Tooltip("Leave empty to use the first MadnessAudio in the scene (on the player).")]
    [SerializeField] MadnessAudio madnessAudio;

    [Header("Beats (seconds in SFX_HeartBeat)")]
    [Tooltip("Where each beat starts in the clip. SFX_HeartBeat (2.3 s): lub 0.19 / dub 0.46, 0.96 / 1.23, 1.73 / 2.00.")]
    [SerializeField] float[] beatTimes = { 0.19f, 0.46f, 0.96f, 1.23f, 1.73f, 2.00f };
    [Tooltip("Pulse strength of each beat, same order (lub strong, dub weaker).")]
    [SerializeField] float[] beatStrength = { 1f, 0.6f, 1f, 0.6f, 1f, 0.6f };
    [Tooltip("Seconds a pulse takes to settle.")]
    [SerializeField, Min(0.02f)] float pulseSeconds = 0.22f;
    [Tooltip("How much bigger the heart gets on a strong beat (0.25 = 25 %).")]
    [SerializeField, Range(0f, 1f)] float pulseScale = 0.25f;

    [Header("Look")]
    [Tooltip("Opacity at the quietest heartbeat and at the loudest.")]
    [SerializeField] Vector2 alphaRange = new Vector2(0.45f, 1f);
    [Tooltip("Fade in / out speed (per second).")]
    [SerializeField, Min(0.1f)] float fadeSpeed = 3f;
    [Tooltip("Tint flash on a strong beat (multiplied with the sprite). White = no flash.")]
    [SerializeField] Color beatTint = new Color(1f, 0.75f, 0.75f, 1f);

    float alpha;
    Vector3 baseScale = Vector3.one;

    void Awake()
    {
        if (heart == null) heart = GetComponentInChildren<Image>(true);
        if (heart != null) baseScale = heart.rectTransform.localScale;
        SetAlpha(0f);
    }

    void Update()
    {
        if (heart == null) return;
        if (madnessAudio == null) madnessAudio = FindFirstObjectByType<MadnessAudio>();

        bool on = madnessAudio != null && madnessAudio.HeartbeatPlaying && madnessAudio.HeartbeatVolume > 0.001f;
        float target = on ? Mathf.Lerp(alphaRange.x, alphaRange.y, Mathf.Clamp01(madnessAudio.HeartbeatVolume)) : 0f;
        alpha = Mathf.MoveTowards(alpha, target, fadeSpeed * Time.unscaledDeltaTime);

        float pulse = on ? Pulse(madnessAudio.HeartbeatClipTime) : 0f;
        heart.rectTransform.localScale = baseScale * (1f + pulseScale * pulse);
        Color tint = Color.Lerp(Color.white, beatTint, pulse);
        tint.a = alpha;
        heart.color = tint;
        heart.enabled = alpha > 0.001f;
    }

    /// <summary>0 … 1: how strongly a beat is hitting at this point of the clip.</summary>
    float Pulse(float clipTime)
    {
        float best = 0f;
        for (int i = 0; i < beatTimes.Length; i++)
        {
            float since = clipTime - beatTimes[i];
            if (since < 0f || since > pulseSeconds) continue;
            float strength = i < beatStrength.Length ? beatStrength[i] : 1f;
            float shape = since < 0.04f ? since / 0.04f : 1f - (since - 0.04f) / (pulseSeconds - 0.04f); // fast swell, slower settle
            best = Mathf.Max(best, strength * Mathf.Clamp01(shape));
        }
        return best;
    }

    void SetAlpha(float a)
    {
        alpha = a;
        if (heart == null) return;
        Color c = heart.color; c.a = a; heart.color = c;
        heart.enabled = a > 0.001f;
    }
}
