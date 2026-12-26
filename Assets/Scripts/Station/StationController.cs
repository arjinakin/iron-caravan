using System.Collections.Generic;
using IronCaravan.Simulation;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// İstasyon akışı (demo 3.2 ve 3.3): yolcular biner → mallar yüklenir → telgraf gelir → rota seçilir → makas döner, tren o yoldan çıkar.
/// </summary>
public class StationController : LevelController
{
    enum Step { Travelling, Boarding, Loading, Telegraph, RouteMap, Departing, Done }

    [SerializeField] StationDefinition station;
    [SerializeField] PrototypeTrain train;
    [SerializeField] HintBox hint;
    [Tooltip("Tren yola çıkınca kanyona geçiş")] [SerializeField] JourneyFlow journey;

    [Header("Çıkış")]
    [SerializeField] StationTrack track;
    [Tooltip("Tren kaç metre gidince yükleme ekranı gelsin (makası geçmiş olmalı)")] [SerializeField] float departLength = 55f;
    [SerializeField] float departSpeed = 12f;
    [SerializeField] float departAcceleration = 3f;

    [Header("Peron")]
    [SerializeField] GameObject platformPanel;
    [SerializeField] Button boardButton;
    [SerializeField] Text seatText;
    [SerializeField] PassengerRow[] rows;
    [Tooltip("Yolcu sayısı + 1 (sonuncusu özel yolcu)")] [SerializeField] PassengerFigure[] figures;
    [SerializeField] Transform queueFront;
    [SerializeField] Vector3 queueSpacing = new Vector3(-1.8f, 0f, 0f);
    [SerializeField] Transform entrance;
    [SerializeField] Transform trainDoor;
    [Tooltip("İki biniş arasındaki en kısa süre, saniye")] [SerializeField] float boardingTime = 1f;
    [Tooltip("Vagon dolunca yazının ekranda kalacağı süre, saniye")] [SerializeField] float fullPause = 2.5f;

    [Header("Diğer ekranlar")]
    [SerializeField] CargoPanel cargoPanel;
    [SerializeField] TelegraphPanel telegraph;
    [SerializeField] RouteMapScreen routeMap;

    readonly PlatformQueue platform = new PlatformQueue();
    readonly List<Passenger> waiting = new List<Passenger>();
    readonly Dictionary<Passenger, PassengerFigure> figureOf = new Dictionary<Passenger, PassengerFigure>();
    JourneyState state;
    CargoHold hold;
    Step step;
    int fares, boarded;
    float travelDistance;
    float nextBoarding;
    bool vipArrived;

    void Awake()
    {
        boardButton.onClick.AddListener(BoardNext);
        train.Arrived += BeginBoarding;
        cargoPanel.AutoLoadUnlocked += () => hint.Show("Oto Yükle açıldı: en kârlı malları önce yükler.");
        cargoPanel.Finished += BeginTelegraph;
        telegraph.Emptied += BeginRouteMap;
        routeMap.Confirmed += FinishStation;
    }

    void OnDestroy()
    {
        if (train != null) train.Arrived -= BeginBoarding;
    }

    public override void Prepare(JourneyState value)
    {
        state = value;
        hold = new CargoHold(value.Capacity);
        hint.Show(station.displayName + " göründü...");
    }

    void Update()
    {
        if (step == Step.Departing && train.Distance >= travelDistance)
        {
            step = Step.Done;
            journey.Travel(state);
        }
        if (step != Step.Boarding) return;

        if (platform.Tick(Time.deltaTime)) RemoveLeavers();
        bool ready = Time.time >= nextBoarding;
        bool full = boarded >= state.Seats;
        boardButton.interactable = ready && !full && platform.WaitingCount > 0;
        if (!full && platform.WaitingCount > 0) return;
        if (!full && !vipArrived) BringVip();
        else if (ready) BeginLoading();
    }

