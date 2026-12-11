using UnityEngine;

/// <summary>
/// Sounds of a cultist (on Enemy_Cultist.prefab next to CultistAI): odd mouth sounds now and then,
/// footsteps while it moves (walk / chase) and a sound when it attacks. All 3D at the cultist.
/// Footsteps follow the Walk animation (one step each time a foot touches the ground), so they match
/// walking and the faster chase. The sounds use Assets/Audio/Resources/SoundSettings, including volumes above 1.
/// GDD: SFX_Enemy, SFX_WalkEnemy, SFX_RunEnemy, SFX_EnemyAttack.
/// </summary>
[RequireComponent(typeof(CultistAI))]
public class CultistSounds : MonoBehaviour
{
    [Header("Sounds (names in Assets/Audio/Resources, empty = none)")]
    [Tooltip("Gurgling and other mouth sounds (SFX_Enemy picks one of SFX_Enemy1…3). Louder: raise their Volume in SoundSettings (up to 4).")]
    [SerializeField] string mouthSound = "SFX_Enemy";
    [Tooltip("Seconds from one mouth sound to the next (random between). The files are 7–11 s long.")]
    [SerializeField] Vector2 mouthEvery = new Vector2(12f, 22f);
    [SerializeField, Range(0f, 1f)] float mouthVolume = 1f;
    [SerializeField] string walkSound = "SFX_WalkEnemy";
    [SerializeField] string chaseSound = "SFX_RunEnemy";
    [SerializeField, Range(0f, 1f)] float stepVolume = 0.8f;
    [SerializeField] string attackSound = "SFX_EnemyAttack";
    [SerializeField, Range(0f, 1f)] float attackVolume = 1f;

    [Header("Footsteps")]
    [Tooltip("Animator state of the walk cycle (CultistAI walks and chases with it).")]
    [SerializeField] string walkState = "Walk";
    [Tooltip("Points of the walk cycle (0–1) where a foot touches the ground; one step sound each. The cultist's walk: left 0.28, right 0.73.")]
    [SerializeField] float[] stepPhases = { 0.28f, 0.73f };
    [Tooltip("Used only when the walk animation isn't running (no Animator, or it is paused off screen): seconds between steps while walking.")]
    [SerializeField, Min(0.1f)] float walkEvery = 0.72f;
    [Tooltip("Same while chasing (the walk animation runs twice as fast then).")]
    [SerializeField, Min(0.1f)] float chaseEvery = 0.36f;

    [Header("Range")]
    [Tooltip("No sounds are started when the camera is farther than this.")]
    [SerializeField, Min(1f)] float hearDistance = 30f;
    [Tooltip("The sounds fade out with distance and are silent from here on (m).")]
    [SerializeField, Min(1f)] float maxDistance = 25f;
    [Tooltip("Slower than this (m/s) counts as standing still.")]
    [SerializeField, Min(0f)] float moveThreshold = 0.2f;
    [Tooltip("Random pitch change on each sound (± this much). SoundSettings 'Own random pitch' wins.")]
    [SerializeField, Range(0f, 0.3f)] float randomPitch = 0.05f;

    CultistAI ai;
    Animator animator;
    int walkHash;
    float lastCycle = -1f;
    Vector3 lastPosition;
    float mouthTimer;
    float stepTimer;
    CultistAI.State lastState;

    void Awake()
    {
        ai = GetComponent<CultistAI>();
        animator = GetComponentInChildren<Animator>();
        walkHash = Animator.StringToHash(walkState);
        mouthTimer = Random.Range(2f, mouthEvery.y);
    }

    void OnEnable()
    {
        lastPosition = transform.position;
        lastState = ai != null ? ai.CurrentState : CultistAI.State.Patrol;
        stepTimer = 0f;
        lastCycle = -1f;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f || ai == null || !ai.isActiveAndEnabled) return;

        Vector3 position = transform.position;
        Vector3 moved = position - lastPosition;
        moved.y = 0f;
        lastPosition = position;
        bool moving = moved.magnitude / dt > moveThreshold;

        CultistAI.State state = ai.CurrentState;
        bool entered = state != lastState;
        lastState = state;
        if (state == CultistAI.State.Gone) return;

        var cam = Camera.main;
        bool inRange = cam == null || (cam.transform.position - position).sqrMagnitude <= hearDistance * hearDistance;

        if (entered && state == CultistAI.State.Attack && inRange) PlayAt(attackSound, position, attackVolume);

        mouthTimer -= dt;
        if (mouthTimer <= 0f)
        {
            mouthTimer = Random.Range(Mathf.Min(mouthEvery.x, mouthEvery.y), Mathf.Max(mouthEvery.x, mouthEvery.y));
            if (inRange) PlayAt(mouthSound, position + Vector3.up * 1.6f, mouthVolume);
        }

        bool chasing = state == CultistAI.State.Chase;
        bool step;
        if (WalkCycle(out bool animStep))
        {
            step = moving && animStep;
            stepTimer = 0f;
        }
        else
        {
            stepTimer -= dt;
            step = moving && stepTimer <= 0f;
            if (step) stepTimer = chasing ? chaseEvery : walkEvery;
            else if (!moving && stepTimer < 0f) stepTimer = 0f;
        }
        if (step && inRange) PlayAt(chasing ? chaseSound : walkSound, position, stepVolume);
    }

    /// <summary>True while the walk animation is running; step = a foot touched the ground since last frame.</summary>
    bool WalkCycle(out bool step)
    {
        step = false;
        if (animator == null || !animator.isActiveAndEnabled || stepPhases == null || stepPhases.Length == 0) { lastCycle = -1f; return false; }
        var info = animator.GetCurrentAnimatorStateInfo(0);
        if (info.shortNameHash != walkHash) { lastCycle = -1f; return false; }

        float now = info.normalizedTime;
        if (lastCycle < 0f || now < lastCycle) { lastCycle = now; return true; } // just started (or restarted)
        if (now == lastCycle) return false;                                      // not animating (e.g. culled off screen)

        foreach (float phase in stepPhases)
        {
            float next = Mathf.Floor(lastCycle - phase) + 1f + phase; // first contact point after last frame
            if (next <= now) { step = true; break; }
        }
        lastCycle = now;
        return true;
    }

    /// <summary>Plays a sound once in 3D at a point. SoundSettings volume above 1 makes it louder than the file.</summary>
    void PlayAt(string sound, Vector3 position, float volume)
    {
        if (string.IsNullOrEmpty(sound)) return;
        var clip = ClipLookup.Get(sound);
        if (clip == null) return;

        float settingsVolume = SoundSettings.Volume(clip);
        var go = new GameObject("SFX_" + clip.name);
        go.transform.position = position;
        var source = go.AddComponent<AudioSource>();
        source.clip = clip;
        source.playOnAwake = false;
        source.spatialBlend = 1f;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.minDistance = 1f;
        source.maxDistance = maxDistance;
        float variation = SoundSettings.RandomPitch(clip, randomPitch);
        source.pitch = SoundSettings.Pitch(clip) * (1f + Random.Range(-variation, variation));
        source.volume = GameSettings.EffectiveSfxVolume * volume * Mathf.Min(1f, settingsVolume);
        if (settingsVolume > 1f) go.AddComponent<AudioGain>().gain = settingsVolume;
        source.Play();
        Destroy(go, clip.length / Mathf.Max(0.01f, source.pitch) + 0.2f);
    }
}
