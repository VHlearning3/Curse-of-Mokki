using System;
using UnityEngine;

/// <summary>
/// Wolf (GDD): chasing enemy at the end of the Forest that forces the player forward.
/// Waits at the first point of its WolfChasePath; when the player enters the start circle it runs
/// along the route. If it gets close to the player it lunges straight at them; reaching them kills
/// the player (too slow = dead). When the player reaches the end circle the wolf leaves.
/// Put on the wolf root. Add EnemyMadnessAura for the sanity losing aura.
/// End Stand Point: when the chase ends the wolf stays at that point (Idle) instead of disappearing.
/// Cave Mouth: the chase ends when the player goes into the cave, and starts again if they come back out.
/// Hidden Until Chase: the wolf is invisible and harmless while it waits, and appears (facing the player)
/// when the chase starts — for wolves that come out of the forest when the player arrives.
/// Howl Warning Distance: the wolf already howls (from where it waits) when the player gets this close to the
/// start circle, before the chase starts.
/// </summary>
public class WolfChase : MonoBehaviour, IRespawnResettable
{
    public enum State { Waiting, Chasing, Lunging, Done, Guarding }

    [Tooltip("Leave empty to find the player automatically.")]
    [SerializeField] PlayerMadness playerMadness;
    [Tooltip("The wolf's own route (object with WolfChasePath and child points).")]
    [SerializeField] WolfChasePath path;

    [Header("Chase speed")]
    [Tooltip("Running speed along the route (m/s). GDD: Chase speed. Player sprint is 6, walk 3.")]
    [SerializeField, Min(0f)] float chaseSpeed = 5f;
    [Tooltip("If the wolf is this far behind the player, it runs at Catch Up Speed instead (keeps the pressure on). 0 = off.")]
    [SerializeField, Min(0f)] float maxGapDistance = 25f;
    [SerializeField, Min(0f)] float catchUpSpeed = 8f;
    [Tooltip("Seconds after the start before the wolf starts running (time for the howl).")]
    [SerializeField, Min(0f)] float startDelay = 1.5f;
    [SerializeField, Min(1f)] float turnSpeed = 540f;
    [Tooltip("180 = the model faces -Z (like the cultist). 0 = faces +Z.")]
    [SerializeField] float modelYawOffset = 0f;

    [Header("Catching the player")]
    [Tooltip("Closer than this the wolf leaves the route and runs straight at the player (m).")]
    [SerializeField, Min(0f)] float lungeDistance = 6f;
    [Tooltip("Lunge speed (m/s).")]
    [SerializeField, Min(0f)] float lungeSpeed = 9f;
    [Tooltip("Distance at which the wolf catches the player (m).")]
    [SerializeField, Min(0.1f)] float killDistance = 1.3f;
    [Tooltip("On = the wolf always kills when it catches the player. Off = a bite adds madness (kills only in the madness danger zone).")]
    [SerializeField] bool alwaysKill = false;
    [Tooltip("Madness added by a bite that doesn't kill (Always Kill off). A bite in the madness danger zone kills.")]
    [SerializeField, Min(0f)] float biteMadness = 25f;
    [Tooltip("Seconds the wolf stays back after a bite that didn't kill, before it chases again.")]
    [SerializeField, Min(0f)] float biteCooldown = 2.5f;
    [Tooltip("On = a hidden player is safe. GDD: the wolf forces the player forward, so off by default.")]
    [SerializeField] bool hidingProtects = false;

    [Header("Appearing")]
    [Tooltip("On = the wolf is invisible and harmless (no madness aura) while it waits, and appears when the chase starts.")]
    [SerializeField] bool hiddenUntilChase = false;

