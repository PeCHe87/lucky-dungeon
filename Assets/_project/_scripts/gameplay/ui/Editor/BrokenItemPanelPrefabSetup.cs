#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>
/// Ensures <see cref="BrokenItemPanelView"/> is on ui_brokenItem with slot, rarity frames,
/// root active, and content hidden.
/// </summary>
[InitializeOnLoad]
public static class BrokenItemPanelPrefabSetup
{
    const string PrefabPath = "Assets/_project/_prefabs/ui/inventory/ui_brokenItem.prefab";
    const string FrameFolder =
        "Assets/_assetStore/Layer Lab/GUI Pro-CasualGame/ResourcesData/Sprites/Components/Frame";
    const string SetupDonePrefKey = "LuckyDungeon.BrokenItemPanelPrefabSetupDone.v1";

    static BrokenItemPanelPrefabSetup()
    {
        EditorApplication.delayCall += TryEnsurePrefab;
    }

    [MenuItem("Tools/Loot/Ensure Broken Item Panel Prefab")]
    public static void SetupMenu()
    {
        EditorPrefs.DeleteKey(SetupDonePrefKey);
        if (EnsurePrefab(forceLog: true))
            EditorPrefs.SetBool(SetupDonePrefKey, true);
    }

    static void TryEnsurePrefab()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorApplication.delayCall += TryEnsurePrefab;
            return;
        }

        if (EditorPrefs.GetBool(SetupDonePrefKey, false))
            return;

        if (EnsurePrefab())
            EditorPrefs.SetBool(SetupDonePrefKey, true);
    }

    static bool EnsurePrefab(bool forceLog = false)
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) == null)
        {
            if (forceLog)
                Debug.LogWarning("[BrokenItemPanelPrefabSetup] Missing prefab: " + PrefabPath);
            return false;
        }

        Sprite[] frames = LoadRarityFrames();
        if (frames == null || frames.Length < 6)
        {
            Debug.LogWarning("[BrokenItemPanelPrefabSetup] Could not load all rarity frame sprites.");
            return false;
        }

        GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            bool changed = false;

            var panel = root.GetComponent<BrokenItemPanelView>();
            if (panel == null)
            {
                panel = root.AddComponent<BrokenItemPanelView>();
                changed = true;
            }

            Transform content = root.transform.Find("content");
            InventorySlotView slotView = null;
            Transform nested = root.transform.Find("content/ui_inventorySlot");
            if (nested != null)
            {
                slotView = nested.GetComponent<InventorySlotView>();
                if (slotView == null)
                    slotView = nested.GetComponentInChildren<InventorySlotView>(true);
                if (slotView == null)
                    slotView = nested.gameObject.AddComponent<InventorySlotView>();
            }

            if (slotView == null)
                slotView = root.GetComponentInChildren<InventorySlotView>(true);

            var so = new SerializedObject(panel);
            SerializedProperty contentRootProp = so.FindProperty("contentRoot");
            SerializedProperty slotProp = so.FindProperty("slot");
            SerializedProperty framesProp = so.FindProperty("rarityFrames");
            SerializedProperty durationProp = so.FindProperty("displayDuration");

            if (contentRootProp != null && content != null && contentRootProp.objectReferenceValue != content.gameObject)
            {
                contentRootProp.objectReferenceValue = content.gameObject;
                changed = true;
            }

            if (slotProp != null && slotView != null && slotProp.objectReferenceValue != slotView)
            {
                slotProp.objectReferenceValue = slotView;
                changed = true;
            }

            if (framesProp != null)
            {
                framesProp.arraySize = frames.Length;
                for (int i = 0; i < frames.Length; i++)
                {
                    if (framesProp.GetArrayElementAtIndex(i).objectReferenceValue != frames[i])
                    {
                        framesProp.GetArrayElementAtIndex(i).objectReferenceValue = frames[i];
                        changed = true;
                    }
                }
            }

            if (durationProp != null && durationProp.floatValue < 0.01f)
            {
                durationProp.floatValue = 3f;
                changed = true;
            }

            if (!root.activeSelf)
            {
                root.SetActive(true);
                changed = true;
            }

            if (content != null && content.gameObject.activeSelf)
            {
                content.gameObject.SetActive(false);
                changed = true;
            }

            if (!changed && !forceLog)
                return true;

            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Debug.Log("[BrokenItemPanelPrefabSetup] Wired BrokenItemPanelView on " + PrefabPath);
            return true;
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    static Sprite[] LoadRarityFrames()
    {
        return new[]
        {
            LoadSprite($"{FrameFolder}/ItemFrame01_Single_Brown.png"),
            LoadSprite($"{FrameFolder}/ItemFrame01_Single_Green.png"),
            LoadSprite($"{FrameFolder}/ItemFrame01_Single_Blue.png"),
            LoadSprite($"{FrameFolder}/ItemFrame01_Single_Purple.png"),
            LoadSprite($"{FrameFolder}/ItemFrame01_Single_Yellow.png"),
            LoadSprite($"{FrameFolder}/ItemFrame01_Single_Red.png"),
        };
    }

    static Sprite LoadSprite(string path)
    {
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);
        for (int i = 0; i < assets.Length; i++)
        {
            if (assets[i] is Sprite sprite)
                return sprite;
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
#endif
