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

    // ----- State -----
    private bool isPlaying;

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
                EndCutscene();
            }
            if (Keyboard.current.spaceKey.wasPressedThisFrame)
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

    void EndCutscene()
    {
        player.SetControlEnabled(true);
        cutsceneCamera.gameObject.SetActive(false);
        director.Stop();
        playerCamera.gameObject.SetActive(true);
        isPlaying = false;
    }
}