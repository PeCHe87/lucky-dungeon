using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Drives <c>ui_playerInfoPanel</c>'s <c>equippedWeapon</c> HUD:
/// inventory-style weapon icon for all types; ammo icon + magazine/reserve label for ranged only.
/// Ranged label: large current magazine on the left, smaller inventory reserve on the right.
/// </summary>
public sealed class EquippedWeaponPanelView : MonoBehaviour
{
    const string WeaponSlotPath = "ui_inventorySlot";
    const string AmmoIconPath = "ammoIcon";
    const string CapacityPath = "capacity";
    const string AmmoLabelPath = "capacity/txtAmmo";
    const string LifetimePath = "lifetime";

    [SerializeField] WeaponHolder weaponHolder;
    [SerializeField] InventorySlotView weaponSlot;
    [SerializeField] Image ammoIcon;
    [SerializeField] GameObject capacityRoot;
    [SerializeField] TextMeshProUGUI ammoLabel;
    [SerializeField] GameObject lifetimeRoot;

    [Header("Ammo label sizes (TMP rich text)")]
    [SerializeField, Min(1)] int magazineFontSize = 30;
    [SerializeField, Min(1)] int reserveFontSize = 18;

    RangedWeapon _subscribedRanged;
    string _trackedAmmoItemId;

    void Awake() => ResolveReferences();

    void OnEnable()
    {
        ResolveReferences();

        if (weaponHolder != null)
            weaponHolder.EquippedWeaponChanged += OnEquippedWeaponChanged;

        GameEvents.PlayerRunInventoryChanged += OnInventoryChanged;
        GameEvents.DungeonRunStarted += OnDungeonRunStarted;

        RefreshSubscription();
        RefreshAll();
    }

    void OnDisable()
    {
        if (weaponHolder != null)
            weaponHolder.EquippedWeaponChanged -= OnEquippedWeaponChanged;

        GameEvents.PlayerRunInventoryChanged -= OnInventoryChanged;
        GameEvents.DungeonRunStarted -= OnDungeonRunStarted;
        UnsubscribeWeaponAmmo();
    }

    void Start()
    {
        ResolveReferences();

        if (weaponHolder != null)
        {
            weaponHolder.EquippedWeaponChanged -= OnEquippedWeaponChanged;
            weaponHolder.EquippedWeaponChanged += OnEquippedWeaponChanged;
        }

        RefreshSubscription();
        RefreshAll();
    }

    void OnEquippedWeaponChanged()
    {
        RefreshSubscription();
        RefreshAll();
    }

    void OnDungeonRunStarted(Dungeon _) => RefreshAll();

    void OnInventoryChanged() => RefreshAmmoPanel();

    void OnWeaponAmmoChanged() => RefreshAmmoPanel();

    void OnWeaponReloadStarted() => RefreshAmmoPanel();

    void RefreshSubscription()
    {
        RangedWeapon nextRanged = weaponHolder != null && weaponHolder.Current is RangedWeapon ranged
            ? ranged
            : null;

        if (_subscribedRanged == nextRanged)
            return;

        UnsubscribeWeaponAmmo();

        _subscribedRanged = nextRanged;
        if (_subscribedRanged != null)
        {
            _subscribedRanged.AmmoChanged += OnWeaponAmmoChanged;
            _subscribedRanged.ReloadStarted += OnWeaponReloadStarted;
        }
    }

    void UnsubscribeWeaponAmmo()
    {
        if (_subscribedRanged == null)
            return;

        _subscribedRanged.AmmoChanged -= OnWeaponAmmoChanged;
        _subscribedRanged.ReloadStarted -= OnWeaponReloadStarted;
        _subscribedRanged = null;
    }

    void RefreshAll()
    {
        ResolveReferences();
        RefreshWeaponSlot();
        RefreshAmmoPanel();
        HideLifetime();
    }