    [Header("End")]
    [Tooltip("Seconds after the player reaches the end circle before the wolf disappears.")]
    [SerializeField, Min(0f)] float disappearDelay = 1f;
    [Tooltip("Optional. When the chase ends the wolf runs to this point and stays there (Idle, watching the player, " +
             "no madness aura) instead of disappearing — e.g. in front of the cave mouth. Empty = disappears.")]
    [SerializeField] Transform endStandPoint;
    [Tooltip("Hold At Stand Point (cave cutscene): a wolf farther than this from its End Stand Point is put there at once instead of running.")]
    [SerializeField, Min(0f)] float holdTeleportDistance = 25f;
    [Tooltip("Optional. The cave mouth: an object at the opening whose blue Z arrow points OUT of the cave. If set, the " +
             "chase ends only when the player goes into the cave (instead of the end circle), and guarding wolves attack " +
             "again when the player comes back out.")]
    [SerializeField] Transform caveMouth;
    [Tooltip("How far (metres) the player must be inside the mouth for the chase to end.")]
    [SerializeField, Min(0f)] float caveEnterDepth = 0.5f;
    [Tooltip("How far (metres) the player must step out of the mouth before guarding wolves attack again.")]
    [SerializeField, Min(0f)] float caveExitDistance = 1f;
    [Tooltip("Half the width of the cave opening (metres): sideways further than this counts as outside the cave.")]
    [SerializeField, Min(0.5f)] float caveHalfWidth = 6f;
    [Tooltip("Seconds before guarding wolves react when the player comes out.")]
    [SerializeField, Min(0f)] float reactDelay = 0.4f;

    [Header("Ground")]
    [SerializeField] bool snapToGround = true;
    [SerializeField] LayerMask groundLayers = ~0;
    [Tooltip("Optional. If set, the wolf only stands on these colliders (e.g. ForestGround and the cave hill), so it " +
             "can't climb trees or rocks. Empty = any collider in Ground Layers.")]
    [SerializeField] Collider[] groundColliders;

    [Header("Animation (Animator state names, optional)")]
    [SerializeField] Animator animator;
    [SerializeField] string idleState = "Idle";
    [SerializeField] string runState = "Run";
    [SerializeField] string attackState = "Attack";
    [SerializeField, Min(0f)] float crossFadeSeconds = 0.15f;

    [Header("Sounds (names in Assets/Audio/Resources, empty = none). GDD: SFX_WolfHowling, SFX_WolfChase, SFX_WolfAttack")]
    [Tooltip("Plays before / when the chase starts (SFX_WolfHowling picks one of SFX_WolfHowling1…3). Fades out when the chase ends.")]
    [SerializeField] string howlSound = "SFX_WolfHowling";
    [Tooltip("The wolf howls already when the player is this close (metres) to the start circle, before the chase. " +
             "0 = it howls only when the chase starts.")]
    [SerializeField, Min(0f)] float howlWarningDistance = 45f;
    [Tooltip("Random wait (seconds, between X and Y) before that early howl, so several wolves don't howl at the same moment.")]
    [SerializeField] Vector2 howlWarningDelay = new Vector2(0f, 1.5f);
    [Tooltip("Loops while the wolf chases (SFX_WolfChase = growling). Fades out when the chase ends.")]
    [SerializeField] string chaseSound = "SFX_WolfChase";
    [Tooltip("Short sound when the wolf catches the player (through AudioManager).")]
    [SerializeField] string attackSound = "SFX_WolfAttack";
    [SerializeField, Range(0f, 1f)] float howlVolume = 0.8f;
    [SerializeField, Range(0f, 1f)] float chaseVolume = 0.8f;
    [Tooltip("Seconds for the howl and growl to fade out when the chase ends, the player dies or respawns.")]
    [SerializeField, Min(0f)] float soundFadeOut = 1f;
    [Tooltip("0 = howl and growl sound the same everywhere (2D). 1 = they come from the wolf (3D: you hear the direction " +
             "and they get quieter further away). Useful with several wolves.")]
    [SerializeField, Range(0f, 1f)] float soundSpatialBlend = 0f;
    [Tooltip("3D sound: full volume within this distance (metres).")]
    [SerializeField, Min(0.1f)] float soundMinDistance = 6f;
    [Tooltip("3D sound: silent beyond this distance (metres).")]
    [SerializeField, Min(1f)] float soundMaxDistance = 60f;

