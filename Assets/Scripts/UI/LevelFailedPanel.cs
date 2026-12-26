using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Kaybetme ekranı: zamanı geri sar veya atölyeye dön.</summary>
public class LevelFailedPanel : MonoBehaviour
{
    [Tooltip("Geri sararken gizlenen kısım (karartma, yazılar, atölye düğmesi)")] [SerializeField] GameObject content;
    [SerializeField] Text reasonText;
    [SerializeField] HoldButton rewindButton;
    [SerializeField] Button workshopButton;
    [SerializeField] string workshopScene = "Atolye";

    public bool RewindHeld => rewindButton.IsHeld;

    void Awake()
    {
        // Sefer baştan başlar: para ve vagonlar atölyenin ilk hali.
        workshopButton.onClick.AddListener(() => SceneManager.LoadScene(workshopScene));
    }

    public void Open(string reason)
    {
        reasonText.text = reason;
        content.SetActive(true);
        gameObject.SetActive(true);
    }

    public void Close() => gameObject.SetActive(false);

    void Update()
    {
        // Geri sarılırken sahne görünsün.
        if (content.activeSelf == RewindHeld) content.SetActive(!RewindHeld);
    }
}
