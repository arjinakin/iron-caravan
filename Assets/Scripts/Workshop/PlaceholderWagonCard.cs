using IronCaravan.Simulation;
using UnityEngine;
using UnityEngine.UI;

/// <summary>GEÇİCİ vagon kartı: isim, tak/çıkar, kapasite, geliştir.</summary>
public class PlaceholderWagonCard : MonoBehaviour
{
    [SerializeField] WagonView wagon;
    [SerializeField] Text nameText;
    [SerializeField] Button toggleButton;
    [SerializeField] Text toggleText;
    [SerializeField] Text capacityText;
    [SerializeField] Text upgradeText;
    [SerializeField] Button upgradeButton;

    [Header("Geliştir butonu")]
    [SerializeField] Color affordableColor = new Color(0.18f, 0.42f, 0.22f);
    [SerializeField] Color tooExpensiveColor = new Color(0.55f, 0.16f, 0.13f);
    [Tooltip("Titreme süresi, saniye")] [SerializeField] float shakeDuration = 0.3f;
    [Tooltip("Titreme genişliği, piksel")] [SerializeField] float shakeDistance = 6f;

    const float ShakeCycles = 4f;

    float shakeTimeLeft;
    float shakeRestX;

    public WagonView Wagon => wagon;

    public void Refresh(Wallet wallet)
    {
        nameText.text = wagon.Definition.displayName;
        toggleText.text = wagon.Definition.fixedToTrain ? "Sabit" : wagon.Node.IsAttached ? "Çıkar" : "Tak";
        capacityText.text = (wagon.Definition.carriesPassengers ? "Koltuk: " : "Kapasite: ") + wagon.Upgrade.Capacity;
        upgradeText.text = "Geliştir ($" + wagon.Upgrade.NextCost + ")";
        upgradeButton.image.color = wallet.CanAfford(wagon.Upgrade.NextCost) ? affordableColor : tooExpensiveColor;
    }

    public void SetButtons(bool canToggle, bool canUpgrade)
    {
        toggleButton.interactable = canToggle && !wagon.Definition.fixedToTrain;
        upgradeButton.interactable = canUpgrade;
    }

    /// <summary>Para yetmediğinde butonu sağa sola hafifçe titretir.</summary>
    public void ShakeUpgradeButton()
    {
        if (shakeTimeLeft <= 0f) shakeRestX = upgradeButton.transform.localPosition.x;
        shakeTimeLeft = shakeDuration;
    }

    void Update()
    {
        if (shakeTimeLeft <= 0f) return;
        shakeTimeLeft = Mathf.Max(0f, shakeTimeLeft - Time.unscaledDeltaTime);
        float remaining = shakeTimeLeft / shakeDuration;
        float offset = Mathf.Sin((1f - remaining) * ShakeCycles * 2f * Mathf.PI) * shakeDistance * remaining;
        SetUpgradeButtonX(shakeRestX + offset);
    }

    void OnDisable()
    {
        if (shakeTimeLeft <= 0f) return;
        shakeTimeLeft = 0f;
        SetUpgradeButtonX(shakeRestX);
    }

    void SetUpgradeButtonX(float x)
    {
        Vector3 position = upgradeButton.transform.localPosition;
        position.x = x;
        upgradeButton.transform.localPosition = position;
    }
}
