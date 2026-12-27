using UnityEngine;
using UnityEngine.UI;

/// <summary>Ayarlar'daki tam ekran düğmesi. Seçimi Unity saklar, oyun bir dahaki sefere öyle açılır.</summary>
public class FullscreenToggle : MonoBehaviour
{
    [SerializeField] Button button;
    [SerializeField] Text label;
    [Tooltip("Tam ekran kapalıyken pencerenin boyu")] [SerializeField] Vector2Int windowSize = new Vector2Int(1280, 720);

    bool shown;

    void Awake() => button.onClick.AddListener(Toggle);

    void OnEnable() => Refresh();

    void Update()
    {
        // Ekran bir kare sonra değişir; oyuncu Alt + Enter'a da basmış olabilir.
        if (shown != Screen.fullScreen) Refresh();
    }

    void Toggle()
    {
        if (Screen.fullScreen)
        {
            Screen.SetResolution(windowSize.x, windowSize.y, FullScreenMode.Windowed);
            return;
        }
        DisplayInfo display = Screen.mainWindowDisplayInfo;
        Screen.SetResolution(display.width, display.height, FullScreenMode.FullScreenWindow);
    }

    void Refresh()
    {
        shown = Screen.fullScreen;
        label.text = shown ? "Tam ekran: Açık" : "Tam ekran: Kapalı";
    }
}
