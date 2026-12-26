using UnityEngine;
using UnityEngine.UI;

/// <summary>GEÇİCİ ekran. Kendi UI'ınız hazır olunca bu Canvas ve script silinebilir.</summary>
public class PlaceholderWorkshopUI : MonoBehaviour
{
    [SerializeField] WorkshopController workshop;
    [SerializeField] GameObject panel;
    [SerializeField] Text moneyText;
    [SerializeField] PlaceholderWagonCard[] cards;
    [SerializeField] Button departButton;

    bool locked;

    void OnEnable()
    {
        workshop.Changed += Refresh;
        workshop.Departed += Hide;
        workshop.UpgradeDenied += ShakeCard;
    }

    void OnDisable()
    {
        workshop.Changed -= Refresh;
        workshop.Departed -= Hide;
        workshop.UpgradeDenied -= ShakeCard;
    }

    /// <summary>Öğretici sırasında yalnızca Geliştir düğmeleri çalışır. Vagon verilirse yalnızca onunki.</summary>
    public void LockToUpgrade(WagonView only = null)
    {
        locked = true;
        foreach (PlaceholderWagonCard card in cards) card.SetButtons(false, only == null || card.Wagon == only);
        Refresh();
    }

    public void Unlock()
    {
        locked = false;
        foreach (PlaceholderWagonCard card in cards) card.SetButtons(true, true);
        Refresh();
    }

    void Hide() => panel.SetActive(false);

    void ShakeCard(WagonView wagon)
    {
        foreach (PlaceholderWagonCard card in cards)
            if (card.Wagon == wagon) card.ShakeUpgradeButton();
    }

    void Refresh()
    {
        moneyText.text = "$" + workshop.Wallet.Money;
        foreach (PlaceholderWagonCard card in cards) card.Refresh(workshop.Wallet);
        departButton.interactable = !locked && workshop.CanDepart;
    }
}
