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

    /// <summary>Sıradaki sahneyi arka planda hazırlamaya başlar; Travel çağrılana kadar açılmaz.</summary>
    public void Preload()
    {
        if (!seamless || preloading != null) return;
        preloading = SceneManager.LoadSceneAsync(nextScene);
        preloading.allowSceneActivation = false;
    }

    public void Travel(JourneyState state) => StartCoroutine(seamless ? FlowRoutine(state) : TravelRoutine(state));

    IEnumerator FlowRoutine(JourneyState state)
    {
        Preload();
        DontDestroyOnLoad(gameObject);
        var follow = sceneCamera.GetComponent<PrototypeFollowCamera>();
        // Sahne açılırken bir kare uzun sürebilir; tren o karede ileri sıçramasın.
        float longestFrame = Time.maximumDeltaTime;
        Time.maximumDeltaTime = LongestFrame;
        while (preloading.progress < 0.9f) yield return null;
        preloading.allowSceneActivation = true;
        SceneHandoff handoff = default;
        while (!preloading.isDone)
        {
            if (train != null) handoff = new SceneHandoff { TrainSpeed = train.Speed, Camera = follow.Capture() };
            yield return null;
        }

        FindAnyObjectByType<LevelStart>().Begin(state, handoff);
        for (int i = 0; i < 5; i++) yield return null;
        Time.maximumDeltaTime = longestFrame;
        Destroy(gameObject);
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
