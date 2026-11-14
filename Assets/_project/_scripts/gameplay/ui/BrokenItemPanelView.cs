using System.Collections;
using UnityEngine;

/// <summary>
/// Temporary broken-weapon HUD. Root stays active; toggles the <c>content</c> child,
/// fills the nested inventory slot, then hides content after <see cref="displayDuration"/>.
/// </summary>
public sealed class BrokenItemPanelView : MonoBehaviour
{
    [SerializeField] GameObject contentRoot;
    [SerializeField] InventorySlotView slot;
    [Tooltip("Indexed by ItemRarity: Common, Uncommon, Rare, Epic, Legendary, Mythic.")]
    [SerializeField] Sprite[] rarityFrames;
    [SerializeField, Min(0.01f)] float displayDuration = 3f;

    Coroutine _hideRoutine;
    static bool s_hooked;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void HookGameEvents()
    {
        if (s_hooked)
            return;

        s_hooked = true;
        GameEvents.WeaponBroken += OnWeaponBrokenStatic;
    }

    static void OnWeaponBrokenStatic(WeaponData weapon)
    {
        BrokenItemPanelView panel = Object.FindFirstObjectByType<BrokenItemPanelView>(FindObjectsInactive.Include);
        if (panel == null)
            panel = EnsurePanelOnSceneBrokenItemUi();
        if (panel != null)
            panel.Show(weapon);
    }

    static BrokenItemPanelView EnsurePanelOnSceneBrokenItemUi()
    {
        Transform[] transforms = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < transforms.Length; i++)
        {
            Transform t = transforms[i];
            if (t == null || t.name != "ui_brokenItem")
                continue;
            if (!t.gameObject.scene.IsValid())
                continue;

            BrokenItemPanelView panel = t.GetComponent<BrokenItemPanelView>();
            if (panel == null)
                panel = t.gameObject.AddComponent<BrokenItemPanelView>();
            return panel;
        }

        return null;
    }

    void Awake()
    {
        ResolveContent();
        EnsureSlot();
        SetContentVisible(false);
    }

    void OnDisable()
    {
        StopHideRoutine();
    }

    public void Show(WeaponData weapon)
    {
        if (weapon == null)
            return;

        ResolveContent();
        EnsureSlot();

        if (slot == null)
            return;

        slot.gameObject.SetActive(true);

        ItemRarity rarity = ItemRarity.Common;
        Sprite icon = weapon.Icon;
        ItemCatalog catalog = ItemCatalog.Current;
        if (catalog != null
            && !string.IsNullOrEmpty(weapon.WeaponId)
            && catalog.TryGetById(weapon.WeaponId, out ItemData item)
            && item != null)
        {
            rarity = item.Rarity;
            if (icon == null)
                icon = item.PreviewImage;
        }

        Sprite frame = GetFrame(rarity) ?? GetFrame(ItemRarity.Common);
        slot.SetItem(frame, icon, 1);

        SetContentVisible(true);

        StopHideRoutine();
        _hideRoutine = StartCoroutine(HideAfterDelay());
    }

    IEnumerator HideAfterDelay()
    {
        yield return new WaitForSeconds(Mathf.Max(0.01f, displayDuration));
        _hideRoutine = null;
        SetContentVisible(false);
    }

    void StopHideRoutine()
    {
        if (_hideRoutine == null)
            return;

        StopCoroutine(_hideRoutine);
        _hideRoutine = null;
    }

    void SetContentVisible(bool visible)
    {
        ResolveContent();
        if (contentRoot != null && contentRoot.activeSelf != visible)
            contentRoot.SetActive(visible);
    }

    void ResolveContent()
    {
        if (contentRoot != null)
            return;

        Transform content = transform.Find("content");
        if (content != null)
            contentRoot = content.gameObject;
    }

    Sprite GetFrame(ItemRarity rarity)
    {
        int index = (int)rarity;
        if (rarityFrames == null || index < 0 || index >= rarityFrames.Length)
            return null;
        return rarityFrames[index];
    }

    void EnsureSlot()
    {
        if (slot != null)
            return;

        Transform nested = transform.Find("content/ui_inventorySlot");
        if (nested != null)
        {
            slot = nested.GetComponent<InventorySlotView>();
            if (slot == null)
                slot = nested.GetComponentInChildren<InventorySlotView>(true);
        }

        if (slot == null)
            slot = GetComponentInChildren<InventorySlotView>(true);
    }
}
