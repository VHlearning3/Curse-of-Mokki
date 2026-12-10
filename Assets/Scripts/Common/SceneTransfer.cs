using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Moves the game to another scene (MAIN SCENE's cave cutscene → Valtteri, the cave).
/// The player's inventory and madness go along; the new scene starts black and fades in with its ScreenFade.
/// When Play is pressed straight in the new scene there is nothing to carry, so its player keeps its own Start Items.
/// Call Load() from a UnityEvent (e.g. a CutscenePlayer's On Ended).
/// </summary>
public class SceneTransfer : MonoBehaviour
{
    [Tooltip("Scene to load (must be in Build Settings for the game build).")]
    [SerializeField] string sceneName = "Valtteri";

    struct Carried
    {
        public ItemData item;
        public int count;
    }

    static List<Carried> carriedItems;
    static float carriedMadness = -1f;
    static bool pending;

    /// <summary>True when this scene was entered through a SceneTransfer (not by pressing Play in it).</summary>
    public static bool ArrivedByTransfer { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        carriedItems = null;
        carriedMadness = -1f;
        pending = false;
        ArrivedByTransfer = false;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    public void Load() => Load(sceneName);

    public static void Load(string scene)
    {
        carriedItems = new List<Carried>();
        var inventory = FindFirstObjectByType<PlayerInventory>();
        if (inventory != null)
            foreach (var slot in inventory.Slots)
                if (slot.item != null && slot.count > 0) carriedItems.Add(new Carried { item = slot.item, count = slot.count });

        var madness = FindFirstObjectByType<PlayerMadness>();
        carriedMadness = madness != null ? madness.Madness : -1f;

        pending = true;
        MenuUtility.LoadScene(scene);
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!pending) return;
        pending = false;
        ArrivedByTransfer = true;

        var inventory = FindFirstObjectByType<PlayerInventory>();
        if (inventory != null && carriedItems != null)
        {
            inventory.Clear();
            foreach (var c in carriedItems) inventory.Add(c.item, c.count);
        }

        var madness = FindFirstObjectByType<PlayerMadness>();
        if (madness != null && carriedMadness >= 0f) madness.SetMadness(carriedMadness);

        // The old scene faded to black before loading: start black here too and fade in.
        var fade = FindFirstObjectByType<ScreenFade>();
        if (fade != null)
        {
            var group = fade.GetComponentInChildren<CanvasGroup>(true);
            if (group != null) group.alpha = 1f;
            fade.FadeToClear();
        }
    }
}
