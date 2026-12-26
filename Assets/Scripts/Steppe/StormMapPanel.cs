using System;
using IronCaravan.Simulation;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Fırtınadaki yol ayrımı: hattın yeni süresiyle en hızlı rota yeniden hesaplanır, oyuncu seçer.</summary>
public class StormMapPanel : MonoBehaviour
{
    [Tooltip("Haritadaki hatlarla aynı sırada")] [SerializeField] Image[] lineImages;
    [SerializeField] Button stormButton;
    [SerializeField] Text stormText;
    [SerializeField] Button detourButton;
    [SerializeField] Text detourText;
    [SerializeField] Color fastestColor = new Color(0.62f, 0.14f, 0.10f);
    [SerializeField] Color otherColor = new Color(0.45f, 0.34f, 0.22f);

    /// <summary>true: fırtınalı ana hat, false: yan yol.</summary>
    public event Action<bool> Chosen;

    void Awake()
    {
        stormButton.onClick.AddListener(() => Choose(true));
        detourButton.onClick.AddListener(() => Choose(false));
    }

    public void Open(SteppeDefinition steppe)
    {
        RouteMapDefinition map = steppe.stormMap;
        RouteMapDefinition.Line slowed = map.lines[steppe.stormLine];
        RoutePlanner planner = map.CreatePlanner();
        planner.SetMinutes(steppe.stormLine, steppe.stormMinutes);
        Route fastest = planner.FindFastest(map.start, map.destination);

        foreach (Route route in planner.FindMostProfitable(map.start, map.destination, 2))
        {
            string mark = route.SameStops(fastest) ? "  (en hızlı)" : "";
            if (route.Uses(slowed.from, slowed.to))
                stormText.text = "Ana hat  ·  fırtına\n" + slowed.minutes + " dk yerine " + route.Minutes + " dk" + mark;
            else
                detourText.text = "Eski maden yolu\n" + route.Minutes + " dk" + mark;
        }
        for (int i = 0; i < lineImages.Length; i++)
            lineImages[i].color = fastest.Uses(map.lines[i].from, map.lines[i].to) ? fastestColor : otherColor;
        gameObject.SetActive(true);
    }

    void Choose(bool stormLine)
    {
        gameObject.SetActive(false);
        Chosen?.Invoke(stormLine);
    }
}
