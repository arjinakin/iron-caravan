using System;
using System.Text;
using IronCaravan.Simulation;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Rota seçimi (demo 3.3): en kârlı rotalar; en hızlısı ve en az duraklısı sonunda parantezle yazar.</summary>
public class RouteMapScreen : MonoBehaviour
{
    [SerializeField] RouteMapDefinition map;
    [Tooltip("Tanımdaki durak ve hatlarla aynı sırada")] [SerializeField] Image[] stopImages;
    [SerializeField] Image[] lineImages;
    [Tooltip("En kârlıdan başlayarak")] [SerializeField] Button[] routeButtons;
    [SerializeField] Text[] routeTexts;
    [SerializeField] Text infoText;
    [SerializeField] Button confirmButton;

    [Header("Renkler")]
    [SerializeField] Color reachableColor = new Color(0.24f, 0.15f, 0.08f);
    [SerializeField] Color unreachableColor = new Color(0.55f, 0.50f, 0.42f);
    [SerializeField] Color lineColor = new Color(0.45f, 0.34f, 0.22f);
    [SerializeField] Color selectedColor = new Color(0.62f, 0.14f, 0.10f);
    [SerializeField] Color buttonColor = new Color(0.36f, 0.25f, 0.15f);

    readonly StringBuilder builder = new StringBuilder();
    Route[] routes;
    Route fewestStops, fastest;
    bool[] reachable;
    int income;
    Route selected;

    public event Action<Route> Confirmed;

    void Awake()
    {
        for (int i = 0; i < routeButtons.Length; i++)
        {
            int index = i;
            routeButtons[i].onClick.AddListener(() => Select(index));
        }
        confirmButton.onClick.AddListener(() => Confirmed?.Invoke(selected));
    }

    /// <param name="expectedIncome">Yükten ve yolculardan beklenen kazanç</param>
    public void Open(int expectedIncome)
    {
        income = expectedIncome;
        gameObject.SetActive(true);

        RoutePlanner planner = map.CreatePlanner();
        reachable = planner.FindReachable(map.start);
        fewestStops = planner.FindFewestStops(map.start, map.destination);
        fastest = planner.FindFastest(map.start, map.destination);
        routes = planner.FindMostProfitable(map.start, map.destination, routeButtons.Length);

        for (int i = 0; i < routeButtons.Length; i++)
        {
            bool exists = i < routes.Length;
            routeButtons[i].gameObject.SetActive(exists);
            if (exists) routeTexts[i].text = Describe(i, routes[i]);
        }
        Select(0);
    }

    void Select(int index)
    {
        selected = routes[index];
        for (int i = 0; i < routeButtons.Length; i++)
            routeButtons[i].image.color = i == index ? selectedColor : buttonColor;
        for (int i = 0; i < lineImages.Length; i++)
            lineImages[i].color = selected.Uses(map.lines[i].from, map.lines[i].to) ? selectedColor : lineColor;
        for (int i = 0; i < stopImages.Length; i++)
            stopImages[i].color = reachable[i] ? reachableColor : unreachableColor;
        foreach (int stop in selected.Stops) stopImages[stop].color = selectedColor;

        bool open = map.IsOpen(selected);
        confirmButton.interactable = open;
        infoText.text = open
            ? "Kanyon rotası açık. Fırtınadan önce yetişirsin."
            : "Bu hat fırtına yüzünden kapalı. Kanyon rotasını seç.";
    }

    string Describe(int index, Route route)
    {
        builder.Clear();
        builder.Append(index + 1).Append(". ");
        for (int i = 1; i < route.Stops.Length; i++)
        {
            if (i > 1) builder.Append(" - ");
            builder.Append(map.stops[route.Stops[i]].name);
        }
        if (route.SameStops(fastest)) builder.Append(" (en hızlı)");
        if (route.SameStops(fewestStops)) builder.Append(" (en az durak)");
        builder.Append('\n').Append(route.Stops.Length - 1).Append(" hat  ·  ").Append(route.Minutes);
        builder.Append(" dk  ·  kâr $").Append(income - route.Cost);
        return builder.ToString();
    }
}
