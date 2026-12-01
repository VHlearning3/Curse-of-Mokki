using UnityEngine;
using UnityEngine.InputSystem;

public class ScreenFade : MonoBehaviour
{
    // ----- References -----
    [SerializeField] private CanvasGroup group;

    // ----- Settings -----
    [SerializeField] private float fadeTime = 1f;

    // ----- State -----
    private float targetAlpha;

    void Update()
    {
        group.alpha = Mathf.MoveTowards(group.alpha, targetAlpha, Time.deltaTime / fadeTime);
        if (Keyboard.current.fKey.wasPressedThisFrame)
        {
            FadeToBlack();
        }
        if (Keyboard.current.gKey.wasPressedThisFrame)
        {
            FadeToClear();
        }
    }

    public void FadeToBlack()
    {
        targetAlpha = 1f;
    }

    public void FadeToClear()
    {
        targetAlpha = 0f;
    }
}
