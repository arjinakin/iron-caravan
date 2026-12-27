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

    [Tooltip("\"Tuzkaya İstasyonu'na geldin\" yazısı")] [SerializeField] PlaceBanner banner;
    [Tooltip("Tabelanın yeri, ray üzerinde metre")] [SerializeField] float signAt = 158f;

    [Header("Çıkış")]
    [SerializeField] StationTrack track;
    [Tooltip("Tren kaç metre gidince kanyon sahnesine geçilsin (istasyon ekrandan çıkmış, ray düzelmiş olmalı)")] [SerializeField] float departLength = 55f;
    [SerializeField] float departSpeed = 12f;
    [SerializeField] float departAcceleration = 3f;

    [Header("Peron")]
    [SerializeField] GameObject platformPanel;
    [SerializeField] Button boardButton;
    [SerializeField] Text seatText;
    [SerializeField] PassengerRow[] rows;
    [Tooltip("İstasyon tanımındaki yolcu sırasıyla, sonuncusu özel yolcu")] [SerializeField] PassengerFigure[] figures;
    [SerializeField] Transform queueFront;
    [SerializeField] Vector3 queueSpacing = new Vector3(-1.8f, 0f, 0f);
    [SerializeField] Transform entrance;
    [Tooltip("Perona giren iki yolcu arası, saniye")] [SerializeField] float arrivalGap = 0.5f;
    [SerializeField] Transform trainDoor;
    [Tooltip("İki biniş arasındaki en kısa süre, saniye")] [SerializeField] float boardingTime = 1f;

    [Header("Diğer ekranlar")]
    [SerializeField] CargoPanel cargoPanel;
    [SerializeField] TelegraphPanel telegraph;
    [SerializeField] RouteMapScreen routeMap;

    readonly PlatformQueue platform = new PlatformQueue();
    readonly List<Passenger> waiting = new List<Passenger>();
    readonly Dictionary<Passenger, PassengerFigure> figureOf = new Dictionary<Passenger, PassengerFigure>();
    PassengerFigure boarding; // şu an kapıya yürüyen
    JourneyState state;
    Step step;
    int fares, boarded;
    float travelDistance;
    float nextBoarding;
    bool welcomed;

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
        hint.Show(station.displayName + " göründü...");
    }

    void Update()
    {
        if (!welcomed && train.Distance >= signAt)
        {
            welcomed = true;
            banner.Show();
        }
        if (step == Step.Departing && train.Distance >= travelDistance)
        {
            step = Step.Done;
            journey.Travel(state);
        }
        if (step != Step.Boarding) return;

        if (platform.Tick(Time.deltaTime)) RemoveLeavers();
        if (boarding != null && !boarding.gameObject.activeSelf)
        {
            boarding = null;
            MoveQueue(); // öndeki vagona girdi, sıra ilerler
        }
        bool ready = boarding == null && Time.time >= nextBoarding;
        bool full = boarded >= state.Seats;
        boardButton.interactable = ready && !full && platform.WaitingCount > 0 && figureOf[waiting[0]].IsWaiting;
        if (!full && platform.WaitingCount > 0) return;
        if (ready) BeginLoading();
    }

    void BeginBoarding()
    {
        step = Step.Boarding;
        boardButton.interactable = false; // ilk yolcu sıranın başına gelince açılır
        platformPanel.SetActive(true);
        for (int i = 0; i < station.passengers.Length; i++) Arrive(station.passengers[i], figures[i], false);
        Arrive(station.vip, figures[station.passengers.Length], true);
        for (int i = 0; i < waiting.Count; i++) figureOf[waiting[i]].Appear(entrance.position, i * arrivalGap);
        RefreshQueue();
        hint.Show("İlk gelen ilk biner. " + station.vip.name + " özel yolcu, sıranın önüne geçer.");
    }

    void Arrive(StationDefinition.PassengerEntry entry, PassengerFigure figure, bool isVip)
    {
        Passenger passenger = entry.Create(isVip);
        platform.Arrive(passenger);
        waiting.Insert(isVip ? 0 : waiting.Count, passenger);
        figureOf[passenger] = figure;
    }

    void BoardNext()
    {
        Passenger passenger = platform.BoardNext();
        if (passenger == null) return;
        nextBoarding = Time.time + boardingTime;
        fares += passenger.Fare;
        boarded++;
        state.Passengers.Enqueue(passenger);
        state.Wallet.Earn(passenger.Fare);
        state.Fares += passenger.Fare;
        GameAudio.Play(GameSound.Para);
        waiting.Remove(passenger);
        boarding = figureOf[passenger];
        boarding.WalkAwayTo(trainDoor.position);
        RefreshQueue();
    }

    void RemoveLeavers()
    {
        for (int i = waiting.Count - 1; i >= 0; i--)
        {
            Passenger passenger = waiting[i];
            if (passenger.State != PassengerState.Left) continue;
            waiting.RemoveAt(i);
            LeavePlatform(figureOf[passenger]);
            hint.Show(passenger.Name + " beklemekten sıkıldı ve gitti.");
        }
        RefreshQueue();
    }

    /// <summary>Sıranın içinden değil, yanından geçip gider.</summary>
    void LeavePlatform(PassengerFigure figure)
    {
        Vector3 aside = figure.transform.position;
        aside.z = entrance.position.z;
        figure.WalkAwayTo(aside, entrance.position);
    }

    void MoveQueue()
    {
        for (int i = 0; i < waiting.Count; i++) figureOf[waiting[i]].WalkTo(queueFront.position + queueSpacing * i);
    }

    void RefreshQueue()
    {
        if (boarding == null) MoveQueue();
        for (int i = 0; i < rows.Length; i++) rows[i].Show(i + 1, i < waiting.Count ? waiting[i] : null);
        seatText.text = "Peron   ·   Koltuk " + boarded + " / " + state.Seats;
    }

    void BeginLoading()
    {
        step = Step.Loading;
        platformPanel.SetActive(false);
        foreach (Passenger passenger in waiting) LeavePlatform(figureOf[passenger]);
        var stocks = new GoodStack[station.stock.Length];
        for (int i = 0; i < stocks.Length; i++)
            stocks[i] = new GoodStack(station.stock[i].good.Create(), station.stock[i].amount);
        cargoPanel.Open(stocks, state.Wallet, state.Cargo);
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
        journey.Preload(); // tren dururken: hazırlık bir kareyi uzatır, giderken takılma gibi görünür
        routeMap.Open(state.Cargo.ExpectedProfit + fares);
    }

    void FinishStation(Route route)
    {
        step = Step.Departing;
        routeMap.gameObject.SetActive(false);
        track.SetSwitch(route.Stops[1]);
        GameAudio.Play(GameSound.Duduk);
        travelDistance = train.Distance + departLength;
        // Hedef uzakta: sahne değişirken tren hâlâ gidiyor olur.
        train.DriveTo(travelDistance + departLength * 2f, departSpeed, departAcceleration, departAcceleration);
        hint.Show("Makas seçtiğin rotaya döndü. Yola çıkıyoruz!");
    }
}
