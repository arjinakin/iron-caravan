using IronCaravan.Simulation;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Peron listesindeki satır: ad, ücret ve azalan sabır çubuğu.</summary>
public class PassengerRow : MonoBehaviour
{
    [SerializeField] Text label;
    [SerializeField] RectTransform patienceBar;

    Passenger passenger;

    public void Show(int order, Passenger value)
    {
        passenger = value;
        gameObject.SetActive(value != null);
        if (value != null) label.text = order + ". " + value.Name + (value.IsVip ? " (öncelikli)" : "") + "  $" + value.Fare;
    }

    void Update()
    {
        float ratio = passenger.IsVip ? 1f : passenger.Remaining / passenger.Patience;
        patienceBar.anchorMax = new Vector2(ratio, patienceBar.anchorMax.y);
    }
}
