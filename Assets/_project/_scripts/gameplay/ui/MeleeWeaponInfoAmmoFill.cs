using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Drives the melee weapon info fill Image and charge count from equipped <see cref="MeleeWeapon"/>.
/// When not reloading, fill stays at 100% (unless onlyWhileReloading). While reloading,
/// snaps fill to 0 then animates 0→1, uses <see cref="reloadFillColor"/>, and hides <c>txtAmmo</c>.
/// Background (<c>bg</c>) follows the same always / only-while-reloading visibility.
/// Host must stay active (player root); do not place on the toggled <c>ui_MeleeWeaponHUD</c> root.
/// </summary>
public sealed class MeleeWeaponInfoAmmoFill : MonoBehaviour
{
    const string DefaultFillPath = "ui_MeleeWeaponHUD/panel/fill";
    const string DefaultBgPath = "ui_MeleeWeaponHUD/panel/bg";
    const string DefaultAmmoLabelPath = "ui_MeleeWeaponHUD/panel/fill/txtAmmo";
    const string DefaultAmmoLabelAltPath = "ui_MeleeWeaponHUD/panel/txtAmmo";

    [SerializeField] WeaponHolder weaponHolder;
    [SerializeField] Image fillImage;
    [SerializeField] GameObject background;
    [SerializeField] TextMeshProUGUI ammoLabel;
    [SerializeField] Color ammoFillColor = new Color(0.9f, 0.46f, 0f, 1f);
    [SerializeField] Color reloadFillColor = new Color(0.35f, 0.75f, 1f, 1f);
    [Tooltip("When enabled, fill, bg, and ammo label only appear while reloading. When disabled, always show idle ammo/fill/bg.")]
    [SerializeField] bool onlyWhileReloading;

    MeleeWeapon _subscribedWeapon;

    void Awake()
    {
        ResolveRefs();
    }

    void OnEnable()
    {
        ResolveRefs();
        if (weaponHolder != null)
            weaponHolder.EquippedWeaponChanged += OnEquippedWeaponChanged;

        RefreshSubscription();
        Refresh();
    }

    void OnDisable()
    {
        if (weaponHolder != null)
            weaponHolder.EquippedWeaponChanged -= OnEquippedWeaponChanged;

        UnsubscribeWeapon();
    }

    void Start()
    {
        RefreshSubscription();
        Refresh();
    }

    void Update()
    {
        if (fillImage == null || _subscribedWeapon == null || !_subscribedWeapon.IsReloading)
            return;

        ApplyBackgroundVisible(true);
        fillImage.enabled = true;
        fillImage.fillAmount = _subscribedWeapon.ReloadProgress;
        ApplyFillColor(reloading: true);
    }

    void OnEquippedWeaponChanged()
    {
        RefreshSubscription();
        Refresh();
    }

    void OnAmmoChanged() => Refresh();

    void OnReloadStarted()
    {
        ResolveRefs();
        ApplyBackgroundVisible(true);
        if (fillImage != null)
        {
            fillImage.enabled = true;
            fillImage.fillAmount = 0f;
            ApplyFillColor(reloading: true);
        }
        ApplyAmmoLabel(show: false, ammo: 0);
    }

    void RefreshSubscription()
    {
        ResolveRefs();

        MeleeWeapon next = weaponHolder != null && weaponHolder.Current is MeleeWeapon melee
            ? melee
            : null;

        if (_subscribedWeapon == next)
            return;

        UnsubscribeWeapon();
        _subscribedWeapon = next;
        if (_subscribedWeapon != null)
        {
            _subscribedWeapon.AmmoChanged += OnAmmoChanged;
            _subscribedWeapon.ReloadStarted += OnReloadStarted;
        }
    }

    void UnsubscribeWeapon()
    {
        if (_subscribedWeapon == null)
            return;

        _subscribedWeapon.AmmoChanged -= OnAmmoChanged;
        _subscribedWeapon.ReloadStarted -= OnReloadStarted;
        _subscribedWeapon = null;
    }

    void Refresh()
    {
        ResolveRefs();

        if (_subscribedWeapon == null || _subscribedWeapon.MagazineSize <= 0)
        {
            HideFillAndAmmo();
            return;
        }

        if (_subscribedWeapon.IsReloading)
        {
            ApplyBackgroundVisible(true);
            if (fillImage != null)
            {
                fillImage.enabled = true;
                fillImage.fillAmount = _subscribedWeapon.ReloadProgress;
                ApplyFillColor(reloading: true);
            }
            ApplyAmmoLabel(show: false, ammo: 0);
            return;
        }

        if (onlyWhileReloading)
        {
            HideFillAndAmmo();
            return;
        }

        ApplyBackgroundVisible(true);
        if (fillImage != null)
        {
            fillImage.enabled = true;
            fillImage.fillAmount = 1f;
            ApplyFillColor(reloading: false);
        }
        ApplyAmmoLabel(show: true, ammo: _subscribedWeapon.CurrentAmmo);
    }

    void HideFillAndAmmo()
    {
        ApplyBackgroundVisible(false);
        if (fillImage != null)
        {
            fillImage.enabled = false;
            fillImage.fillAmount = 0f;
            ApplyFillColor(reloading: false);
        }
        ApplyAmmoLabel(show: false, ammo: 0);
    }

    void ApplyBackgroundVisible(bool show)
    {
        if (background == null)
            return;

        if (background.activeSelf != show)
            background.SetActive(show);
    }

    void ApplyFillColor(bool reloading)
    {
        if (fillImage == null)
            return;
        fillImage.color = reloading ? reloadFillColor : ammoFillColor;
    }

    void ApplyAmmoLabel(bool show, int ammo)
    {
        if (ammoLabel == null)
            return;

        if (ammoLabel.gameObject.activeSelf != show)
            ammoLabel.gameObject.SetActive(show);

        if (show)
            ammoLabel.text = ammo.ToString();
    }

    void ResolveRefs()
    {
        if (weaponHolder == null)
            weaponHolder = GetComponent<WeaponHolder>();
        if (weaponHolder == null)
            weaponHolder = GetComponentInParent<WeaponHolder>();

        if (fillImage == null)
        {
            Transform fillTransform = transform.Find(DefaultFillPath);
            if (fillTransform != null)
                fillImage = fillTransform.GetComponent<Image>();
        }

        if (background == null)
        {
            Transform bgTransform = transform.Find(DefaultBgPath);
            if (bgTransform != null)
                background = bgTransform.gameObject;
        }

        if (ammoLabel == null)
        {
            Transform labelTransform = transform.Find(DefaultAmmoLabelPath);
            if (labelTransform == null)
                labelTransform = transform.Find(DefaultAmmoLabelAltPath);
            if (labelTransform != null)
                ammoLabel = labelTransform.GetComponent<TextMeshProUGUI>();
        }
    }
}
