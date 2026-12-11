using UnityEngine;

/// <summary>
/// Makes an AudioSource louder than its file (AudioSource.volume stops at 1). Put it on the same object as the AudioSource.
/// Gain 1 = unchanged, 2 = twice as loud (+6 dB). Peaks that would go over full scale are cut (clipped).
/// Used for sounds whose SoundSettings volume is above 1 (e.g. CultistSounds).
/// </summary>
[ExecuteAlways]
public class AudioGain : MonoBehaviour
{
    [Tooltip("1 = unchanged, 2 = twice as loud, 4 = four times as loud.")]
    [Min(0f)] public float gain = 1f;

    void OnAudioFilterRead(float[] data, int channels)
    {
        float k = gain;
        if (Mathf.Approximately(k, 1f)) return;
        for (int i = 0; i < data.Length; i++)
        {
            float v = data[i] * k;
            data[i] = v > 1f ? 1f : (v < -1f ? -1f : v);
        }
    }
}
