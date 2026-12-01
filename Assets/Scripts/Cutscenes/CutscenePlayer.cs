using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Playables;

public class CutscenePlayer : MonoBehaviour
{
    // ----- References -----
    [SerializeField] private PlayerMovement player;
    [SerializeField] private Camera cutsceneCamera;
    [SerializeField] private Camera playerCamera;
    [SerializeField] private PlayableDirector director;
    [SerializeField] private ScreenFade fade;

    // ----- State -----
    private bool isPlaying;
    private bool isFadingOut;

    void Start()
    {
        StartCutscene();
    }

    void Update()
    {
        if (isPlaying)
        {
            if (director.state != PlayState.Playing)
            {
                StartFadeOut();
            }
            if (Keyboard.current.spaceKey.wasPressedThisFrame)
            {
                StartFadeOut();
            }
        }
        if (isFadingOut)
        {
            if (fade.IsBlack)
            {
                EndCutscene();
            }
        }
    }

    void StartCutscene()
    {
        player.SetControlEnabled(false);
        cutsceneCamera.gameObject.SetActive(true);
        director.Play();
        playerCamera.gameObject.SetActive(false);
        isPlaying = true;
    }

    void StartFadeOut()
    {
        isPlaying = false;
        isFadingOut = true;
        fade.FadeToBlack();
    }

    void EndCutscene()
    {
        player.SetControlEnabled(true);
        cutsceneCamera.gameObject.SetActive(false);
        director.Stop();
        playerCamera.gameObject.SetActive(true);
        isFadingOut = false;
        fade.FadeToClear();
    }
}
