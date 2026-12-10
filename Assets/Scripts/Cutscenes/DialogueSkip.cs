using UnityEngine;
using UnityEngine.InputSystem;

public class DialogueSkip : MonoBehaviour
{
    // ----- References -----
    [SerializeField] private DialogueManager dialogue;

    // ----- Settings -----
    [SerializeField] private float doubleClickTime = 0.4f;

    // ----- State -----
    private float lastClickTime = -10f;

    void Update()
    {
        if (!dialogue.IsPlaying)
        {
            return;
        }
        if (!Mouse.current.leftButton.wasPressedThisFrame)
        {
            return;
        }

        if (Time.unscaledTime - lastClickTime <= doubleClickTime)
        {
            dialogue.RequestSkip();
            lastClickTime = -10f;
        }
        else
        {
            lastClickTime = Time.unscaledTime;
        }
    }
}
