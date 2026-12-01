using UnityEngine;

public class ScreenFade : MonoBehaviour
{
    // ----- References -----
    [SerializeField] private CanvasGroup group;
    

    // ----- Settings -----
    [SerializeField] private float fadeTime = 1f;

    // ----- State -----
    private float targetAlpha;
    public bool IsBlack => group.alpha >= 1f;
    
    void Update()
    {
        group.alpha = Mathf.MoveTowards(group.alpha, targetAlpha, Time.deltaTime / fadeTime);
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
