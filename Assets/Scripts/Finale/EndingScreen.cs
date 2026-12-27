using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Demonun sonu: ekran kararır, yazı ve düğmeler gelir.</summary>
public class EndingScreen : MonoBehaviour
{
    [SerializeField] CanvasGroup black;
    [Tooltip("Ekran karardıktan sonra gelen yazı ve düğmeler")] [SerializeField] CanvasGroup content;
    [SerializeField] Button restartButton, quitButton;
    [SerializeField] string workshopScene = "Atolye";
    [Tooltip("Kararma süresi, saniye")] [SerializeField] float fadeTime = 2f;
    [Tooltip("Yazının belirme süresi, saniye")] [SerializeField] float contentTime = 1f;

    void Awake()
    {
        restartButton.onClick.AddListener(() => SceneManager.LoadScene(workshopScene));
        quitButton.onClick.AddListener(Quit);
    }

    public void Play()
    {
        black.alpha = content.alpha = 0f;
        content.interactable = false;
        gameObject.SetActive(true);
    }

    void Update()
    {
        if (black.alpha < 1f) black.alpha += Time.deltaTime / fadeTime;
        else if (content.alpha < 1f) content.alpha += Time.deltaTime / contentTime;
        else content.interactable = true;
    }

    static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
