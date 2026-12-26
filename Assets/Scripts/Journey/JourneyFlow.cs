using System.Collections;
using IronCaravan.Simulation;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;

/// <summary>
/// Sahneden sahneye geçiş: ekran yukarı kayar → yükleme ekranı → sıradaki sahne.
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
    [Tooltip("Yükleme ekranının en az görünme süresi, saniye")] [SerializeField] float minLoadingTime = 1.5f;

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

    public void Travel(JourneyState state) => StartCoroutine(TravelRoutine(state));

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
