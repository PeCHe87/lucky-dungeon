#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Ensures <see cref="EquippedWeaponPanelView"/> is on <c>ui_playerInfoPanel</c>'s
/// <c>equippedWeapon</c> child and wires nested UI references when missing.
/// </summary>
[InitializeOnLoad]
public static class EquippedWeaponPanelPrefabSetup
{
    const string PrefabPath = "Assets/_project/_prefabs/ui/ui_playerInfoPanel.prefab";
    const string EquippedWeaponChildName = "equippedWeapon";

    static EquippedWeaponPanelPrefabSetup()
    {
        EditorApplication.delayCall += EnsureEquippedWeaponPanelView;
    }

    static void EnsureEquippedWeaponPanelView()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += EnsureEquippedWeaponPanelView;
            return;
        }

        SetupEquippedWeaponPanelPrefab();
    }

    [MenuItem("Tools/UI/Setup Equipped Weapon Panel Prefab")]
    public static void SetupEquippedWeaponPanelPrefabMenu()
    {
        SetupEquippedWeaponPanelPrefab();
    }

    public static void SetupEquippedWeaponPanelPrefab()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            Transform equipped = root.transform.Find(EquippedWeaponChildName);
            if (equipped == null)
            {
                Debug.LogWarning(
                    "[EquippedWeaponPanelPrefabSetup] Missing child '"
                    + EquippedWeaponChildName
                    + "' on "
                    + PrefabPath);
                return;
            }

            EquippedWeaponPanelView view = equipped.GetComponent<EquippedWeaponPanelView>();
            bool added = false;
            if (view == null)
            {
                view = equipped.gameObject.AddComponent<EquippedWeaponPanelView>();
                added = true;
            }

            SerializedObject so = new SerializedObject(view);
            bool wired = WireIfMissing(so, "weaponSlot", FindSlot(equipped))
                | WireIfMissing(so, "ammoIcon", FindChildComponent<Image>(equipped, "ammoIcon"))
                | WireIfMissing(so, "capacityRoot", FindChildObject(equipped, "capacity"))
                | WireIfMissing(so, "ammoLabel", FindChildComponent<TextMeshProUGUI>(equipped, "capacity/txtAmmo"))
                | WireIfMissing(so, "lifetimeRoot", FindChildObject(equipped, "lifetime"));

            Transform lifetime = equipped.Find("lifetime");
            bool deactivatedLifetime = false;
            if (lifetime != null && lifetime.gameObject.activeSelf)
            {
                lifetime.gameObject.SetActive(false);
                deactivatedLifetime = true;
            }

            if (!added && !wired && !deactivatedLifetime)
                return;

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            if (added)
                Debug.Log("[EquippedWeaponPanelPrefabSetup] Added EquippedWeaponPanelView to " + PrefabPath);
            if (wired)
                Debug.Log("[EquippedWeaponPanelPrefabSetup] Wired refs on " + PrefabPath);
            if (deactivatedLifetime)
                Debug.Log("[EquippedWeaponPanelPrefabSetup] Deactivated lifetime on " + PrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    static bool WireIfMissing(SerializedObject so, string propertyName, Object value)
    {
        if (value == null)
            return false;

        SerializedProperty prop = so.FindProperty(propertyName);
        if (prop == null || prop.objectReferenceValue != null)
            return false;

        prop.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
        return true;
    }

    static InventorySlotView FindSlot(Transform equipped)
    {
        Transform slot = equipped.Find("ui_inventorySlot");
        return slot != null ? slot.GetComponent<InventorySlotView>() : null;
    }

    static T FindChildComponent<T>(Transform parent, string path) where T : Component
    {
        Transform child = parent.Find(path);
        return child != null ? child.GetComponent<T>() : null;
    }

    static GameObject FindChildObject(Transform parent, string path)
    {
        Transform child = parent.Find(path);
        return child != null ? child.gameObject : null;
    }
}
#endif
