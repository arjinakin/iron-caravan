using IronCaravan.Simulation;
using UnityEngine;

/// <summary>
/// Pazar akışı (demo 3.7): tren yokuşu çıkıp durur → yolcular biniş sırasıyla iner → mallar satılır → Deniz'in telgrafı gelir → sefer sonu.
/// </summary>
public class MarketController : LevelController
{
    enum Step { Arriving, Unloading, Selling, Telegraph, Done }

    [SerializeField] MarketDefinition market;
    [Tooltip("Yolcuların bindiği istasyon")] [SerializeField] StationDefinition origin;
    [SerializeField] PrototypeTrain train;
    [SerializeField] HintBox hint;
    [Tooltip("\"Pazar Kasabası\" yazısı")] [SerializeField] PlaceBanner banner;

    [Header("Hat (ray üzerinde metre)")]
    [SerializeField] Vector3 lineStart;
    [SerializeField] float lineLength = 1100f;
    [SerializeField] float hillStart = 490f;
    [SerializeField] float hillLength = 70f;
    [SerializeField] float hillHeight = 7f;

    [Header("Yolcular")]
    [Tooltip("İstasyon tanımındaki yolcu sırasıyla, sonuncusu özel yolcu")] [SerializeField] PassengerFigure[] figures;
    [SerializeField] Transform trainDoor;
    [SerializeField] Transform townGate;
    [Tooltip("İki iniş arasındaki süre, saniye")] [SerializeField] float exitTime = 0.9f;
    [Tooltip("Son yolcu indikten kaç saniye sonra tablo açılsın")] [SerializeField] float lastExitTime = 1.8f;

    [Header("Ekranlar")]
    [SerializeField] MarketPanel panel;
    [SerializeField] TelegraphPanel telegraph;
    [SerializeField] FinaleController finale;

    [Header("Sahne doğrudan Play ile açılırsa")]
    [SerializeField] StationDefinition.StockEntry[] testCargo;

    JourneyState state;
    Step step;
    float wait;
    bool welcomed;

    void Awake()
    {
        var path = new RailPath(1, lineStart.x, lineStart.z, 1f, 0f);
        path.AddStraight(lineLength);
        train.SetTrack(path);
        train.SetHill(new HillProfile(hillStart, hillLength, hillHeight));
        train.Arrived += OnTrainStopped;
        panel.Sold += OnSold;
        panel.Finished += BeginTelegraph;
        telegraph.Emptied += Finish;
    }

    void OnDestroy()
    {
        if (train != null) train.Arrived -= OnTrainStopped;
    }

    public override void Prepare(JourneyState journey)
    {
        state = journey;
        hint.Hide();
    }

    public override void FillTestState(JourneyState journey)
    {
        foreach (StationDefinition.StockEntry entry in testCargo)
        {
            TradeGood good = entry.good.Create();
            for (int i = 0; i < entry.amount && journey.Cargo.Fits(good); i++) journey.Cargo.Add(good);
        }
        journey.Passengers.Enqueue(origin.vip.Create(true));
        foreach (StationDefinition.PassengerEntry entry in origin.passengers) journey.Passengers.Enqueue(entry.Create(false));
    }

    void Update()
    {
        if (!welcomed && train.Distance >= hillStart + hillLength)
        {
            welcomed = true;
            banner.Show();
        }
        if (step != Step.Unloading) return;
        wait -= Time.deltaTime;
        if (wait > 0f) return;
        if (state.Passengers.Count > 0) LetOneOut();
        else BeginSelling();
    }

    void OnTrainStopped()
    {
        if (step != Step.Arriving) return;
        step = Step.Unloading;
        if (state.Passengers.Count > 0) hint.Show("Pazar'a geldik! Yolcular iniyor.");
    }

    void LetOneOut()
    {
        Passenger passenger = state.Passengers.Dequeue();
        PassengerFigure figure = FigureOf(passenger);
        figure.Appear(trainDoor.position);
        figure.WalkAwayTo(townGate.position);
        wait = state.Passengers.Count > 0 ? exitTime : lastExitTime;
    }

    PassengerFigure FigureOf(Passenger passenger)
    {
        for (int i = 0; i < origin.passengers.Length; i++)
            if (origin.passengers[i].name == passenger.Name) return figures[i];
        return figures[origin.passengers.Length];
    }

    void BeginSelling()
    {
        step = Step.Selling;
        var goods = new TradeGood[market.goods.Length];
        for (int i = 0; i < goods.Length; i++) goods[i] = market.goods[i].Create();
        panel.Open(goods, state.Wallet, state.Cargo);
        hint.Show(state.Cargo.Count > 0
            ? "Başlığa bas, tablo sıralansın. Mallarını Sat'la sat."
            : "Trende satılacak mal yok. Başlığa bas, tablo sıralansın.");
    }

    void OnSold(TradeGood good, int earned)
    {
        GameAudio.Play(GameSound.Para);
        hint.Show(good.Name + " satıldı: +$" + earned + (state.Cargo.Count == 0 ? ". Hepsi bitti, Bitir'e bas." : ""));
    }

    void BeginTelegraph()
    {
        if (step != Step.Selling) return;
        step = Step.Telegraph;
        panel.gameObject.SetActive(false);
        hint.Hide();
        telegraph.Receive(market.telegrams);
    }

    void Finish()
    {
        step = Step.Done;
        finale.Begin(state);
    }
}
