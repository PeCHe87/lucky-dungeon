#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Wires <see cref="PlayerInteractButtonView"/> + binder + bounce onto scene <c>btnInteract</c>.
/// Button must start active so the view can register, then hides itself in Awake.
/// </summary>
static class LootInteractButtonSceneInstaller
{
    const string BattlegroundScenePath = "Assets/_project/_scenes/battleground.unity";
    const string Level0ScenePath = "Assets/_project/_scenes/level_0.unity";
    const string SessionKey = "LootInteractButtonSceneInstaller_v4";
    const string ButtonName = "btnInteract";

    [MenuItem("Tools/Loot/Ensure Interact Button On Battleground")]
    static void InstallFromMenu()
    {
        SessionState.SetBool(SessionKey, false);
        EnsureScenesWired();
    }

    [InitializeOnLoadMethod]
    static void ScheduleInstall()
    {
        EditorApplication.delayCall += EnsureScenesWired;
    }

    static void EnsureScenesWired()
    {
        if (SessionState.GetBool(SessionKey, false))
            return;

        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += EnsureScenesWired;
            return;
        }

        bool anyDirty = false;
        anyDirty |= EnsureSceneWired(BattlegroundScenePath);
        anyDirty |= EnsureSceneWired(Level0ScenePath);

        if (anyDirty)
            Debug.Log($"[{nameof(LootInteractButtonSceneInstaller)}] Wired PlayerInteractButtonView on btnInteract.");

        SessionState.SetBool(SessionKey, true);
    }

    static bool EnsureSceneWired(string scenePath)
    {
        if (!System.IO.File.Exists(scenePath))
            return false;

        Scene activeScene = EditorSceneManager.GetActiveScene();
        bool wasLoaded = activeScene.path == scenePath;
        Scene scene = wasLoaded
            ? activeScene
            : EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);

        bool dirty = false;

        GameObject buttonObject = FindChildByName(scene, ButtonName);
        if (buttonObject == null)
            goto SaveAndExit;

        var button = buttonObject.GetComponent<Button>();
        if (button == null)
            goto SaveAndExit;

        if (buttonObject.GetComponent<PlayerInteractButtonView>() == null)
        {
            buttonObject.AddComponent<PlayerInteractButtonView>();
            dirty = true;
        }

        var binder = buttonObject.GetComponent<LootInteractButtonBinder>();
        if (binder == null)
        {
            binder = buttonObject.AddComponent<LootInteractButtonBinder>();
            dirty = true;
        }

        var so = new SerializedObject(binder);
        SerializedProperty buttonProp = so.FindProperty("button");
        if (buttonProp != null && buttonProp.objectReferenceValue != button)
        {
            buttonProp.objectReferenceValue = button;
            so.ApplyModifiedPropertiesWithoutUndo();
            dirty = true;
        }

        if (buttonObject.GetComponent<UiBounceLoopAnimation>() == null)
        {
            buttonObject.AddComponent<UiBounceLoopAnimation>();
            dirty = true;
        }

        // Must start active so PlayerInteractButtonView.Awake registers Instance.
        if (!buttonObject.activeSelf)
        {
            buttonObject.SetActive(true);
            dirty = true;
        }

    SaveAndExit:
        if (dirty)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        if (!wasLoaded && scene.isLoaded)
            EditorSceneManager.CloseScene(scene, true);

        return dirty;
    }

    static GameObject FindChildByName(Scene scene, string name)
    {
        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            GameObject found = FindChildByName(roots[i].transform, name);
            if (found != null)
                return found;
        }

        return null;
    }

    static GameObject FindChildByName(Transform root, string name)
    {
        if (root.name == name)
            return root.gameObject;

        for (int i = 0; i < root.childCount; i++)
        {
            GameObject found = FindChildByName(root.GetChild(i), name);
            if (found != null)
                return found;
        }

        return null;
    }
}
#endif
