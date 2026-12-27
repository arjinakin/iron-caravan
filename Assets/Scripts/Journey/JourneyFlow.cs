using System.Collections;
using IronCaravan.Simulation;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;

/// <summary>
/// Sahneden sahneye geçiş. Atölyeden çıkarken yükleme ekranı gelir; istasyondan sonra (seamless) sahneler
/// tren hiç durmadan birbirine akar.
/// Sahne değişirken yaşar, iş bitince kendini siler.
/// </summary>
public class JourneyFlow : MonoBehaviour
{
    [Tooltip("Yalnızca atölye sahnesinde dolu: Yola Çık'a basınca geçiş başlar")]
    [SerializeField] WorkshopController workshop;
    [FormerlySerializedAs("workshopCamera")] [SerializeField] Camera sceneCamera;
    [Tooltip("Geçiş başlarken gizlenecek ekran")]
    [FormerlySerializedAs("workshopCanvas")] [SerializeField] Canvas sceneCanvas;
    [SerializeField] LoadingScreen loadingScreen;
    [Tooltip("Açılacak sahnenin adı (Build Settings'te ekli olmalı)")]
    [FormerlySerializedAs("stationScene")] [SerializeField] string nextScene = "Bolum1";
    [Tooltip("Açıksa yükleme ekranı yok: sıradaki sahne tren giderken hazırlanır ve aynı görüntüden devam eder")]
    [SerializeField] bool seamless;
    [SerializeField] PrototypeTrain train;
    [Tooltip("Yükleme ekranının en az görünme süresi, saniye")] [SerializeField] float minLoadingTime = 1.5f;

    const float LongestFrame = 1f / 30f;

    AsyncOperation preloading;
    Scene oldScene;
    JourneyState travelState;
    float longestFrame; // geçiş bitince geri konacak değer, 0 ise değişmedi

    void OnEnable()
    {
        if (workshop != null) workshop.Departed += LeaveWorkshop;
    }

    void OnDisable()
    {
        if (workshop != null) workshop.Departed -= LeaveWorkshop;
    }

    void LeaveWorkshop() => Travel(new JourneyState(
        workshop.Wallet, workshop.Chain, workshop.TotalCapacity, workshop.TotalSeats));

    /// <summary>
    /// Sıradaki sahneyi arka planda hazırlamaya başlar; Travel çağrılana kadar açılmaz.
    /// Bellek temizliği ve hazırlık birkaç kareyi uzatır, bu yüzden tren dururken çağrılır.
    /// </summary>
    public void Preload()
    {
        if (!seamless || preloading != null) return;
        Resources.UnloadUnusedAssets(); // önceki sahneden kalanlar
        // Eski sahnenin üstüne açılır: tek sahne olarak açmak bütün temizliği geçiş anında yapar ve oyun takılır.
        preloading = SceneManager.LoadSceneAsync(nextScene, LoadSceneMode.Additive);
        preloading.allowSceneActivation = false;
    }

    public void Travel(JourneyState state) => StartCoroutine(seamless ? FlowRoutine(state) : TravelRoutine(state));

    IEnumerator FlowRoutine(JourneyState state)
    {
        Preload();
        oldScene = gameObject.scene;
        travelState = state;
        DontDestroyOnLoad(gameObject);
        // Sahne açılırken bir kare uzun sürebilir; tren o karede ileri sıçramasın.
        longestFrame = Time.maximumDeltaTime;
        Time.maximumDeltaTime = LongestFrame;
        while (preloading.progress < 0.9f) yield return null;

        SceneManager.sceneLoaded += Swap;
        preloading.allowSceneActivation = true;
        while (!preloading.isDone) yield return null;

        yield return SceneManager.UnloadSceneAsync(oldScene);
        Destroy(gameObject);
    }

    /// <summary>Oyuncu yolculuğu bıraktı: yarım kalan geçiş yeni açılan sahneye karışmaz.</summary>
    public void Cancel()
    {
        StopAllCoroutines();
        SceneManager.sceneLoaded -= Swap;
        Destroy(gameObject);
    }

    void OnDestroy()
    {
        if (longestFrame > 0f) Time.maximumDeltaTime = longestFrame;
    }

    void Swap(Scene newScene, LoadSceneMode mode)
    {
        SceneManager.sceneLoaded -= Swap;
        SwapScenes(oldScene, newScene, travelState);
    }

    /// <summary>Yeni sahne açıldığı karede eskisi gizlenir; ikisi birlikte hiç görünmez.</summary>
    void SwapScenes(Scene oldScene, Scene newScene, JourneyState state)
    {
        var follow = sceneCamera.GetComponent<PrototypeFollowCamera>();
        var handoff = new SceneHandoff { TrainSpeed = train.Speed, Camera = follow.Capture() };
        foreach (GameObject root in oldScene.GetRootGameObjects()) root.SetActive(false);
        SceneManager.SetActiveScene(newScene);
        foreach (GameObject root in newScene.GetRootGameObjects())
        {
            var start = root.GetComponentInChildren<LevelStart>();
            if (start != null) start.Begin(state, handoff);
        }
    }

    IEnumerator TravelRoutine(JourneyState state)
    {
        sceneCanvas.enabled = false;
        yield return loadingScreen.SlideIn(sceneCamera);
        DontDestroyOnLoad(gameObject);

        float loadingEnd = Time.realtimeSinceStartup + minLoadingTime;
        AsyncOperation loading = SceneManager.LoadSceneAsync(nextScene);
        loading.allowSceneActivation = false;
        while (loading.progress < 0.9f || Time.realtimeSinceStartup < loadingEnd) yield return null;
        loading.allowSceneActivation = true;
        while (!loading.isDone) yield return null;

        FindAnyObjectByType<LevelStart>().Begin(state);
        yield return loadingScreen.SlideOut();
        Destroy(gameObject);
    }
}
