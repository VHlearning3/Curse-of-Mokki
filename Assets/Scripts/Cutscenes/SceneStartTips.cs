using UnityEngine;

/// <summary>
/// Shows tips in a TipBox when the scene starts (one after another), e.g. the cave tips in Valtteri.
/// Put it next to the TipBox (HUD_Tips).
/// </summary>
public class SceneStartTips : MonoBehaviour
{
    [Tooltip("Leave empty to use the TipBox on this object.")]
    [SerializeField] TipBox tips;
    [Tooltip("Seconds after the scene starts before the first tip.")]
    [SerializeField, Min(0f)] float delay = 1.5f;
    [SerializeField, TextArea] string[] texts =
    {
        "Hide in a closet with E. Press E again to come out.",
        "Sneak with Ctrl. A thrown stone lures enemies away."
    };

    float timer;
    bool shown;

    void Start()
    {
        if (tips == null) tips = GetComponent<TipBox>();
        timer = delay;
    }

    void Update()
    {
        if (shown || tips == null || MenuUtility.AnyMenuOpen) return;
        timer -= Time.deltaTime;
        if (timer > 0f) return;
        shown = true;
        foreach (var t in texts)
            if (!string.IsNullOrWhiteSpace(t)) tips.Show(t);
    }
}
