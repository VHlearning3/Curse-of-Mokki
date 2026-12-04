using UnityEngine;
using UnityEngine.InputSystem;

public class AudioManager2 : MonoBehaviour
{
    // ----- References -----
    [SerializeField] private AudioSource sfxSource;

    // ----- State -----
    private AudioClip[] clips;

    void Awake()
    {
        clips = Resources.LoadAll<AudioClip>("");
    }

    void Update()
    {
        if (Keyboard.current.pKey.wasPressedThisFrame)
        {
            PlaySFX("SFX_StoneThrow");
        }
    }

    public void PlaySFX(string clipName)
    {
        AudioClip clip = FindClip(clipName);

        if (clip == null)
        {
            return;
        }

        sfxSource.PlayOneShot(clip);
    }

    AudioClip FindClip(string clipName)
    {
        for (int i = 0; i < clips.Length; i++)
        {
            if (clips[i].name == clipName)
            {
                return clips[i];
            }
        }

        return null;
    }
}
