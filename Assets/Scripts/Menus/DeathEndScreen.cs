using System.Collections;
using UnityEngine;

/// <summary>
/// Death / end screen: Continue, Quit. Death opens on PlayerMadness.OnDied; the end via ShowEnd().
/// Death Continue = respawn at the last SavePoint (SavePointSystem), or restart the scene if there is none.
/// Restyle it in the Menu_DeathEndScreen prefab.
/// </summary>
public class DeathEndScreen : MonoBehaviour
{
    [Header("Parts (set in the prefab)")]
    [Tooltip("Everything visible. Hidden until death or the end.")]
    [SerializeField] GameObject content;
    [Tooltip("The title + buttons. Hidden while the credits are shown.")]
    [SerializeField] GameObject mainPanel;
    [SerializeField] TMPro.TextMeshProUGUI titleText;
    [SerializeField] UnityEngine.UI.Button continueButton;
    [SerializeField] UnityEngine.UI.Button quitButton;
    [SerializeField] CreditsMenu credits;

    [Header("Death / end only")]
    [Tooltip("Shown only on the death screen, hidden on the end screen (e.g. the \"You Died\" art and the red overlay).")]
    [SerializeField] GameObject[] deathOnly;
    [Tooltip("Shown only on the end screen (e.g. the Title text that says The End).")]
    [SerializeField] GameObject[] endOnly;

    [Header("Texts")]
    [SerializeField] string deathTitle = "You died";
    [SerializeField] string endTitle = "The End";

    [Header("Death")]
    [Tooltip("Leave empty to use the first PlayerMadness in the scene.")]
    [SerializeField] PlayerMadness madness;
    [Tooltip("Open automatically when the player dies.")]
    [SerializeField] bool showOnDeath = true;
    [Tooltip("Seconds between the death and the screen (lets the death effect play).")]
    [SerializeField, Min(0f)] float deathDelay = 1.5f;
    [Tooltip("Optional full-screen red image (alpha 0, not a raycast target) that flashes when the player is killed by a hit (PlayerMadness.KillByHit, e.g. the cultist), until the screen opens. That death also uses its own delay instead of Death Delay.")]
    [SerializeField] UnityEngine.UI.Graphic hitFlash;
    [Tooltip("Flash alpha at the moment of the hit.")]
    [SerializeField, Range(0f, 1f)] float hitFlashPeak = 0.6f;
    [Tooltip("Alpha the flash fades to and stays at until the screen opens.")]
    [SerializeField, Range(0f, 1f)] float hitFlashHold = 0.3f;
    [Tooltip("Seconds of the fade from Peak to Hold.")]
    [SerializeField, Min(0.01f)] float hitFlashFade = 0.35f;

    [Header("Quit to main menu")]
    [Tooltip("Off = restarts this scene with its main menu open (testing). On = loads the scene below.")]
    [SerializeField] bool loadSceneOnQuit = false;
    [SerializeField] string mainMenuSceneName = "";

    public enum Mode { Hidden, Death, End }

    /// <summary>True while the death or end screen is shown.</summary>
    public static bool IsOpen { get; private set; }

    public Mode CurrentMode { get; private set; } = Mode.Hidden;

    Coroutine pendingShow;
    Coroutine flashing;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { IsOpen = false; }

    void Awake()
    {
        MenuUtility.EnsureEventSystem();
        if (madness == null) madness = FindFirstObjectByType<PlayerMadness>();
        if (continueButton != null) continueButton.onClick.AddListener(Continue);
        if (quitButton != null) quitButton.onClick.AddListener(QuitToMainMenu);
        if (credits != null) credits.OnClosed += HandleCreditsClosed;
        if (content != null) content.SetActive(false);
    }

    void OnEnable()
    {
        if (madness != null) madness.OnDied += HandleDied;
    }

    void OnDisable()
    {
        if (madness != null) madness.OnDied -= HandleDied;
    }

    void OnDestroy()
    {
        if (CurrentMode != Mode.Hidden) { IsOpen = false; Time.timeScale = 1f; }
    }

    void HandleDied()
    {
        if (!showOnDeath) return;
        if (pendingShow != null) StopCoroutine(pendingShow);
        float delay = madness != null && madness.DeathScreenDelay >= 0f ? madness.DeathScreenDelay : deathDelay;
        if (madness != null && madness.DiedFromHit && hitFlash != null)
        {
            StopFlash();
            flashing = StartCoroutine(HitFlash());
        }
        pendingShow = StartCoroutine(ShowDeathAfterDelay(delay));
    }

    IEnumerator ShowDeathAfterDelay(float delay)
    {
        if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
        pendingShow = null;
        ShowDeath();
    }

    IEnumerator HitFlash()
    {
        for (float t = 0f; t < hitFlashFade; t += Time.unscaledDeltaTime)
        {
            SetFlashAlpha(Mathf.Lerp(hitFlashPeak, hitFlashHold, t / hitFlashFade));
            yield return null;
        }
        SetFlashAlpha(hitFlashHold);
        flashing = null;
    }

    void StopFlash()
    {
        if (flashing != null) StopCoroutine(flashing);
        flashing = null;
        SetFlashAlpha(0f);
    }

    void SetFlashAlpha(float alpha)
    {
        if (hitFlash == null) return;
        Color c = hitFlash.color;
        c.a = alpha;
        hitFlash.color = c;
    }

    /// <summary>Shows the death screen now.</summary>
    public void ShowDeath() => Show(Mode.Death, deathTitle);

    /// <summary>Shows the end screen (call at the end of the final cutscene).</summary>
    public void ShowEnd() => Show(Mode.End, endTitle);

    void Show(Mode mode, string title)
    {
        if (PauseMenu.IsPaused) FindFirstObjectByType<PauseMenu>()?.Resume();
        StopFlash();
        CurrentMode = mode;
        IsOpen = true;
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (titleText != null) titleText.text = title;
        SetAll(deathOnly, mode == Mode.Death);
        SetAll(endOnly, mode == Mode.End);
        if (content != null) content.SetActive(true);
        if (credits != null && credits.IsOpen) credits.gameObject.SetActive(false);
        if (mainPanel != null) mainPanel.SetActive(true);
        MenuUtility.Select(continueButton != null ? continueButton.gameObject : null);
    }

    public void Continue()
    {
        if (CurrentMode == Mode.Death)
        {
            Hide();
            // Save Point System: respawn at the last activated SavePoint; without one, restart the scene.
            if (SavePointSystem.HasActive && SavePointSystem.Respawn())
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
            else MenuUtility.ReloadCurrentScene(skipMainMenu: true);
        }
        else if (CurrentMode == Mode.End)
        {
            if (credits == null) { QuitToMainMenu(); return; }
            if (mainPanel != null) mainPanel.SetActive(false);
            credits.Open();
        }
    }

    public void QuitToMainMenu()
    {
        Hide();
        if (loadSceneOnQuit) MenuUtility.LoadScene(mainMenuSceneName);
        else MenuUtility.ReloadCurrentScene(skipMainMenu: false);
    }

    void HandleCreditsClosed()
    {
        if (CurrentMode == Mode.End) QuitToMainMenu();
    }

    static void SetAll(GameObject[] objects, bool active)
    {
        if (objects == null) return;
        foreach (var o in objects)
            if (o != null) o.SetActive(active);
    }

    void Hide()
    {
        StopFlash();
        CurrentMode = Mode.Hidden;
        IsOpen = false;
        if (content != null) content.SetActive(false);
        Time.timeScale = 1f;
    }
}
