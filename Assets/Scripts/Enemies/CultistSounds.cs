using UnityEngine;

/// <summary>
/// Sounds of a cultist (on Enemy_Cultist.prefab next to CultistAI): odd mouth sounds now and then,
/// footsteps while it moves (walk / chase) and a sound when it attacks. All 3D at the cultist.
/// GDD: SFX_Enemy, SFX_WalkEnemy, SFX_RunEnemy, SFX_EnemyAttack.
/// </summary>
[RequireComponent(typeof(CultistAI))]
public class CultistSounds : MonoBehaviour
{
    [Header("Sounds (names in Assets/Audio/Resources, empty = none)")]
    [Tooltip("Gurgling and other mouth sounds (SFX_Enemy picks one of SFX_Enemy1…3).")]
    [SerializeField] string mouthSound = "SFX_Enemy";
    [Tooltip("Seconds from one mouth sound to the next (random between). The files are 7–11 s long.")]
    [SerializeField] Vector2 mouthEvery = new Vector2(12f, 22f);
    [SerializeField, Range(0f, 1f)] float mouthVolume = 1f;
    [SerializeField] string walkSound = "SFX_WalkEnemy";
    [SerializeField] string chaseSound = "SFX_RunEnemy";
    [Tooltip("The step files hold a few steps; one is played every this many seconds while the cultist moves.")]
    [SerializeField, Min(0.1f)] float walkEvery = 1.2f;
    [SerializeField, Min(0.1f)] float chaseEvery = 1.2f;
    [SerializeField, Range(0f, 1f)] float stepVolume = 0.8f;
    [SerializeField] string attackSound = "SFX_EnemyAttack";
    [SerializeField, Range(0f, 1f)] float attackVolume = 1f;

    [Header("Range")]
    [Tooltip("No sounds are started when the camera is farther than this (AudioManager's 3D sounds fade out at 25 m).")]
    [SerializeField, Min(1f)] float hearDistance = 30f;
    [Tooltip("Slower than this (m/s) counts as standing still.")]
    [SerializeField, Min(0f)] float moveThreshold = 0.2f;

    CultistAI ai;
    Vector3 lastPosition;
    float mouthTimer;
    float stepTimer;
    CultistAI.State lastState;

    void Awake()
    {
        ai = GetComponent<CultistAI>();
        mouthTimer = Random.Range(2f, mouthEvery.y);
    }

    void OnEnable()
    {
        lastPosition = transform.position;
        lastState = ai != null ? ai.CurrentState : CultistAI.State.Patrol;
        stepTimer = 0f;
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

        if (entered && state == CultistAI.State.Attack && inRange) Play(attackSound, position, attackVolume);

        mouthTimer -= dt;
        if (mouthTimer <= 0f)
        {
            mouthTimer = Random.Range(Mathf.Min(mouthEvery.x, mouthEvery.y), Mathf.Max(mouthEvery.x, mouthEvery.y));
            if (inRange) Play(mouthSound, position + Vector3.up * 1.6f, mouthVolume);
        }

        stepTimer -= dt;
        if (moving && stepTimer <= 0f)
        {
            bool chasing = state == CultistAI.State.Chase;
            stepTimer = chasing ? chaseEvery : walkEvery;
            if (inRange) Play(chasing ? chaseSound : walkSound, position, stepVolume);
        }
        else if (!moving && stepTimer < 0f)
        {
            stepTimer = 0f;
        }
    }

    static void Play(string sound, Vector3 position, float volume)
    {
        if (string.IsNullOrEmpty(sound)) return;
        var audio = AudioManager.Instance;
        if (audio != null) audio.PlaySFXAt(sound, position, volume);
    }
}
