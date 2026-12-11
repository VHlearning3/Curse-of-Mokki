using System.Collections;
using UnityEngine;

/// <summary>
/// The morning after the sleep cutscene: the friend is gone and the player wonders where he is.
/// Objects in Hidden Until Wake (e.g. Forest/Blood, the blood trail decals) are hidden when the scene starts,
/// so the intro cutscene doesn't show them, and appear in WakeUp().
/// WakeUp() then plays First Line, waits Pause Seconds (unscaled, not counted while a menu is open) and plays Second Line.
/// Call WakeUp() from Cutscene_Sleep's On Ended (CutscenePlayer). Put this on an object that is active at scene start.
/// Respawning at a save point doesn't hide the objects again; only reloading the scene does.
/// </summary>
public class WakeUpMoment : MonoBehaviour
{
    [Header("Hidden until the player wakes up")]
    [Tooltip("Set inactive when the scene starts, set active in WakeUp() (e.g. Forest/Blood).")]
    [SerializeField] GameObject[] hiddenUntilWake;

    [Header("Dialogue")]
    [Tooltip("First line, e.g. DLG_WakeUp_1 (\"Huh, where is my friend?\").")]
    [SerializeField] DialogueData firstLine;
    [Tooltip("Second line after the pause, e.g. DLG_WakeUp_2 (\"I must find him.\").")]
    [SerializeField] DialogueData secondLine;

    [Header("Timing")]
    [Tooltip("Seconds after WakeUp() before the first line (lets the screen fade in from black).")]
    [SerializeField, Min(0f)] float startDelay = 1f;
    [Tooltip("Seconds of silence between the first and the second line.")]
    [SerializeField, Min(0f)] float pauseSeconds = 1.5f;

    [Header("Player")]
    [Tooltip("On = the player can't move or look around until the second line has ended. Off = the player can walk while the lines play.")]
    [SerializeField] bool lockPlayer = true;
    [Tooltip("Leave empty to use the first PlayerMovement in the scene.")]
    [SerializeField] PlayerMovement player;

    [Header("Debug (live)")]
    [SerializeField] bool hasWoken;

    public bool IsPlaying => routine != null;

    Coroutine routine;
    PlayerMadness madness;
    bool lockedByThis;

    void Awake()
    {
        if (player == null) player = FindFirstObjectByType<PlayerMovement>();
        madness = player != null ? player.GetComponentInParent<PlayerMadness>() : null;
        if (madness == null) madness = FindFirstObjectByType<PlayerMadness>();
        SetHiddenObjectsActive(false);
    }

    void OnDisable()
    {
        if (routine != null)
        {
            StopCoroutine(routine);
            routine = null;
        }
        Unlock();
    }

    /// <summary>For UnityEvents (Cutscene_Sleep On Ended): shows the hidden objects and plays the two lines. Only works once.</summary>
    public void WakeUp()
    {
        if (hasWoken) return;
        hasWoken = true;
        SetHiddenObjectsActive(true);
        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(WakeUpRoutine());
    }

    /// <summary>Shows (true) or hides (false) every object in Hidden Until Wake.</summary>
    public void SetHiddenObjectsActive(bool active)
    {
        if (hiddenUntilWake == null) return;
        foreach (var go in hiddenUntilWake)
            if (go != null && go.activeSelf != active) go.SetActive(active);
    }

    IEnumerator WakeUpRoutine()
    {
        if (lockPlayer && player != null && player.ControlEnabled)
        {
            player.SetControlEnabled(false);
            lockedByThis = true;
        }

        yield return Wait(startDelay);
        if (IsDead()) { Finish(); yield break; }

        yield return PlayAndWait(firstLine);
        if (IsDead()) { Finish(); yield break; }

        yield return Wait(pauseSeconds);
        if (IsDead()) { Finish(); yield break; }

        yield return PlayAndWait(secondLine);
        Finish();
    }

    IEnumerator PlayAndWait(DialogueData data)
    {
        if (data == null) yield break;
        DialogueManager manager = DialogueManager.Instance;
        if (manager == null)
        {
            Debug.LogWarning("[WakeUpMoment] No HUD_Dialogue / DialogueManager in the scene.", this);
            yield break;
        }
        manager.Play(data);
        while (manager != null && manager.IsPlaying) yield return null;
    }

    /// <summary>Waits real seconds, not counting time while a menu (pause, death screen) is open.</summary>
    IEnumerator Wait(float seconds)
    {
        float elapsed = 0f;
        while (elapsed < seconds)
        {
            if (!MenuUtility.AnyMenuOpen) elapsed += Time.unscaledDeltaTime;
            yield return null;
        }
    }

    bool IsDead() => madness != null && madness.IsDead;

    void Finish()
    {
        Unlock();
        routine = null;
    }

    void Unlock()
    {
        if (lockedByThis && player != null) player.SetControlEnabled(true);
        lockedByThis = false;
    }

    [ContextMenu("Test: wake up now (Play Mode)")]
    void TestWakeUp()
    {
        if (!Application.isPlaying) return;
        hasWoken = false;
        WakeUp();
    }
}
