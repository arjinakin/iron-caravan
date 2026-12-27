using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Oynanan bölümden çıkış: ana menüye, atölyeye veya oyundan tamamen.</summary>
public static class GameExit
{
    const string MenuScene = "AnaMenu";

    public static void ToMainMenu() => ToScene(MenuScene);

    /// <summary>Yarım kalan sahne geçişini bırakıp verilen sahneyi baştan açar.</summary>
    public static void ToScene(string scene)
    {
        foreach (JourneyFlow flow in Object.FindObjectsByType<JourneyFlow>()) flow.Cancel();
        SceneManager.LoadScene(scene);
    }

    public static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