    [Header("Debug (live values)")]
    [SerializeField] State state;
    [SerializeField] int targetPoint;
    [SerializeField] float distanceToPlayer;

    public State CurrentState => state;
    public event Action OnChaseStarted;
    public event Action OnCaughtPlayer;
    public event Action OnChaseEnded;

    PlayerMadness madness;
    PlayerMovement movement;
    Transform player;
    float timer;
    int currentAnim;
    bool chaseSoundPlayed;
    bool holding;
    bool howlStarted;
    float howlWarningTimer = -1f;
    AudioSource howlSource;
    AudioSource chaseSource;
    float howlLevel, chaseLevel;      // 0..1 fade multipliers
    bool howlFading, chaseFading;
    bool soundsPaused;
    Renderer[] renderers;
    EnemyMadnessAura aura;
    bool auraOnByDefault;

    void Awake()
    {
        SavePointSystem.Register(this);
        renderers = GetComponentsInChildren<Renderer>(true);
        aura = GetComponent<EnemyMadnessAura>();
        auraOnByDefault = aura != null && aura.AuraEnabled;
    }

    void OnDestroy() => SavePointSystem.Unregister(this);

    /// <summary>Save point respawn: back to the first route point, waiting for the player again.</summary>
    public void ResetForRespawn()
    {
        if (!gameObject.activeSelf) gameObject.SetActive(true);
        holding = false;
        state = State.Waiting;
        targetPoint = 1;
        timer = 0f;
        chaseSoundPlayed = false;
        howlStarted = false;
        howlWarningTimer = -1f;
        StopSounds(immediately: true);
        currentAnim = 0;
        if (path != null && path.Count > 0)
        {
            transform.position = path.GetPoint(0);
            if (snapToGround) SnapToGround();
            if (path.Count > 1) Face(path.GetPoint(1) - transform.position, 1000f);
        }
        PlayAnim(idleState);
        ShowModel(!hiddenUntilChase);
    }

    void Start()
    {
        madness = playerMadness != null ? playerMadness : FindFirstObjectByType<PlayerMadness>();
        if (madness != null)
        {
            player = madness.transform;
            movement = player.GetComponent<PlayerMovement>();
        }
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (path != null && path.Count > 0)
        {
            transform.position = path.GetPoint(0);
            if (snapToGround) SnapToGround();
            if (path.Count > 1) Face(path.GetPoint(1) - transform.position, 1000f);
        }
        state = State.Waiting;
        targetPoint = 1;
        PlayAnim(idleState);
        if (hiddenUntilChase) ShowModel(false);
    }

    void Update()
    {
        UpdateSounds(Time.unscaledDeltaTime);
        if (MenuUtility.AnyMenuOpen) return;
        Step(Time.deltaTime);
    }