    void RefreshWeaponSlot()
    {
        if (weaponSlot == null)
            return;

        Sprite icon = null;
        if (weaponHolder?.Current is IWeaponDataSource source && source.Data != null)
            icon = source.Data.Icon;

        if (icon != null)
            weaponSlot.SetIconOnly(null, icon);
        else
            weaponSlot.SetEmpty(null);
    }

    void RefreshAmmoPanel()
    {
        ResolveReferences();

        bool isRanged = weaponHolder != null && weaponHolder.IsRangedEquipped();
        SetActive(capacityRoot, isRanged);
        SetActive(ammoIcon, isRanged);

        if (!isRanged)
        {
            _trackedAmmoItemId = null;
            return;
        }

        ItemData ammoItem = null;
        if (_subscribedRanged != null
            && _subscribedRanged.Data is AssaultWeaponData assaultData)
        {
            ammoItem = assaultData.RequiredAmmoItem;
        }

        Sprite ammoSprite = ammoItem != null ? ammoItem.PreviewImage : null;
        if (ammoItem != null && !string.IsNullOrEmpty(ammoItem.ItemId))
            _trackedAmmoItemId = ammoItem.ItemId;
        else
            _trackedAmmoItemId = null;

        if (ammoIcon != null)
        {
            ammoIcon.sprite = ammoSprite;
            ammoIcon.enabled = ammoSprite != null;
        }

        bool showLabel = _subscribedRanged != null
            && _subscribedRanged.MagazineSize > 0
            && !_subscribedRanged.IsReloading;

        if (ammoLabel == null)
            return;

        if (ammoLabel.gameObject.activeSelf != showLabel)
            ammoLabel.gameObject.SetActive(showLabel);

        if (!showLabel)
            return;

        ammoLabel.richText = true;
        int magazine = _subscribedRanged.CurrentAmmo;
        int reserve = GetInventoryAmount(_trackedAmmoItemId);
        ammoLabel.text =
            $"<size={magazineFontSize}>{magazine}</size><size={reserveFontSize}>/{reserve}</size>";
    }

    void HideLifetime()
    {
        if (lifetimeRoot != null && lifetimeRoot.activeSelf)
            lifetimeRoot.SetActive(false);
    }

    void ResolveReferences()
    {
        if (weaponHolder == null)
        {
            PlayerEntityState playerState = FindFirstObjectByType<PlayerEntityState>();
            if (playerState != null)
                weaponHolder = playerState.GetComponent<WeaponHolder>();

            if (weaponHolder == null)
                weaponHolder = FindFirstObjectByType<WeaponHolder>();
        }

        if (weaponSlot == null)
        {
            Transform slot = transform.Find(WeaponSlotPath);
            if (slot != null)
                weaponSlot = slot.GetComponent<InventorySlotView>();
        }

        if (ammoIcon == null)
        {
            Transform icon = transform.Find(AmmoIconPath);
            if (icon != null)
                ammoIcon = icon.GetComponent<Image>();
        }

        if (capacityRoot == null)
        {
            Transform capacity = transform.Find(CapacityPath);
            if (capacity != null)
                capacityRoot = capacity.gameObject;
        }

        if (ammoLabel == null)
        {
            Transform label = transform.Find(AmmoLabelPath);
            if (label != null)
                ammoLabel = label.GetComponent<TextMeshProUGUI>();
        }

        if (lifetimeRoot == null)
        {
            Transform lifetime = transform.Find(LifetimePath);
            if (lifetime != null)
                lifetimeRoot = lifetime.gameObject;
        }
    }

    static int GetInventoryAmount(string itemId)
    {
        if (string.IsNullOrEmpty(itemId))
            return 0;

        PlayerRunInventory inventory = DungeonRunHost.Instance != null
            ? DungeonRunHost.Instance.Player?.Inventory
            : null;
        return inventory != null ? inventory.GetAmount(itemId) : 0;
    }

    static void SetActive(GameObject go, bool active)
    {
        if (go != null && go.activeSelf != active)
            go.SetActive(active);
    }

    static void SetActive(Component component, bool active)
    {
        if (component != null && component.gameObject.activeSelf != active)
            component.gameObject.SetActive(active);
    }
}
