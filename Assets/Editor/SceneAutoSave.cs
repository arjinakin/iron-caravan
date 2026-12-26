using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Saves changed scenes and assets a few seconds after an edit.
/// Toggle: Tools > Iron Caravan > Otomatik Kaydet.
/// </summary>
[InitializeOnLoad]
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
internal static class SceneAutoSave
{
    private const string MenuPath = "Tools/Iron Caravan/Otomatik Kaydet";
    private const string PrefKey = "IronCaravan.SceneAutoSave";
    private const double CheckInterval = 1.0;
    private const double SaveDelay = 3.0;

    private static double _nextCheck;
    private static double _dirtySince = -1;

    private static bool Enabled
    {
        get => EditorPrefs.GetBool(PrefKey, true);
        set => EditorPrefs.SetBool(PrefKey, value);
    }

    static SceneAutoSave()
    {
        EditorApplication.update += OnUpdate;
    }

    [MenuItem(MenuPath)]
    private static void Toggle() => Enabled = !Enabled;

    [MenuItem(MenuPath, true)]
    private static bool ToggleValidate()
    {
        Menu.SetChecked(MenuPath, Enabled);
        return true;
    }

    private static void OnUpdate()
    {
        double now = EditorApplication.timeSinceStartup;
        if (now < _nextCheck) return;
        _nextCheck = now + CheckInterval;

        // Never save during Play Mode, a compile, or while the mouse is dragging something.
        if (!Enabled || EditorApplication.isPlayingOrWillChangePlaymode ||
            EditorApplication.isCompiling || EditorApplication.isUpdating ||
            GUIUtility.hotControl != 0)
            return;

        if (!HasDirtyScene())
        {
            _dirtySince = -1;
            return;
        }

        if (_dirtySince < 0)
        {
            _dirtySince = now;
            return;
        }

        if (now - _dirtySince < SaveDelay) return;
        _dirtySince = -1;
        SaveDirtyScenes();
        AssetDatabase.SaveAssets();
    }

    private static bool HasDirtyScene()
    {
        for (int i = 0; i < SceneManager.sceneCount; i++)
            if (CanSave(SceneManager.GetSceneAt(i))) return true;
        return false;
    }

    private static void SaveDirtyScenes()
    {
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene scene = SceneManager.GetSceneAt(i);
            if (CanSave(scene) && !EditorSceneManager.SaveScene(scene))
                Debug.LogWarning($"Otomatik kayıt başarısız: {scene.path}");
        }
    }

    // A scene without a path would open a Save dialog, so it is left to the user.
    private static bool CanSave(Scene scene) =>
        scene.isLoaded && scene.isDirty && !string.IsNullOrEmpty(scene.path);
}