    void Step(float dt)
    {
        if (player == null || path == null || path.Count == 0) return;
        distanceToPlayer = FlatDistance(player.position);

        switch (state)
        {
            case State.Waiting:
                if (path.IsInStart(player.position)) { BeginChase(); break; }
                if (!howlStarted && howlWarningDistance > 0f && path.DistanceToStart(player.position) <= howlWarningDistance)
                {
                    // Early howl from where the wolf waits (heard from its direction if Sound Spatial Blend > 0).
                    if (howlWarningTimer < 0f)
                        howlWarningTimer = UnityEngine.Random.Range(Mathf.Min(howlWarningDelay.x, howlWarningDelay.y), Mathf.Max(howlWarningDelay.x, howlWarningDelay.y));
                    howlWarningTimer -= dt;
                    if (howlWarningTimer <= 0f) StartHowl();
                }
                break;

            case State.Chasing:
                if (CheckEnd()) break;
                if (timer > 0f) { timer -= dt; break; }
                if (!chaseSoundPlayed) { chaseSoundPlayed = true; StartLoop(ref chaseSource, chaseSound, true, ref chaseLevel, ref chaseFading); }
                if (madness.IsDead) { state = State.Done; PlayAnim(idleState); StopSounds(false); break; }
                if (distanceToPlayer <= lungeDistance && CanTouchPlayer()) { state = State.Lunging; break; }
                float speed = (maxGapDistance > 0f && distanceToPlayer > maxGapDistance) ? catchUpSpeed : chaseSpeed;
                FollowRoute(speed, dt);
                break;

            case State.Lunging:
                if (CheckEnd()) break;
                if (madness.IsDead) { state = State.Done; PlayAnim(idleState); break; }
                if (!CanTouchPlayer() || distanceToPlayer > lungeDistance * 1.5f) { state = State.Chasing; break; }
                MoveTowards(player.position, lungeSpeed, dt);
                if (FlatDistance(player.position) <= killDistance) Catch();
                break;

            case State.Guarding:
                if (holding)
                {
                    // Stays at the cave mouth for good (cave cutscene), whatever the player does.
                    if (MoveTowards(endStandPoint.position, chaseSpeed, dt))
                    {
                        PlayAnim(idleState);
                        Vector3 look = caveMouth != null ? caveMouth.position - transform.position : -transform.forward;
                        if (look.sqrMagnitude > 0.01f) Face(look, dt);
                    }
                    break;
                }
                if (caveMouth != null && !PlayerInCave(-caveExitDistance))
                {
                    // The player came back out of the cave: chase again.
                    state = State.Chasing;
                    timer = reactDelay;
                    chaseSoundPlayed = false;
                    if (aura != null) aura.AuraEnabled = auraOnByDefault;
                    break;
                }
                if (MoveTowards(endStandPoint.position, chaseSpeed, dt))
                {
                    PlayAnim(idleState);
                    Face(player.position - transform.position, dt);
                }
                break;

            case State.Done:
                if (timer > 0f)
                {
                    timer -= dt;
                    if (timer <= 0f && !madness.IsDead) gameObject.SetActive(false);
                }
                break;
        }
    }

    /// <summary>
    /// Ends the chase for good: the wolf goes to its End Stand Point and stays there looking into the cave,
    /// even when the player leaves (call it from the cave cutscene). A save point respawn starts it over.
    /// Without an End Stand Point the wolf just disappears.
    /// </summary>
    public void HoldAtStandPoint()
    {
        if (!gameObject.activeSelf) gameObject.SetActive(true);
        StopSounds(false);
        if (endStandPoint == null)
        {
            state = State.Done;
            timer = 0.01f;
            return;
        }
        bool wasWaiting = state == State.Waiting;
        holding = true;
        state = State.Guarding;
        ShowModel(true);
        if (aura != null) aura.AuraEnabled = false;
        if (wasWaiting || FlatDistance(endStandPoint.position) > holdTeleportDistance)
        {
            // Too far to run there in a cutscene: put it there.
            transform.position = endStandPoint.position;
            if (snapToGround) SnapToGround();
        }
    }

    /// <summary>Starts the chase now (also usable from a cutscene).</summary>
    public void BeginChase()
    {
        if (state != State.Waiting) return;
        state = State.Chasing;
        timer = startDelay;
        ShowModel(true);
        if (player != null) Face(player.position - transform.position, 1000f);
        if (!howlStarted) StartHowl(); // keeps the early howl going if it already started
        OnChaseStarted?.Invoke();
    }

    void StartHowl()
    {
        howlStarted = true;
        StartLoop(ref howlSource, howlSound, false, ref howlLevel, ref howlFading);
    }

