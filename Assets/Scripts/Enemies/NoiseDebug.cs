using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// TEST ONLY: press N to make a noise where the camera looks (like a stone landing there),
/// until Otto's stone throwing exists. Put on the player or any object. Remove from the real game.
/// </summary>
public class NoiseDebug : MonoBehaviour
{
    [Tooltip("How far enemies hear the test noise (m).")]
    [SerializeField, Min(0f)] float range = 12f;
    [Tooltip("How far the camera ray reaches (m).")]
    [SerializeField, Min(1f)] float maxDistance = 40f;
    [Tooltip("Seconds the yellow circle stays in the Scene view.")]
    [SerializeField, Min(0f)] float drawSeconds = 2f;

    void Update()
    {
        if (MenuUtility.AnyMenuOpen) return;
        var keyboard = Keyboard.current;
        if (keyboard == null || !keyboard.nKey.wasPressedThisFrame) return;

        Camera cam = Camera.main;
        if (cam == null) return;
        Vector3 point = Physics.Raycast(cam.transform.position, cam.transform.forward, out RaycastHit hit, maxDistance, ~0, QueryTriggerInteraction.Ignore)
            ? hit.point
            : cam.transform.position + cam.transform.forward * maxDistance;

        int reacted = EnemyNoise.Make(point, range);
        Debug.Log($"[NoiseDebug] Noise at {point} (range {range} m): {reacted} enemy/enemies reacted.");
        DrawCircle(point, range, Color.yellow, drawSeconds);
    }

    static void DrawCircle(Vector3 c, float r, Color color, float seconds)
    {
        const int n = 32;
        for (int i = 0; i < n; i++)
        {
            float a0 = i * Mathf.PI * 2f / n, a1 = (i + 1) * Mathf.PI * 2f / n;
            Debug.DrawLine(c + new Vector3(Mathf.Cos(a0) * r, 0.1f, Mathf.Sin(a0) * r), c + new Vector3(Mathf.Cos(a1) * r, 0.1f, Mathf.Sin(a1) * r), color, seconds);
        }
    }
}
