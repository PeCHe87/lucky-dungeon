using UnityEngine;

/// <summary>
/// Legacy melee magazine HUD driver. Melee weapons no longer use magazine charges;
/// this component keeps the old HUD hidden when present.
/// </summary>
public sealed class MeleeWeaponInfoAmmoFill : MonoBehaviour
{
    const string DefaultInfoObjectName = "ui_MeleeWeaponHUD";

    [SerializeField] GameObject meleeWeaponInfo;

    void Awake() => HideHud();

    void OnEnable() => HideHud();

    void Start() => HideHud();

    void HideHud()
    {
        if (meleeWeaponInfo == null)
        {
            Transform found = FindChildByName(transform, DefaultInfoObjectName);
            if (found != null)
                meleeWeaponInfo = found.gameObject;
        }

        if (meleeWeaponInfo != null && meleeWeaponInfo.activeSelf)
            meleeWeaponInfo.SetActive(false);
    }

    static Transform FindChildByName(Transform root, string childName)
    {
        if (root == null || string.IsNullOrEmpty(childName))
            return null;
        if (root.name == childName)
            return root;
        for (int i = 0; i < root.childCount; i++)
        {
            Transform found = FindChildByName(root.GetChild(i), childName);
            if (found != null)
                return found;
        }
        return null;
    }
}
