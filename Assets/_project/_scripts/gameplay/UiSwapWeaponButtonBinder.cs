using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DefaultExecutionOrder(101)]
[RequireComponent(typeof(Button))]
public sealed class UiSwapWeaponButtonBinder : MonoBehaviour, IPointerDownHandler
{
    const string WeaponIconPath = "icon";
    const string AmmoPanelPath = "ammo";
    const string AmmoIconPath = "ammo/icon";
    const string AmmoLabelPath = "ammo/txtAmmo";
    const string MeleePanelPath = "melee";
    const string UsesPanelPath = "uses";
    const string UsesLabelPath = "uses/txtAmount";

    [SerializeField] WeaponHolder weaponHolder;
    [Tooltip("If unset, uses first PlayerEntityState in the scene.")]
    [SerializeField] PlayerEntityState playerEntityState;
    [SerializeField, Range(0f, 1f)] float disabledAlpha = 0.45f;
    [SerializeField, Range(0f, 1f)] float enabledAlpha = 1f;

    [Header("Equipped weapon")]
    [SerializeField] Image weaponIcon;

    [Header("Inventory ammo")]
    [SerializeField] GameObject ammoPanel;
    [SerializeField] Image ammoIcon;
    [SerializeField] TextMeshProUGUI ammoLabel;

    [Header("Magazine / uses")]
    [Tooltip("Shows magazine bullets (ranged) or charge uses (melee) for the equipped weapon.")]
    [SerializeField] GameObject usesPanel;
    [SerializeField] TextMeshProUGUI usesLabel;

    [Header("Melee durability")]
    [Tooltip("Shown only for finite-lifetime melee weapons (not fists).")]
    [SerializeField] GameObject meleePanel;
    [SerializeField] Slider meleeDurabilitySlider;

    Button _button;
    CanvasGroup _canvasGroup;
    string _trackedAmmoItemId;
    int _lastShownAmmoAmount = int.MinValue;
    RangedWeapon _subscribedRanged;
    MeleeWeapon _subscribedMelee;

    void Awake()
    {
        if (playerEntityState == null)
            playerEntityState = FindFirstObjectByType<PlayerEntityState>();

        if (weaponHolder == null && playerEntityState != null)
            weaponHolder = playerEntityState.GetComponent<WeaponHolder>();

        if (weaponHolder == null)
            weaponHolder = FindFirstObjectByType<WeaponHolder>();

        _button = GetComponent<Button>();
        _canvasGroup = GetComponent<CanvasGroup>();
        if (_canvasGroup == null)
            _canvasGroup = gameObject.AddComponent<CanvasGroup>();

        ResolveUiRefs();
    }

    void OnEnable()
    {
        ResolveUiRefs();

        if (weaponHolder != null)
            weaponHolder.EquippedWeaponChanged += OnEquippedWeaponChanged;

        GameEvents.PlayerRunInventoryChanged += OnInventoryChanged;
        GameEvents.LootObtained += OnLootObtained;
        GameEvents.DungeonRunStarted += OnDungeonRunStarted;
        RefreshEquippedWeaponUi();
    }

    void OnDisable()
    {
        if (weaponHolder != null)
            weaponHolder.EquippedWeaponChanged -= OnEquippedWeaponChanged;

        GameEvents.PlayerRunInventoryChanged -= OnInventoryChanged;
        GameEvents.LootObtained -= OnLootObtained;
        GameEvents.DungeonRunStarted -= OnDungeonRunStarted;
        UnsubscribeWeaponAmmo();
    }

    void LateUpdate()
    {
        RefreshBlockedVisual();
        SyncTrackedAmmoAmountIfChanged();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (IsSwapBlocked())
            return;

        if (weaponHolder != null)
            weaponHolder.SwapEquippedWeapon();
    }

    void OnEquippedWeaponChanged() => RefreshEquippedWeaponUi();

    void OnDungeonRunStarted(Dungeon _) => RefreshEquippedWeaponUi();

    void OnInventoryChanged() => RefreshAmmoPanel();

    void OnLootObtained(IReadOnlyList<(string itemId, int amount)> entries)
    {
        if (string.IsNullOrEmpty(_trackedAmmoItemId) || entries == null)
            return;

        for (int i = 0; i < entries.Count; i++)
        {
            if (entries[i].itemId == _trackedAmmoItemId)
            {
                RefreshAmmoPanel();
                return;
            }
        }
    }

