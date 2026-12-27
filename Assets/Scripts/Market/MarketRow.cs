using System;
using IronCaravan.Simulation;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Fiyat tablosunun bir satırı. Trende olan mal parlak görünür ve satılabilir.</summary>
public class MarketRow : MonoBehaviour
{
    static readonly string[] RarityNames = { "Yaygın", "Orta", "Nadir" };

    [SerializeField] Image background;
    [SerializeField] Text nameText, priceText, weightText, rarityText, ownedText;
    [SerializeField] Button sellButton;
    [SerializeField] Color ownedColor = new Color(0.52f, 0.36f, 0.16f);
    [SerializeField] Color emptyColor = new Color(0.24f, 0.17f, 0.11f);
    [SerializeField] Color ownedTextColor = Color.white;
    [SerializeField] Color emptyTextColor = new Color(0.72f, 0.66f, 0.58f);

    TradeGood good;

    public event Action<TradeGood> SellClicked;

    void Awake() => sellButton.onClick.AddListener(() => SellClicked?.Invoke(good));

    public void Show(TradeGood value, int owned)
    {
        good = value;
        nameText.text = value.Name;
        priceText.text = "$" + value.SellPrice;
        weightText.text = value.Weight.ToString();
        rarityText.text = RarityNames[(int)value.Rarity];
        ownedText.text = owned.ToString();

        bool has = owned > 0;
        background.color = has ? ownedColor : emptyColor;
        Color color = has ? ownedTextColor : emptyTextColor;
        nameText.color = priceText.color = weightText.color = rarityText.color = ownedText.color = color;
        sellButton.gameObject.SetActive(has);
    }
}
