using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Pause menu's Inventory page: shows the drawn icon (ItemData.MenuIcon) of every item the player carries.
/// Put on an empty RectTransform under the book's "Inventory" heading (a Horizontal Layout Group lines the icons up).
/// Rebuilds whenever it is shown and whenever the inventory changes. Items with the same icon (Key 1, Key 2…) show once.
/// </summary>
public class PauseInventoryIcons : MonoBehaviour
{
    [Tooltip("Leave empty to use the first PlayerInventory in the scene.")]
    [SerializeField] PlayerInventory inventory;

    [Tooltip("Size of one icon (reference resolution 1920×1080). The FINAL_UI inventory_* drawings are 141×134.")]
    [SerializeField] Vector2 iconSize = new Vector2(141f, 134f);

    [Tooltip("Tint for the icons. White = the drawing's own colours (black ink).")]
    [SerializeField] Color iconColor = Color.white;

    [Tooltip("Off = items without a menu icon or HUD icon are skipped.")]
    [SerializeField] bool showItemsWithoutIcon = false;

    readonly List<GameObject> spawned = new List<GameObject>();

    void OnEnable()
    {
        if (inventory == null) inventory = FindFirstObjectByType<PlayerInventory>();
        if (inventory != null) inventory.OnChanged += Rebuild;
        Rebuild();
    }

    void OnDisable()
    {
        if (inventory != null) inventory.OnChanged -= Rebuild;
    }

    /// <summary>Clears the icons and draws one for each carried item.</summary>
    public void Rebuild()
    {
        // Example icons left in the prefab for layout editing are removed too.
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            GameObject child = transform.GetChild(i).gameObject;
            child.SetActive(false);
            if (Application.isPlaying) Destroy(child);
            else DestroyImmediate(child);
        }
        spawned.Clear();
        if (inventory == null) return;

        var shown = new HashSet<Sprite>();
        foreach (PlayerInventory.Slot slot in inventory.Slots)
        {
            if (slot.item == null || slot.count <= 0) continue;
            Sprite sprite = slot.item.MenuIcon;
            if (sprite == null && !showItemsWithoutIcon) continue;
            if (sprite != null && !shown.Add(sprite)) continue; // e.g. several keys: one key drawing

            var go = new GameObject("Icon_" + slot.item.name, typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            go.transform.SetParent(transform, false);
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.color = iconColor;
            image.preserveAspect = true;
            image.raycastTarget = false;
            var layout = go.GetComponent<LayoutElement>();
            layout.preferredWidth = iconSize.x;
            layout.preferredHeight = iconSize.y;
            ((RectTransform)go.transform).sizeDelta = iconSize;
            spawned.Add(go);
        }
    }
}
