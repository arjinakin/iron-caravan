using System;
using IronCaravan.Simulation;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Mal listesindeki satır ve "Al" düğmesi.</summary>
public class GoodRow : MonoBehaviour
{
    [SerializeField] Text label;
    [SerializeField] Button buyButton;
    [SerializeField] Text buyText;
    [SerializeField] Color affordableColor = new Color(0.18f, 0.42f, 0.22f);
    [SerializeField] Color unavailableColor = new Color(0.55f, 0.16f, 0.13f);

    GoodStack stock;

    public event Action<GoodStack> BuyClicked;

    void Awake() => buyButton.onClick.AddListener(() => BuyClicked?.Invoke(stock));

    public void Show(GoodStack value, bool canBuy)
    {
        stock = value;
        TradeGood good = value.Good;
        label.text = good.Name + "  (stok " + value.Amount + ")\nAğırlık " + good.Weight + "  ·  kâr $" + good.Profit;
        buyText.text = "Al ($" + good.BuyPrice + ")";
        buyButton.image.color = canBuy ? affordableColor : unavailableColor;
    }
}
