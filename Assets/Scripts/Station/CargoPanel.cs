using System;
using System.Text;
using IronCaravan.Simulation;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Yükleme ekranı: elle mal alma, Oto Yükle ve sıralı envanter.</summary>
public class CargoPanel : MonoBehaviour
{
    [SerializeField] GoodRow[] rows;
    [SerializeField] Text moneyText;
    [SerializeField] Text cargoText;
    [SerializeField] Button autoLoadButton;
    [SerializeField] Text autoLoadText;
    [SerializeField] Button finishButton;
    [Tooltip("Oto Yükle kaç mal elle seçilince açılsın")] [SerializeField] int manualPicksToUnlock = 3;

    readonly StringBuilder builder = new StringBuilder();
    GoodStack[] stocks;
    Wallet wallet;
    CargoHold hold;
    int manualPicks;

    /// <summary>Oto Yükle ilk kez açıldı.</summary>
    public event Action AutoLoadUnlocked;
    public event Action Finished;

    void Awake()
    {
        foreach (GoodRow row in rows) row.BuyClicked += Buy;
        autoLoadButton.onClick.AddListener(AutoLoad);
        finishButton.onClick.AddListener(() => Finished?.Invoke());
    }

    public void Open(GoodStack[] stocks, Wallet wallet, CargoHold hold)
    {
        this.stocks = stocks;
        this.wallet = wallet;
        this.hold = hold;
        gameObject.SetActive(true);
        Refresh();
    }

    public void RefreshMoney(Wallet value) => moneyText.text = "$" + value.Money;

    void Buy(GoodStack stock)
    {
        if (!MarketBoard.TryBuy(stock, wallet, hold)) return;
        manualPicks++;
        Refresh();
        if (manualPicks == manualPicksToUnlock) AutoLoadUnlocked?.Invoke();
    }

    void AutoLoad()
    {
        MarketBoard.AutoLoad(stocks, wallet, hold);
        Refresh();
    }

    void Refresh()
    {
        for (int i = 0; i < rows.Length; i++)
        {
            rows[i].gameObject.SetActive(i < stocks.Length);
            if (i < stocks.Length) rows[i].Show(stocks[i], MarketBoard.CanBuy(stocks[i], wallet, hold));
        }
        RefreshMoney(wallet);

        bool unlocked = manualPicks >= manualPicksToUnlock;
        autoLoadButton.interactable = unlocked;
        autoLoadText.text = unlocked ? "Oto Yükle" : "Oto Yükle (önce " + (manualPicksToUnlock - manualPicks) + " mal seç)";

        builder.Clear();
        builder.Append("Yük: ").Append(hold.UsedWeight).Append(" / ").Append(hold.Capacity);
        builder.Append("\nBeklenen kâr: $").Append(hold.ExpectedProfit).Append('\n');
        for (int i = 0; i < hold.Count; i++)
            builder.Append('\n').Append(hold[i].Amount).Append(" x ").Append(hold[i].Good.Name);
        cargoText.text = builder.ToString();
    }
}
