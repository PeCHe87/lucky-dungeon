#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Ensures <see cref="StaminaPanelView"/> is on <c>ui_playerInfoPanel</c>'s
/// <c>stamina</c> child and wires the nested <c>fillProgress</c> Slider when missing.
/// </summary>
[InitializeOnLoad]
public static class StaminaPanelPrefabSetup
{
    const string PrefabPath = "Assets/_project/_prefabs/ui/ui_playerInfoPanel.prefab";
    const string StaminaChildName = "stamina";
    const string FillProgressChildName = "fillProgress";

    static StaminaPanelPrefabSetup()
    {
        EditorApplication.delayCall += EnsureStaminaPanelView;
    }

    static void EnsureStaminaPanelView()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += EnsureStaminaPanelView;
            return;
        }

        SetupStaminaPanelPrefab();
    }

    [MenuItem("Tools/UI/Setup Stamina Panel Prefab")]
    public static void SetupStaminaPanelPrefabMenu()
    {
        SetupStaminaPanelPrefab();
    }

    public static void SetupStaminaPanelPrefab()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            Transform stamina = root.transform.Find(StaminaChildName);
            if (stamina == null)
            {
                Debug.LogWarning(
                    "[StaminaPanelPrefabSetup] Missing child '"
                    + StaminaChildName
                    + "' on "
                    + PrefabPath);
                return;
            }

            StaminaPanelView view = stamina.GetComponent<StaminaPanelView>();
            bool added = false;
            if (view == null)
            {
                view = stamina.gameObject.AddComponent<StaminaPanelView>();
                added = true;
            }

            SerializedObject so = new SerializedObject(view);
            bool wired = WireIfMissing(so, "fillProgress", FindFillProgressSlider(stamina));

            if (!added && !wired)
                return;

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            if (added)
                Debug.Log("[StaminaPanelPrefabSetup] Added StaminaPanelView to " + PrefabPath);
            if (wired)
                Debug.Log("[StaminaPanelPrefabSetup] Wired fillProgress on " + PrefabPath);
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

    static Slider FindFillProgressSlider(Transform staminaRoot)
    {
        Transform named = staminaRoot.Find(FillProgressChildName);
        if (named != null)
        {
            Slider slider = named.GetComponent<Slider>();
            if (slider != null)
                return slider;
        }

        return staminaRoot.GetComponentInChildren<Slider>(true);
    }
}
#endif
