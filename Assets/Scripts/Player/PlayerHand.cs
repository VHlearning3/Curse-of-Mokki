using UnityEngine;

/// <summary>
/// The first-person hand (Hand.fbx + Hand.controller). Put it on the Hand object, the one with the Animator, so the
/// animations' events can call it. Other scripts ask the hand to play an action (PlayThrow, PlayPills); the throw
/// animation calls ReleaseStone() at the moment the stone leaves the hand, and the stone is thrown then.
/// Animator parameters: HasLantern (bool), TakePills (trigger), ThrowStone (trigger).
/// </summary>
[RequireComponent(typeof(Animator))]
public class PlayerHand : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Leave empty to use the Animator on this object.")]
    [SerializeField] Animator animator;
    [Tooltip("Leave empty to use the PlayerInventory in a parent (the player).")]
    [SerializeField] PlayerInventory inventory;
    [Tooltip("The lantern item (ITEM_Lantern). HasLantern is on while the player carries it.")]
    [SerializeField] ItemData lanternItem;
    [Tooltip("Throws the stone when the throw animation reaches its event. Leave empty to use the StoneThrower in a parent.")]
    [SerializeField] StoneThrower stoneThrower;

    [Header("Animator names")]
    [SerializeField] string hasLanternBool = "HasLantern";
    [SerializeField] string takePillsTrigger = "TakePills";
    [SerializeField] string throwStoneTrigger = "ThrowStone";
    [Tooltip("Animator state of the take-pills animation (for timing the pill sound).")]
    [SerializeField] string pillsState = "Player_Pills";
    [Tooltip("States where the hand is free. A new action only starts from these (no queued double throws).")]
    [SerializeField] string[] freeStates = { "EmptyHand", "Lantern" };
    [Tooltip("State the hand goes back to after a respawn.")]
    [SerializeField] string respawnState = "EmptyHand";

    [Header("Debug (live)")]
    [SerializeField] bool hasLantern;
    [SerializeField] bool canAct;

    // A trigger set this frame only changes the state on the Animator's next update: block new actions until then.
    const float StartLockSeconds = 0.2f;
    float lockedUntil;

    /// <summary>True when the hand is free to start a throw or take pills.</summary>
    public bool CanAct
    {
        get
        {
            if (animator == null || !animator.isActiveAndEnabled) return true; // no animation: act at once
            if (Time.time < lockedUntil || animator.IsInTransition(0)) return false;
            AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
            foreach (string s in freeStates)
                if (state.IsName(s)) return true;
            return false;
        }
    }

    void Awake()
    {
        if (animator == null) animator = GetComponent<Animator>();
        if (inventory == null) inventory = GetComponentInParent<PlayerInventory>();
        if (stoneThrower == null) stoneThrower = GetComponentInParent<StoneThrower>();
    }

    void OnEnable() => SavePointSystem.OnRespawned += HandleRespawned;
    void OnDisable() => SavePointSystem.OnRespawned -= HandleRespawned;

    void Update()
    {
        hasLantern = lanternItem != null && inventory != null && inventory.Has(lanternItem);
        if (animator != null && animator.isActiveAndEnabled) animator.SetBool(hasLanternBool, hasLantern);
        canAct = CanAct;
    }

    /// <summary>Starts the throw animation. The stone flies when the animation calls ReleaseStone().</summary>
    public void PlayThrow() => Play(throwStoneTrigger);

    /// <summary>Seconds the take-pills animation has played, or -1 when it isn't playing (e.g. still putting the lantern away).</summary>
    public float PillsSeconds
    {
        get
        {
            if (animator == null || !animator.isActiveAndEnabled) return -1f;
            AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
            if (!state.IsName(pillsState)) return -1f;
            return state.normalizedTime * state.length;
        }
    }

    /// <summary>True when the hand has an active Animator (the pill sound waits for the animation).</summary>
    public bool IsAnimated => animator != null && animator.isActiveAndEnabled;

    /// <summary>Starts the take-pills animation.</summary>
    public void PlayPills() => Play(takePillsTrigger);

    /// <summary>Called by the animation event in Anim_Player_Throw (the moment the stone leaves the hand).</summary>
    public void ReleaseStone()
    {
        if (stoneThrower != null) stoneThrower.ReleaseStone();
    }

    void Play(string trigger)
    {
        if (animator == null || !animator.isActiveAndEnabled) return;
        animator.SetTrigger(trigger);
        lockedUntil = Time.time + StartLockSeconds;
    }

    void HandleRespawned(SavePoint point)
    {
        if (animator == null || !animator.isActiveAndEnabled) return;
        animator.ResetTrigger(throwStoneTrigger);
        animator.ResetTrigger(takePillsTrigger);
        animator.Play(respawnState, 0, 0f);
        lockedUntil = 0f;
    }
}