    bool CheckEnd()
    {
        bool ended = caveMouth != null ? PlayerInCave(caveEnterDepth) : path.IsInEnd(player.position);
        if (!ended) return false;
        StopSounds(false);
        if (endStandPoint != null)
        {
            // Stay at the stand point (e.g. the cave mouth), harmless.
            state = State.Guarding;
            if (aura != null) aura.AuraEnabled = false;
        }
        else
        {
            state = State.Done;
            timer = Mathf.Max(0.01f, disappearDelay);
            PlayAnim(idleState);
        }
        OnChaseEnded?.Invoke();
        return true;
    }

    /// <summary>True when the player is at least <paramref name="depth"/> metres inside the cave mouth
    /// (negative = may still be that far outside), within the opening's width and height.</summary>
    bool PlayerInCave(float depth)
    {
        Vector3 d = player.position - caveMouth.position;
        float inside = -Vector3.Dot(d, caveMouth.forward);
        float side = Mathf.Abs(Vector3.Dot(d, caveMouth.right));
        return inside > depth && side < caveHalfWidth && Mathf.Abs(d.y) < 4f;
    }

    /// <summary>Shows or hides the wolf's model; the madness aura only works while it is shown.</summary>
    void ShowModel(bool show)
    {
        if (renderers != null)
            foreach (var r in renderers) if (r != null) r.enabled = show;
        if (aura != null) aura.AuraEnabled = show && auraOnByDefault;
    }

    bool CanTouchPlayer() => !(hidingProtects && movement != null && movement.IsHidden);

    void FollowRoute(float speed, float dt)
    {
        if (targetPoint >= path.Count)
        {
            // Route ran out before the end circle: go straight for the player.
            MoveTowards(player.position, speed, dt);
            return;
        }
        if (MoveTowards(path.GetPoint(targetPoint), speed, dt)) targetPoint++;
    }

    void Catch()
    {
        PlayAnim(attackState);
        Play(attackSound);
        if (alwaysKill) madness.SetMadness(100f);
        bool killed = madness.TakeHit(biteMadness);
        OnCaughtPlayer?.Invoke();
        if (killed)
        {
            state = State.Done;
            timer = 0f;
            StopSounds(false);
            return;
        }
        // Bitten but alive: stay back for a moment, then keep chasing.
        state = State.Chasing;
        timer = biteCooldown;
    }

    /// <summary>Moves on the ground towards a point. True when it is reached.</summary>
    bool MoveTowards(Vector3 target, float speed, float dt)
    {
        Vector3 to = target - transform.position;
        to.y = 0f;
        float distance = to.magnitude;
        if (distance <= 0.3f) return true;
        Face(to, dt);
        transform.position += to / distance * Mathf.Min(speed * dt, distance);
        if (snapToGround) SnapToGround();
        PlayAnim(runState);
        return false;
    }

