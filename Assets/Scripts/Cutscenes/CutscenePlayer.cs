using UnityEngine;
using UnityEngine.InputSystem;

public class CutscenePlayer : MonoBehaviour
{
    // ----- References -----
    [SerializeField] private PlayerMovement player;
    [SerializeField] private Camera cutsceneCamera;
    [SerializeField] private Camera playerCamera;

    // ----- Timing -----
    [SerializeField] private float duration = 10f;
    private float timer;
    private bool isPlaying;

    void Start()
    {
        StartCutscene();
    }

    void Update()
    {
        if (isPlaying)
        {
            timer += Time.deltaTime;
            if (timer > duration)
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
        playerCamera.gameObject.SetActive(false);
        timer = 0f;
        isPlaying = true;
    }

    void EndCutscene()
    {
        player.SetControlEnabled(true);
        cutsceneCamera.gameObject.SetActive(false);
        playerCamera.gameObject.SetActive(true);
        isPlaying = false;
    }
}