    void OnWeaponAmmoChanged()
    {
        RefreshUsesPanel();
        if (_subscribedMelee != null)
            ApplyMeleeDurabilitySlider(_subscribedMelee);
    }

    void OnWeaponReloadStarted() => RefreshUsesPanel();

    void RefreshEquippedWeaponUi()
    {
        RefreshWeaponIcon();
        RefreshAmmoPanel();
        RefreshWeaponAmmoSubscription();
        RefreshMeleeDurabilityPanel();
        RefreshUsesPanel();
    }

    void SyncTrackedAmmoAmountIfChanged()
    {
        if (string.IsNullOrEmpty(_trackedAmmoItemId))
            return;

        int amount = GetInventoryAmount(_trackedAmmoItemId);
        if (amount == _lastShownAmmoAmount)
            return;

        RefreshAmmoPanel();
    }

    bool IsSwapBlocked() =>
        playerEntityState != null && playerEntityState.IsAttackInputBlocked;

    void RefreshBlockedVisual()
    {
        if (_button == null)
            return;

        bool blocked = IsSwapBlocked();
        _button.interactable = !blocked;
        if (_canvasGroup != null)
            _canvasGroup.alpha = blocked ? disabledAlpha : enabledAlpha;
    }

    void ResolveUiRefs()
    {
        if (weaponIcon == null)
        {
            Transform icon = transform.Find(WeaponIconPath);
            if (icon != null)
                weaponIcon = icon.GetComponent<Image>();
        }

        if (ammoPanel == null)
        {
            Transform panel = transform.Find(AmmoPanelPath);
            if (panel != null)
                ammoPanel = panel.gameObject;
        }

        if (ammoIcon == null)
        {
            Transform icon = transform.Find(AmmoIconPath);
            if (icon != null)
                ammoIcon = icon.GetComponent<Image>();
        }

        if (ammoLabel == null)
        {
            Transform label = transform.Find(AmmoLabelPath);
            if (label != null)
                ammoLabel = label.GetComponent<TextMeshProUGUI>();
        }

        if (usesPanel == null)
        {
            Transform panel = transform.Find(UsesPanelPath);
            if (panel != null)
                usesPanel = panel.gameObject;
        }

        if (usesLabel == null)
        {
            Transform label = transform.Find(UsesLabelPath);
            if (label != null)
                usesLabel = label.GetComponent<TextMeshProUGUI>();
        }

        if (meleePanel == null)
        {
            Transform panel = transform.Find(MeleePanelPath);
            if (panel != null)
                meleePanel = panel.gameObject;
        }

        if (meleeDurabilitySlider == null && meleePanel != null)
        {
            meleeDurabilitySlider = meleePanel.GetComponentInChildren<Slider>(true);
            if (meleeDurabilitySlider != null)
            {
                meleeDurabilitySlider.minValue = 0f;
                meleeDurabilitySlider.maxValue = 1f;
                meleeDurabilitySlider.interactable = false;
            }
        }
    }

    void RefreshWeaponIcon()
    {
        ResolveUiRefs();
        if (weaponIcon == null)
            return;

        Sprite iconSprite = null;
        if (weaponHolder?.Current is IWeaponDataSource source && source.Data != null)
            iconSprite = source.Data.Icon;

        weaponIcon.sprite = iconSprite;
        weaponIcon.enabled = iconSprite != null;
    }

    void RefreshAmmoPanel()
    {
        ResolveUiRefs();

        bool isRanged = weaponHolder != null && weaponHolder.IsRangedEquipped();
        if (ammoPanel != null && ammoPanel.activeSelf != isRanged)
            ammoPanel.SetActive(isRanged);

        if (!isRanged)
        {
            _trackedAmmoItemId = null;
            _lastShownAmmoAmount = int.MinValue;
            return;
        }

        ItemData ammoItem = null;
        if (weaponHolder.Current is RangedWeapon ranged
            && ranged.Data is AssaultWeaponData assaultData)
        {
            ammoItem = assaultData.RequiredAmmoItem;
        }

        int amount = 0;
        Sprite iconSprite = null;
        if (ammoItem != null && !string.IsNullOrEmpty(ammoItem.ItemId))
        {
            _trackedAmmoItemId = ammoItem.ItemId;
            amount = GetInventoryAmount(_trackedAmmoItemId);
            iconSprite = ammoItem.PreviewImage;
        }
        else
        {
            _trackedAmmoItemId = null;
        }

        _lastShownAmmoAmount = amount;

        if (ammoLabel != null)
            ammoLabel.text = amount.ToString();

        if (ammoIcon != null)
        {
            ammoIcon.sprite = iconSprite;
            ammoIcon.enabled = iconSprite != null;
        }
    }