    void Face(Vector3 direction, float dt)
    {
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.0001f) return;
        Quaternion target = Quaternion.LookRotation(direction) * Quaternion.Euler(0f, modelYawOffset, 0f);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, target, turnSpeed * dt);
    }

    void SnapToGround()
    {
        // Looks from 2 m above the wolf down to 60 m below, so it follows slopes up and drops of any height.
        Vector3 from = transform.position + Vector3.up * 2f;
        const float length = 62f;
        float best = float.MaxValue;
        if (groundColliders != null && groundColliders.Length > 0)
        {
            var ray = new Ray(from, Vector3.down);
            foreach (var c in groundColliders)
                if (c != null && c.enabled && c.gameObject.activeInHierarchy && c.Raycast(ray, out var hit, length) && hit.distance < best)
                    best = hit.distance;
        }
        else
        {
            var hits = Physics.RaycastAll(from, Vector3.down, length, groundLayers, QueryTriggerInteraction.Ignore);
            foreach (var hit in hits)
            {
                if (hit.transform.IsChildOf(transform) || (player != null && hit.transform.IsChildOf(player))) continue;
                if (hit.distance < best) best = hit.distance;
            }
        }
        if (best < float.MaxValue) transform.position = from + Vector3.down * best;
    }

    float FlatDistance(Vector3 point)
    {
        Vector3 d = point - transform.position;
        d.y = 0f;
        return d.magnitude;
    }

    bool PlayAnim(string stateName)
    {
        if (animator == null || string.IsNullOrEmpty(stateName) || animator.runtimeAnimatorController == null) return false;
        int hash = Animator.StringToHash(stateName);
        if (!animator.HasState(0, hash)) return false;
        if (hash != currentAnim)
        {
            animator.CrossFadeInFixedTime(hash, crossFadeSeconds);
            currentAnim = hash;
        }
        return true;
    }

    // --- Long sounds (howl, growl): own AudioSources so they can loop and stop (2D or 3D, see Sound Spatial Blend) ---

    void StartLoop(ref AudioSource source, string sound, bool loop, ref float level, ref bool fading)
    {
        if (string.IsNullOrEmpty(sound)) return;
        var clip = ClipLookup.Get(sound);
        if (clip == null) return;
        if (source == null)
        {
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
        }
        source.spatialBlend = soundSpatialBlend;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.minDistance = soundMinDistance;
        source.maxDistance = Mathf.Max(soundMinDistance + 0.1f, soundMaxDistance);
        source.dopplerLevel = 0f;
        source.clip = clip;
        source.loop = loop;
        source.pitch = SoundSettings.Pitch(clip) * (1f + UnityEngine.Random.Range(-1f, 1f) * SoundSettings.RandomPitch(clip, 0f));
        level = 1f;
        fading = false;
        source.volume = 0f;
        source.Play();
        UpdateSounds(0f);
    }

    /// <summary>Fades out (or stops at once) the howl and the growl.</summary>
    void StopSounds(bool immediately)
    {
        howlFading = chaseFading = true;
        if (!immediately && soundFadeOut > 0f) return;
        howlLevel = chaseLevel = 0f;
        if (howlSource != null) howlSource.Stop();
        if (chaseSource != null) chaseSource.Stop();
    }

    void UpdateSounds(float dt)
    {
        bool menu = MenuUtility.AnyMenuOpen;
        if (menu != soundsPaused)
        {
            soundsPaused = menu;
            if (howlSource != null) { if (menu) howlSource.Pause(); else howlSource.UnPause(); }
            if (chaseSource != null) { if (menu) chaseSource.Pause(); else chaseSource.UnPause(); }
        }
        if (menu) return;
        float step = soundFadeOut > 0f ? dt / soundFadeOut : 1f;
        float sfx = GameSettings.EffectiveSfxVolume;
        Fade(howlSource, ref howlLevel, howlFading, howlVolume * sfx * FileVolume(howlSource), step);
        Fade(chaseSource, ref chaseLevel, chaseFading, chaseVolume * sfx * FileVolume(chaseSource), step);
    }

    /// <summary>Volume of the sound file from SoundSettings (Assets/Audio/Resources/SoundSettings).</summary>
    static float FileVolume(AudioSource source) => source != null ? SoundSettings.Volume(source.clip) : 1f;

    static void Fade(AudioSource source, ref float level, bool fading, float volume, float step)
    {
        if (source == null) return;
        if (fading) level = Mathf.MoveTowards(level, 0f, step);
        source.volume = level * volume;
        if (fading && level <= 0f && source.isPlaying) source.Stop();
    }

    void OnDisable() => StopSounds(immediately: true);

    static void Play(string sound)
    {
        if (string.IsNullOrEmpty(sound)) return;
        var audio = AudioManager.Instance;
        if (audio != null) audio.PlaySFX(sound);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.5f, 0f);
        Gizmos.DrawWireSphere(transform.position, lungeDistance);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, killDistance);
    }
}
