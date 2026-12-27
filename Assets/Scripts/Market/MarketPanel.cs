using System;
using IronCaravan.Simulation;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Pazar ekranı: başlığa basınca sıralanan fiyat tablosu ve satış.</summary>
public class MarketPanel : MonoBehaviour
{
    enum Column { None, Price, Weight, Rarity }

    [SerializeField] MarketRow[] rows;
    [SerializeField] Text moneyText;
    [SerializeField] Button priceHeader, weightHeader, rarityHeader;
    [SerializeField] Text priceHeaderText, weightHeaderText, rarityHeaderText;
    [SerializeField] Button finishButton;
    [SerializeField] Text finishText;

    TradeGood[] goods;
    Wallet wallet;
    CargoHold hold;
    Column column;
    bool ascending;

    /// <summary>Mal satıldı; değer kazanılan para.</summary>
    public event Action<TradeGood, int> Sold;
    public event Action Finished;

    void Awake()
    {
        foreach (MarketRow row in rows) row.SellClicked += Sell;
        priceHeader.onClick.AddListener(() => SortBy(Column.Price));
        weightHeader.onClick.AddListener(() => SortBy(Column.Weight));
        rarityHeader.onClick.AddListener(() => SortBy(Column.Rarity));
        finishButton.onClick.AddListener(() => Finished?.Invoke());
    }

    public void Open(TradeGood[] marketGoods, Wallet playerWallet, CargoHold cargo)
    {
        goods = marketGoods;
        wallet = playerWallet;
        hold = cargo;
        gameObject.SetActive(true);
        Refresh();
    }

    /// <summary>İlk basış çoktan aza, aynı başlığa ikinci basış azdan çoğa dizer.</summary>
    void SortBy(Column value)
    {
        ascending = column == value && !ascending;
        column = value;
        MarketBoard.MergeSort(goods, Order());
        Refresh();
    }

    Comparison<TradeGood> Order()
    {
        switch (column)
        {
            case Column.Price: return ascending ? MarketBoard.PriceUp : MarketBoard.PriceDown;
            case Column.Weight: return ascending ? MarketBoard.WeightUp : MarketBoard.WeightDown;
            default: return ascending ? MarketBoard.RarityUp : MarketBoard.RarityDown;
        }
    }

    void Sell(TradeGood good)
    {
        int earned = MarketBoard.SellAll(good, wallet, hold);
        if (earned == 0) return;
        Refresh();
        Sold?.Invoke(good, earned);
    }

    void Refresh()
    {
        for (int i = 0; i < rows.Length; i++)
        {
            rows[i].gameObject.SetActive(i < goods.Length);
            if (i < goods.Length) rows[i].Show(goods[i], hold.AmountOf(goods[i].Name));
        }
        moneyText.text = "$" + wallet.Money;
        priceHeaderText.text = Title("Fiyat", Column.Price);
        weightHeaderText.text = Title("Ağırlık", Column.Weight);
        rarityHeaderText.text = Title("Nadirlik", Column.Rarity);
        finishButton.interactable = hold.Count == 0;
        finishText.text = hold.Count == 0 ? "Bitir" : "Önce mallarını sat";
    }

    string Title(string title, Column value) => column != value ? title : title + (ascending ? " ▲" : " ▼");
}
