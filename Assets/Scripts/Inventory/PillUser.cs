using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Q takes a pill: removes one from the inventory, plays SFX_Pills and the hand's take-pills animation, and after a short
/// delay (2–3 s, the pill takes effect) recovers sanity over time (GDD).
/// </summary>
[RequireComponent(typeof(PlayerInventory))]
public class PillUser : MonoBehaviour
{
    [Tooltip("The pill item (ITEM_Pills).")]
    [SerializeField] ItemData pillItem;

    [Tooltip("Leave empty to use PlayerMadness on this object, or the first one in the scene.")]
    [SerializeField] PlayerMadness madness;

    [SerializeField] Key useKey = Key.Q;

    [Header("Effect (GDD: 30-50 sanity over 5-10 s)")]
    [Tooltip("Sanity recovered per pill, random between X and Y.")]
    [SerializeField] Vector2 recoverAmount = new Vector2(30f, 50f);
    [Tooltip("Seconds the recovery takes, random between X and Y.")]
    [SerializeField] Vector2 recoverDuration = new Vector2(5f, 10f);
    [Tooltip("Seconds between taking the pill and the effect starting, random between X and Y.")]
    [SerializeField] Vector2 effectDelay = new Vector2(2f, 3f);
    [Tooltip("Seconds before another pill can be taken (the take-pills animation is 2 s).")]
    [SerializeField, Min(0f)] float cooldown = 2.5f;

    [Header("Hand and sound")]
    [Tooltip("The first-person hand. Empty = no animation (the pill is still taken).")]
    [SerializeField] PlayerHand hand;
    [Tooltip("Sound played when a pill is taken (in Assets/Audio/Resources). Empty = no sound.")]
    [SerializeField] string sound = "SFX_Pills";
    [Tooltip("Seconds into the take-pills animation when the sound plays (0.3 = the bottle is up in front of the camera). If the hand first puts the lantern away, the sound waits for that too.")]
    [SerializeField, Min(0f)] float soundAtAnimSeconds = 0.3f;
    [Tooltip("Sound volume, random between X and Y.")]
    [SerializeField] Vector2 soundVolume = new Vector2(0.85f, 1f);
    [Tooltip("Random pitch change, e.g. 0.08 = ±8 %.")]
    [SerializeField, Range(0f, 0.3f)] float soundPitchVariation = 0.08f;

    [Header("Overdose")]
    [SerializeField] bool enableOverdose = false;
    [Tooltip("Taking this many pills within the window counts as an overdose.")]
    [SerializeField, Min(2)] int overdosePills = 3;
    [SerializeField, Min(1f)] float overdoseWindowSeconds = 20f;
    [Tooltip("Madness added on an overdose (when that pill takes effect).")]
    [SerializeField, Min(0f)] float overdoseMadness = 30f;

    /// <summary>A pill was taken (Q). Arguments: sanity amount, duration.</summary>
    public event Action<float, float> OnPillTaken;
    /// <summary>A taken pill starts working (after the delay). Arguments: sanity amount, duration.</summary>
    public event Action<float, float> OnPillEffectStarted;
    public event Action OnOverdose;

    PlayerInventory inventory;
    float nextAllowedTime;
    readonly Queue<float> recentPills = new Queue<float>();

    void Awake()
    {
        inventory = GetComponent<PlayerInventory>();
        if (madness == null) madness = GetComponent<PlayerMadness>();
        if (madness == null) madness = FindFirstObjectByType<PlayerMadness>();
        if (pillItem == null) Debug.LogWarning("[PillUser] Pill item not set.", this);
    }

    void OnEnable() => SavePointSystem.OnRespawned += HandleRespawned;
    void OnDisable() => SavePointSystem.OnRespawned -= HandleRespawned;

    void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null || useKey == Key.None || Time.deltaTime <= 0f) return; // not while paused
        if (MenuUtility.AnyMenuOpen) return;
        if (kb[useKey].wasPressedThisFrame) TryUsePill();
    }

    /// <summary>Takes one pill if the player has one. Returns true if a pill was taken (its effect starts after the delay).</summary>
    public bool TryUsePill()
    {
        if (pillItem == null || madness == null || madness.IsDead) return false;
        if (Time.time < nextAllowedTime) return false;
        if (hand != null && !hand.CanAct) return false; // busy throwing
        if (!inventory.Remove(pillItem, 1)) return false;

        nextAllowedTime = Time.time + cooldown;

        float amount = RandomIn(recoverAmount);
        float duration = RandomIn(recoverDuration);
        float delay = Mathf.Max(0f, RandomIn(effectDelay));

        if (hand != null) hand.PlayPills();
        if (!string.IsNullOrEmpty(sound)) StartCoroutine(PlaySoundWhenBottleShows());

        bool overdose = false;
        if (enableOverdose)
        {
            recentPills.Enqueue(Time.time);
            while (recentPills.Count > 0 && Time.time - recentPills.Peek() > overdoseWindowSeconds) recentPills.Dequeue();
            if (recentPills.Count >= overdosePills)
            {
                recentPills.Clear();
                overdose = true;
            }
        }

        OnPillTaken?.Invoke(amount, duration);
        StartCoroutine(TakeEffectAfter(delay, amount, duration, overdose));
        return true;
    }

    /// <summary>The pill sound plays when the bottle is up on screen (Sound At Anim Seconds into the animation), not when Q is pressed.</summary>
    IEnumerator PlaySoundWhenBottleShows()
    {
        if (hand != null && hand.IsAnimated)
        {
            float giveUp = Time.time + 2.5f; // e.g. the animation was interrupted: play anyway
            while (Time.time < giveUp && hand.PillsSeconds < soundAtAnimSeconds) yield return null;
        }
        AudioManager.Instance.PlaySFX(sound, RandomIn(soundVolume), soundPitchVariation);
    }

    IEnumerator TakeEffectAfter(float delay, float amount, float duration, bool overdose)
    {
        if (delay > 0f) yield return new WaitForSeconds(delay); // game time: waits while paused
        if (madness == null || madness.IsDead) yield break;

        madness.RecoverOverTime(amount, duration);
        OnPillEffectStarted?.Invoke(amount, duration);

        if (overdose)
        {
            madness.AddMadness(overdoseMadness);
            OnOverdose?.Invoke();
        }
    }

    void HandleRespawned(SavePoint point)
    {
        StopAllCoroutines(); // pills taken before dying don't work after the respawn
        recentPills.Clear();
        nextAllowedTime = 0f;
    }

    static float RandomIn(Vector2 range) => UnityEngine.Random.Range(Mathf.Min(range.x, range.y), Mathf.Max(range.x, range.y));
}
