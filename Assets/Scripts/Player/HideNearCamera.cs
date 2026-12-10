using UnityEngine;

/// <summary>
/// Keeps this object's renderers hidden while it is very close to the player's camera, so a thrown stone does not
/// flash big in the player's face on its first frames. It shows the object once it is Show Distance away from the
/// camera, or after Max Hidden Seconds at the latest (e.g. a stone thrown straight at a wall). Then it switches
/// itself off. Put it on the thrown stone prefab (Stone_Thrown).
/// </summary>
public class HideNearCamera : MonoBehaviour
{
    [Tooltip("Shown once it is at least this far from the camera (m).")]
    [SerializeField, Min(0f)] float showDistance = 2f;
    [Tooltip("Shown after this many seconds even if it is still close.")]
    [SerializeField, Min(0f)] float maxHiddenSeconds = 0.25f;
    [Tooltip("Leave empty to use the main camera.")]
    [SerializeField] Transform viewCamera;

    Renderer[] renderers;
    float hiddenTime;

    void Awake()
    {
        renderers = GetComponentsInChildren<Renderer>();
        if (viewCamera == null && Camera.main != null) viewCamera = Camera.main.transform;
        if (viewCamera == null || TooFar()) { enabled = false; return; } // nothing to hide from
        SetShown(false);
    }

    void LateUpdate()
    {
        hiddenTime += Time.deltaTime;
        if (viewCamera == null || hiddenTime >= maxHiddenSeconds || TooFar())
        {
            SetShown(true);
            enabled = false;
        }
    }

    void OnDisable()
    {
        if (renderers != null) SetShown(true); // never leave it invisible
    }

    bool TooFar() => (transform.position - viewCamera.position).sqrMagnitude >= showDistance * showDistance;

    void SetShown(bool shown)
    {
        foreach (Renderer r in renderers)
            if (r != null) r.enabled = shown;
    }
}
