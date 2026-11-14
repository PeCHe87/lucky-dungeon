#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Ensures <see cref="HealthPanelView"/> is on the health panel HUD prefab
/// and wires the nested health Slider reference when missing.
/// </summary>
[InitializeOnLoad]
public static class HealthPanelPrefabSetup
{
    const string PrefabPath = "Assets/_project/_prefabs/ui/healthPanel.prefab";

    static HealthPanelPrefabSetup()
    {
        EditorApplication.delayCall += EnsureHealthPanelView;
    }

    static void EnsureHealthPanelView()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += EnsureHealthPanelView;
            return;
        }

        SetupHealthPanelPrefab();
    }

    [MenuItem("Tools/UI/Setup Health Panel Prefab")]
    public static void SetupHealthPanelPrefabMenu()
    {
        SetupHealthPanelPrefab();
    }

    public static void SetupHealthPanelPrefab()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            HealthPanelView view = root.GetComponent<HealthPanelView>();
            bool added = false;
            if (view == null)
            {
                view = root.AddComponent<HealthPanelView>();
                added = true;
            }

            SerializedObject so = new SerializedObject(view);
            SerializedProperty sliderProp = so.FindProperty("healthSlider");
            bool wired = false;
            if (sliderProp != null && sliderProp.objectReferenceValue == null)
            {
                Slider slider = root.GetComponentInChildren<Slider>(true);
                if (slider != null)
                {
                    sliderProp.objectReferenceValue = slider;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    wired = true;
                }
            }

            if (!added && !wired)
                return;

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            if (added)
                Debug.Log("[HealthPanelPrefabSetup] Added HealthPanelView to " + PrefabPath);
            if (wired)
                Debug.Log("[HealthPanelPrefabSetup] Wired healthSlider on " + PrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }
}
#endif
