using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Playables;
using UnityEngine.Events;

public class CutscenePlayer : MonoBehaviour
{
    // ----- References -----
    [SerializeField] private PlayerMovement player;
    [SerializeField] private Camera cutsceneCamera;
    [SerializeField] private Camera playerCamera;
    [SerializeField] private PlayableDirector director;
    [SerializeField] private ScreenFade fade;
    [SerializeField] private Transform playerEndPoint;

    // ----- Settings -----
    [SerializeField] private bool playOnStart = true;

    // ----- Events -----
    [SerializeField] private UnityEvent onEnded;
    [SerializeField] private UnityEvent onStarted;

    // ----- State -----
    private bool isPlaying;
    private bool isFadingOut;

    void Start()
    {
        if (playOnStart)
        {
            StartCutscene();
        }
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

    public void StartCutscene()
    {
        player.SetControlEnabled(false);
        cutsceneCamera.gameObject.SetActive(true);
        director.Play();
        playerCamera.gameObject.SetActive(false);
        isPlaying = true;
        onStarted.Invoke();
    }

    void StartFadeOut()
    {
        isPlaying = false;
        isFadingOut = true;
        fade.FadeToBlack();
    }

    void EndCutscene()
    {
        MovePlayerToEndPoint();
        player.SetControlEnabled(true);
        cutsceneCamera.gameObject.SetActive(false);
        director.Stop();
        playerCamera.gameObject.SetActive(true);
        isFadingOut = false;
        fade.FadeToClear();
        onEnded.Invoke();
    }

    void MovePlayerToEndPoint()
    {
        if (playerEndPoint != null)
        {
            SavePointSystem.Teleport(player.transform, playerEndPoint.position, playerEndPoint.rotation);
        }
    }
}
