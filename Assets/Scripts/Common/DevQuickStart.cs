using System.Collections;
using UnityEngine;

/// <summary>
/// DEV / TEST ONLY: start Play Mode straight at the cave start instead of the cottage.
/// On the scene object DEV_QuickStart_Cave. Untick the object (or this component) to play the game normally again;
/// delete the object to remove it for good. Does nothing in a built game (editor only).
/// On start: skips the main menu, turns off the intro trigger, moves the player to the Save Point's spawn,
/// makes that Save Point the active one (deaths respawn there) and gives the items below.
/// </summary>
public class DevQuickStart : MonoBehaviour
{
    [Tooltip("Where the player starts: this Save Point's spawn (it also becomes the active Save Point).")]
    [SerializeField] SavePoint savePoint;
    [Tooltip("Used if Save Point is empty: start at this object's position and rotation.")]
    [SerializeField] bool useThisTransformIfNoSavePoint = true;

    [Tooltip("Turned off at start so they don't fire (e.g. Trigger_Intro, the intro cutscene trigger in the cottage).")]
    [SerializeField] GameObject[] disableOnStart;
    [Tooltip("Turned on at start (e.g. CaveMap, normally turned on by the cave cutscene).")]
    [SerializeField] GameObject[] enableOnStart;

    [System.Serializable]
    public struct Gift { public ItemData item; [Min(1)] public int count; }
    [Tooltip("Items the player gets at the start (lantern, pills, stones…).")]
    [SerializeField] Gift[] giveItems;

    void Awake()
    {
#if UNITY_EDITOR
        if (!isActiveAndEnabled) return;
        MainMenu.SkipOpenOnNextStart = true;
        foreach (var go in disableOnStart) if (go != null) go.SetActive(false);
        foreach (var go in enableOnStart) if (go != null) go.SetActive(true);
#endif
    }

#if UNITY_EDITOR
    IEnumerator Start()
    {
        var player = FindFirstObjectByType<PlayerMovement>();
        if (player == null) yield break;

        Vector3 position = transform.position;
        Quaternion rotation = transform.rotation;
        if (savePoint != null) savePoint.GetSpawnPose(player.transform, out position, out rotation);
        else if (!useThisTransformIfNoSavePoint) yield break;

        SavePointSystem.Teleport(player.transform, position, rotation);
        if (savePoint != null) SavePointSystem.Activate(savePoint, true);

        var inventory = player.GetComponentInParent<PlayerInventory>() ?? FindFirstObjectByType<PlayerInventory>();
        if (inventory != null)
            foreach (var g in giveItems)
                if (g.item != null) inventory.Add(g.item, Mathf.Max(1, g.count));

        yield return null; // one more frame: other Start()s may move the player
        SavePointSystem.Teleport(player.transform, position, rotation);
        player.SetControlEnabled(true);
        Debug.Log("[DevQuickStart] Started at " + (savePoint != null ? savePoint.name : name) + ". Untick DEV_QuickStart_Cave to play from the beginning.", this);
    }
#endif
}
