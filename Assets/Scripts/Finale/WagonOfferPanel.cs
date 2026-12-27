using IronCaravan.Simulation;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Satılık vagon: satın al veya almadan devam et.</summary>
public class WagonOfferPanel : MonoBehaviour
{
    [SerializeField] Text titleText, moneyText;
    [SerializeField] Button buyButton, skipButton;
    [SerializeField] Text buyText;
    [SerializeField] ButtonShake buyShake;
    [SerializeField] Color affordableColor = new Color(0.18f, 0.42f, 0.22f);
    [SerializeField] Color tooExpensiveColor = new Color(0.55f, 0.16f, 0.13f);

    public Button.ButtonClickedEvent BuyClicked => buyButton.onClick;
    public Button.ButtonClickedEvent SkipClicked => skipButton.onClick;

    public void Open(string wagonName, int price, Wallet wallet)
    {
        titleText.text = "Satılık: " + wagonName;
        moneyText.text = "Paran: $" + wallet.Money;
        buyText.text = "Satın Al ($" + price + ")";
        buyButton.image.color = wallet.CanAfford(price) ? affordableColor : tooExpensiveColor;
        gameObject.SetActive(true);
    }

    /// <summary>Para yetmedi.</summary>
    public void Refuse() => buyShake.Shake();
}
