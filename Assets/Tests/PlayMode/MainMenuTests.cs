using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

/// <summary>Ana menü: düğmeler doğru ekranı açar, oyunun her yerinden menüye temiz dönülür.</summary>
public class MainMenuTests
{
    const string Menu = "AnaMenu";
    static readonly string[] Levels = { "Atolye", "Bolum1", "Kanyon", "Bozkir", "Manevra", "Pazar" };
    static readonly string[] Pages = { "Ayarlar", "NasilOynanir", "Hakkinda" };

    [TearDown]
    public void ResetTime() => Time.timeScale = 1f;

    static Transform Child(Component root, string name)
    {
        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            if (child.name == name) return child;
        Assert.Fail(name + " yok");
        return null;
    }

    static void Click(Component root, string name) => Child(root, name).GetComponent<Button>().onClick.Invoke();

    static IEnumerator WaitForScene(string scene)
    {
        for (float end = Time.realtimeSinceStartup + 10f; SceneManager.GetActiveScene().name != scene && Time.realtimeSinceStartup < end;)
            yield return null;
        yield return null;
        Assert.AreEqual(scene, SceneManager.GetActiveScene().name);
        Assert.AreEqual(1, SceneManager.sceneCount, "Eski sahne açık kaldı");
    }

    [UnityTest]
    public IEnumerator Play_OpensTheWorkshop()
    {
        yield return SceneManager.LoadSceneAsync(Menu);
        yield return null;
        Click(Object.FindAnyObjectByType<MainMenu>(), "Oyna");
        yield return WaitForScene("Atolye");
    }

    [UnityTest]
    public IEnumerator Photo_CoversTheScreenWithoutStretching()
    {
        yield return SceneManager.LoadSceneAsync(Menu);
        yield return null;
        var menu = Object.FindAnyObjectByType<MainMenu>();
        var image = Child(menu, "Fotograf").GetComponent<Image>();
        Vector2 photo = image.rectTransform.rect.size, screen = ((RectTransform)menu.transform).rect.size;
        Assert.AreEqual(image.sprite.rect.width / image.sprite.rect.height, photo.x / photo.y, 0.01f);
        Assert.GreaterOrEqual(photo.x, screen.x - 1f);
        Assert.GreaterOrEqual(photo.y, screen.y - 1f);
    }

    [UnityTest]
    public IEnumerator Page_OpensAndGoesBack([ValueSource(nameof(Pages))] string page)
    {
        yield return SceneManager.LoadSceneAsync(Menu);
        yield return null;
        var menu = Object.FindAnyObjectByType<MainMenu>();
        GameObject home = Child(menu, "AnaEkran").gameObject;
        GameObject screen = Child(menu, page + "Ekrani").gameObject;
        Assert.IsTrue(home.activeSelf);
        Assert.IsFalse(screen.activeSelf);

        Click(menu, page);
        Assert.IsTrue(screen.activeSelf);
        Assert.IsFalse(home.activeSelf);
        yield return null;

        Click(screen.transform, "Geri");
        Assert.IsTrue(home.activeSelf);
        Assert.IsFalse(screen.activeSelf);
    }

    [UnityTest]
    public IEnumerator PauseMenu_ReturnsToMainMenu([ValueSource(nameof(Levels))] string level)
    {
        yield return SceneManager.LoadSceneAsync(level);
        yield return null;
        var pause = Object.FindAnyObjectByType<PauseMenu>();
        Click(pause.transform.root, "MenuDugmesi");
        Assert.AreEqual(0f, Time.timeScale);
        Click(pause, "AnaMenu");
        yield return WaitForScene(Menu);
        Assert.AreEqual(1f, Time.timeScale);
    }

    [UnityTest]
    public IEnumerator Leaving_WhileNextSceneIsPreparing_LeavesNothingBehind([Values(false, true)] bool travelling)
    {
        float longestFrame = Time.maximumDeltaTime;
        yield return SceneManager.LoadSceneAsync("Bolum1");
        yield return null;
        var flow = Object.FindAnyObjectByType<JourneyFlow>();
        flow.Preload();
        if (travelling) flow.Travel(null);
        yield return null;

        GameExit.ToMainMenu();
        yield return WaitForScene(Menu);
        yield return new WaitForSecondsRealtime(1f); // geç açılan sahne varsa görünsün
        Assert.AreEqual(1, SceneManager.sceneCount);
        Assert.AreEqual(Menu, SceneManager.GetActiveScene().name);
        Assert.IsTrue(Object.FindAnyObjectByType<JourneyFlow>() == null, "Geçiş nesnesi kaldı");
        Assert.AreEqual(longestFrame, Time.maximumDeltaTime);
    }
}
