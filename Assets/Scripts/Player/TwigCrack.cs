using UnityEngine;

/// <summary>
/// Twigs crack under the snow now and then while the player runs in the forest (GDD SFX_TwigCrack).
/// Enemies hear it like a thrown stone (EnemyNoise). On the player next to PlayerMovement.
/// </summary>
[RequireComponent(typeof(PlayerMovement))]
public class TwigCrack : MonoBehaviour
{
    [Tooltip("Name in Assets/Audio/Resources. Empty = off.")]
    [SerializeField] string sound = "SFX_TwigCrack";
    [Tooltip("Seconds of running from one crack to the next (random between).")]
    [SerializeField] Vector2 secondsBetween = new Vector2(4f, 10f);
    [SerializeField, Range(0f, 1f)] float volume = 0.8f;
    [Tooltip("Enemies closer than this hear the crack (0 = they don't).")]
    [SerializeField, Min(0f)] float noiseRange = 10f;
    [Tooltip("On = only on snow (not on the cottage floor or in the cave).")]
    [SerializeField] bool onlyOnSnow = true;

    PlayerMovement movement;
    CharacterController controller;
    float timer;

    void Awake()
    {
        movement = GetComponent<PlayerMovement>();
        controller = GetComponent<CharacterController>();
        ResetTimer();
    }

    void Update()
    {
        if (string.IsNullOrEmpty(sound) || MenuUtility.AnyMenuOpen) return;
        if (!movement.ControlEnabled || movement.IsHidden || !movement.IsSprinting) return;

        Vector3 velocity = controller != null ? controller.velocity : Vector3.zero;
        velocity.y = 0f;
        if (velocity.magnitude < movement.WalkSpeed * 1.2f) return;
        if (onlyOnSnow && !OnSnow()) return;

        timer -= Time.deltaTime;
        if (timer > 0f) return;
        ResetTimer();

        float half = controller != null ? controller.height * 0.5f : 1f;
        Vector3 feet = transform.position + Vector3.down * half;
        AudioManager.Instance.PlaySFXAt(sound, feet, volume);
        if (noiseRange > 0f) EnemyNoise.Make(feet, noiseRange);
    }

    void ResetTimer()
    {
        timer = Random.Range(Mathf.Min(secondsBetween.x, secondsBetween.y), Mathf.Max(secondsBetween.x, secondsBetween.y));
    }

    bool OnSnow()
    {
        float half = controller != null ? controller.height * 0.5f : 1f;
        if (!Physics.Raycast(transform.position, Vector3.down, out var hit, half + 0.5f, ~0, QueryTriggerInteraction.Ignore)) return false;
        return !hit.collider.CompareTag("Floor") && !hit.collider.CompareTag("Cave");
    }
}