    void RefreshWeaponAmmoSubscription()
    {
        RangedWeapon nextRanged = weaponHolder != null && weaponHolder.Current is RangedWeapon ranged
            ? ranged
            : null;
        MeleeWeapon nextMelee = weaponHolder != null && weaponHolder.Current is MeleeWeapon melee
            ? melee
            : null;

        if (_subscribedRanged == nextRanged && _subscribedMelee == nextMelee)
            return;

        UnsubscribeWeaponAmmo();

        _subscribedRanged = nextRanged;
        if (_subscribedRanged != null)
        {
            _subscribedRanged.AmmoChanged += OnWeaponAmmoChanged;
            _subscribedRanged.ReloadStarted += OnWeaponReloadStarted;
        }

        _subscribedMelee = nextMelee;
        if (_subscribedMelee != null)
        {
            _subscribedMelee.AmmoChanged += OnWeaponAmmoChanged;
            _subscribedMelee.ReloadStarted += OnWeaponReloadStarted;
        }
    }

    void UnsubscribeWeaponAmmo()
    {
        if (_subscribedRanged != null)
        {
            _subscribedRanged.AmmoChanged -= OnWeaponAmmoChanged;
            _subscribedRanged.ReloadStarted -= OnWeaponReloadStarted;
            _subscribedRanged = null;
        }

        if (_subscribedMelee != null)
        {
            _subscribedMelee.AmmoChanged -= OnWeaponAmmoChanged;
            _subscribedMelee.ReloadStarted -= OnWeaponReloadStarted;
            _subscribedMelee = null;
        }
    }

    void RefreshUsesPanel()
    {
        ResolveUiRefs();

        int magazineSize = 0;
        int currentAmmo = 0;
        bool reloading = false;

        if (_subscribedRanged != null)
        {
            magazineSize = _subscribedRanged.MagazineSize;
            currentAmmo = _subscribedRanged.CurrentAmmo;
            reloading = _subscribedRanged.IsReloading;
        }
        else if (_subscribedMelee != null)
        {
            magazineSize = _subscribedMelee.MagazineSize;
            currentAmmo = _subscribedMelee.CurrentAmmo;
            reloading = _subscribedMelee.IsReloading;
        }

        bool show = magazineSize > 0;
        if (usesPanel != null && usesPanel.activeSelf != show)
            usesPanel.SetActive(show);

        if (!show)
            return;

        ApplyUsesLabel(show: !reloading, ammo: currentAmmo);
    }

    void ApplyUsesLabel(bool show, int ammo)
    {
        if (usesLabel == null)
            return;

        if (usesLabel.gameObject.activeSelf != show)
            usesLabel.gameObject.SetActive(show);

        if (show)
            usesLabel.text = ammo.ToString();
    }

    void RefreshMeleeDurabilityPanel()
    {
        ResolveUiRefs();

        MeleeWeapon melee = _subscribedMelee;
        bool show = false;
        if (melee != null
            && melee.Data is MeleeWeaponData meleeData
            && meleeData.HasFiniteLifetime)
        {
            show = true;
        }

        if (meleePanel != null && meleePanel.activeSelf != show)
            meleePanel.SetActive(show);

        if (!show || melee == null)
            return;

        ApplyMeleeDurabilitySlider(melee);
    }

    void ApplyMeleeDurabilitySlider(MeleeWeapon melee)
    {
        if (meleeDurabilitySlider == null || melee == null)
            return;

        int max = melee.MaxLifetimeUsages;
        float normalized = max > 0
            ? Mathf.Clamp01((float)melee.RemainingLifetimeUsages / max)
            : 0f;
        meleeDurabilitySlider.SetValueWithoutNotify(normalized);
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
}