    void BeginBoarding()
    {
        step = Step.Boarding;
        platformPanel.SetActive(true);
        for (int i = 0; i < station.passengers.Length; i++) Arrive(station.passengers[i], figures[i], false);
        RefreshQueue();
        hint.Show("İlk gelen ilk biner. Sabrı biten yolcu gider!");
    }

    void Arrive(StationDefinition.PassengerEntry entry, PassengerFigure figure, bool isVip)
    {
        Passenger passenger = entry.Create(isVip);
        platform.Arrive(passenger);
        waiting.Insert(isVip ? 0 : waiting.Count, passenger);
        figureOf[passenger] = figure;
        figure.Appear(entrance.position, entry.color);
    }

    void BringVip()
    {
        vipArrived = true;
        Arrive(station.vip, figures[station.passengers.Length], true);
        RefreshQueue();
        hint.Show(station.vip.name + " geldi. Özel yolcu sıranın önüne geçer.");
    }

    void BoardNext()
    {
        Passenger passenger = platform.BoardNext();
        if (passenger == null) return;
        nextBoarding = Time.time + boardingTime;
        fares += passenger.Fare;
        boarded++;
        state.Wallet.Earn(passenger.Fare);
        waiting.Remove(passenger);
        figureOf[passenger].WalkAwayTo(trainDoor.position);
        RefreshQueue();
        if (!vipArrived) BringVip();
        else if (boarded >= state.Seats && waiting.Count > 0)
        {
            nextBoarding = Time.time + fullPause;
            hint.Show("Vagon doldu, " + waiting.Count + " kişi kaldı. Geliştirirsen daha çok yolcu biner.");
        }
    }

    void RemoveLeavers()
    {
        for (int i = waiting.Count - 1; i >= 0; i--)
        {
            Passenger passenger = waiting[i];
            if (passenger.State != PassengerState.Left) continue;
            waiting.RemoveAt(i);
            figureOf[passenger].WalkAwayTo(entrance.position);
            hint.Show(passenger.Name + " beklemekten sıkıldı ve gitti.");
        }
        RefreshQueue();
    }

    void RefreshQueue()
    {
        for (int i = 0; i < waiting.Count; i++) figureOf[waiting[i]].WalkTo(queueFront.position + queueSpacing * i);
        for (int i = 0; i < rows.Length; i++) rows[i].Show(i + 1, i < waiting.Count ? waiting[i] : null);
        seatText.text = "Peron   ·   Koltuk " + boarded + " / " + state.Seats;
    }

    void BeginLoading()
    {
        step = Step.Loading;
        platformPanel.SetActive(false);
        foreach (Passenger passenger in waiting) figureOf[passenger].WalkAwayTo(entrance.position);
        var stocks = new GoodStack[station.stock.Length];
        for (int i = 0; i < stocks.Length; i++)
            stocks[i] = new GoodStack(station.stock[i].good.Create(), station.stock[i].amount);
        cargoPanel.Open(stocks, state.Wallet, hold);
        hint.Show(boarded + " yolcu $" + fares + " ödedi. Yükleyeceğin malları seç.");
    }

    void BeginTelegraph()
    {
        step = Step.Telegraph;
        cargoPanel.gameObject.SetActive(false);
        hint.Hide();
        telegraph.Receive(station.telegrams);
    }

    void BeginRouteMap()
    {
        step = Step.RouteMap;
        routeMap.Open(hold.ExpectedProfit + fares);
    }

    void FinishStation(Route route)
    {
        step = Step.Departing;
        routeMap.gameObject.SetActive(false);
        track.SetSwitch(route.Stops[1]);
        travelDistance = train.Distance + departLength;
        // Hedef uzakta: yükleme ekranı gelirken tren hâlâ gidiyor olur.
        train.DriveTo(travelDistance + departLength * 2f, departSpeed, departAcceleration, departAcceleration);
        hint.Show("Makas seçtiğin rotaya döndü. Yola çıkıyoruz!");
    }
}
