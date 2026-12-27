using UnityEngine;
using UnityEngine.UI;

/// <summary>Kanyon geçilince yıldızları ve para ödülünü gösterir.</summary>
public class CanyonResultPanel : MonoBehaviour
{
    [SerializeField] Image[] stars;
    [SerializeField] Text detailText;
    [SerializeField] Button continueButton;
    [SerializeField] Color earnedColor = new Color(1f, 0.8f, 0.15f);
    [SerializeField] Color missedColor = new Color(0.35f, 0.3f, 0.25f);

    public Button.ButtonClickedEvent Continued => continueButton.onClick;

    public void Show(int starCount, int pieceCount, int reward)
    {
        for (int i = 0; i < stars.Length; i++) stars[i].color = i < starCount ? earnedColor : missedColor;
        detailText.text = pieceCount + " parçayla geçtin.\nÖdül: $" + reward;
        gameObject.SetActive(true);
        GameAudio.Play(GameSound.Yildiz);
    }
}
