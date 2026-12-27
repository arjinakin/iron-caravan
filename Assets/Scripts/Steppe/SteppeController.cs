using IronCaravan.Simulation;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Bozkır akışı (demo 3.5): savunmasız ilk saldırı → kopan vagonları geri bağla →
/// karakolda taret vagonunu tak → ikinci saldırıda taret kendisi ateş eder → fırtına (StormSection).
/// </summary>
public class SteppeController : LevelController
{
    enum Step { Arriving, Riding, FirstRaid, ToOutpost, AtOutpost, Attaching, WithTurret, SecondRaid, ToStorm, Storm }

    [SerializeField] SteppeDefinition steppe;
    [SerializeField] PrototypeTrain train;
    [SerializeField] HintBox hint;
    [SerializeField] ThrottleLever lever;
    [SerializeField] RaidView raidView;
    [Tooltip("Haydutlar varken geniş açıya geçer")] [SerializeField] PrototypeFollowCamera followCamera;
    [Tooltip("Haydutlardan sonrası")] [SerializeField] StormSection storm;
    [Tooltip("\"Bozkır'a geldin\" yazısı")] [SerializeField] PlaceBanner banner;
    [Tooltip("Taret dahil, bu sahnedeki bütün vagonlar")] [SerializeField] WagonView[] wagons;

    [Header("Hat (ray üzerinde metre)")]
    [Tooltip("Hattın başladığı yer; hat +x yönünde düz gider")] [SerializeField] Vector3 lineStart;
    [SerializeField] float lineLength = 1200f;
    [Tooltip("Bozkır tabelasının yeri")] [SerializeField] float signAt = -62f;
    [SerializeField] float minDistance = -50f;
    [SerializeField] float firstRaidAt = 150f;
    [SerializeField] float outpostAt = 560f;
    [SerializeField] float stopTolerance = 3f;
    [SerializeField] float secondRaidAt = 620f;

    [Header("Karakol")]
    [SerializeField] WagonView turretWagon;
    [SerializeField] TurretView turretView;
    [SerializeField] GameObject stopLine;
    [SerializeField] Button attachButton;
    [Tooltip("Taretin yan raydan trenin arkasına kayma süresi, saniye")] [SerializeField] float attachTime = 1.2f;

    JourneyState state;
    Step step;
    BanditRaid raid;
    TurretLogic turret;
    LooseWagons loose;
    Vector3 turretParking;
    float attachAge;
    bool overshot, welcomed;

    void Awake()
    {
        var path = new RailPath(1, lineStart.x, lineStart.z, 1f, 0f);
        path.AddStraight(lineLength);
        train.SetTrack(path);
        turret = new TurretLogic(steppe.turretRange, steppe.turretReload, steppe.turretAim);
        turretParking = turretWagon.transform.position;
        attachButton.onClick.AddListener(BeginAttaching);
        attachButton.gameObject.SetActive(false);
        train.Arrived += BeginRiding;
    }

    void OnDestroy()
    {
        if (train != null) train.Arrived -= BeginRiding;
    }

    public override void Prepare(JourneyState journey)
    {
        state = journey;
        hint.Hide(); // ilk yazı tabelanın yanında çıkar
    }

    void BeginRiding()
    {
        if (step != Step.Arriving) return;
        step = Step.Riding;
        train.SetLimits(minDistance, ForwardLimit);
        train.ControlsEnabled = true;
        lever.gameObject.SetActive(true);
        hint.Show("Kolu it, bozkırı geç.");
    }

    /// <summary>Taret takılmadan karakol geçilmez.</summary>
    float ForwardLimit => step < Step.WithTurret ? outpostAt + stopTolerance * 3f : storm.SwitchStop;

    void Update()
    {
        float deltaTime = Time.deltaTime;
        if (!welcomed && train.Distance >= signAt)
        {
            welcomed = true;
            banner.Show();
        }
        if (loose != null) UpdateLoose(deltaTime);
        if (raid != null) UpdateRaid(deltaTime);
        followCamera.Wide = raid != null || loose != null;
        GameAudio.Loop(GameSound.Nal, raid != null);

        switch (step)
        {
            case Step.Riding:
                if (train.Distance >= firstRaidAt) BeginRaid(Step.FirstRaid, steppe.firstRaid, "Haydutlar geliyor!");
                break;
            case Step.ToOutpost:
                if (loose == null) CheckOutpostStop();
                break;
            case Step.Attaching:
                SlideTurret(deltaTime);
                break;
            case Step.WithTurret:
                if (train.Distance >= secondRaidAt)
                    BeginRaid(Step.SecondRaid, steppe.secondRaid, "Aynı haydutlar yine geliyor! Bu kez taretin var.");
                break;
            case Step.ToStorm:
                if (loose != null) return;
                step = Step.Storm;
                storm.Begin(lineStart, state);
                break;
        }
    }

    void BeginRaid(Step next, RaidSettings settings, string message)
    {
        step = next;
        raid = new BanditRaid(settings);
        raidView.Begin(raid, lineStart);
        hint.Show(message);
    }

    void UpdateRaid(float deltaTime)
    {
        float coupler = train.Distance - train.TailOffset;
        if (loose == null) coupler = train.Distance - train.OffsetOf(FindView(state.Chain.First).transform) - state.Chain.First.Length * 0.5f;
        bool cut = raid.Tick(deltaTime, train.Distance - train.TailOffset, coupler, loose == null);
        bool empty = raidView.Refresh(deltaTime);
        if (step == Step.SecondRaid) UpdateTurret(deltaTime);
        if (cut) CutTrain();
        if (!raid.IsOver || !empty) return;

        raid = null;
        if (step == Step.FirstRaid) step = Step.ToOutpost;
        else
        {
            step = Step.ToStorm;
            if (loose == null) hint.Show("Haydutlar bitti! Yola devam.");
        }
    }

    void UpdateTurret(float deltaTime)
    {
        float position = turretWagon.transform.position.x - lineStart.x;
        Bandit hit = turret.Tick(deltaTime, position, raid);
        if (hit != null) turretView.Fire(raidView.ChestOf(hit));
        else if (turret.Target != null) turretView.AimAt(raidView.ChestOf(turret.Target), deltaTime);
    }

    /// <summary>Haydut, yolcu vagonunun arkasındaki bağlantıyı kesti.</summary>
    void CutTrain()
    {
        TrainChain rest = state.Chain.SplitAfter(state.Chain.First);
        if (rest.Count == 0) return;
        var cars = new Transform[rest.Count];
        int i = 0;
        for (WagonNode node = rest.First; node != null; node = node.Next) cars[i++] = FindView(node).transform;
        loose = new LooseWagons(train, rest, cars);
        train.SetLoad(train.EngineWeight + state.Chain.TotalWeight);
        GameAudio.Play(GameSound.VagonKop);
        hint.Show("Vagonların koptu! Geri git ve bağla.");
    }

    void UpdateLoose(float deltaTime)
    {
        loose.Tick(deltaTime);
        train.SetLimits(loose.ContactDistance, ForwardLimit); // tren vagonların içinden geçemez
        if (!loose.Stopped || train.Distance > loose.ContactDistance + 0.05f) return;

        train.StopAt(loose.ContactDistance);
        loose.AttachTo(state.Chain);
        GameAudio.Play(GameSound.VagonBaglan);
        loose = null;
        train.SetLoad(train.EngineWeight + state.Chain.TotalWeight);
        train.SetLimits(minDistance, ForwardLimit);
        hint.Show(step <= Step.ToOutpost ? "Bağlandı! İlerideki karakolda, sarı çizgide dur." : "Bağlandı! Hızlan, taret korusun.");
    }

    void CheckOutpostStop()
    {
        if (train.Speed != 0f) return;
        if (train.Distance > outpostAt + stopTolerance && !overshot)
        {
            overshot = true;
            hint.Show("Çizgiyi geçtin. Kolu aşağı çekip biraz geri gel.");
        }
        if (Mathf.Abs(train.Distance - outpostAt) > stopTolerance) return;
        step = Step.AtOutpost;
        train.ControlsEnabled = false;
        lever.gameObject.SetActive(false);
        stopLine.SetActive(false);
        attachButton.gameObject.SetActive(true);
        hint.Show("Eski bir taret vagonu! Haydutları görünce kendisi ateş eder.");
    }

    void BeginAttaching()
    {
        if (step != Step.AtOutpost) return;
        step = Step.Attaching;
        attachButton.gameObject.SetActive(false);
    }

    void SlideTurret(float deltaTime)
    {
        attachAge += deltaTime;
        float distance = train.Distance - train.NextWagonOffset(turretWagon.Node.Length);
        Vector3 target = lineStart + Vector3.right * distance;
        turretWagon.transform.position = Vector3.Lerp(turretParking, target, Mathf.SmoothStep(0f, 1f, attachAge / attachTime));
        if (attachAge < attachTime) return;

        state.Chain.AddLast(turretWagon.Node);
        GameAudio.Play(GameSound.VagonBaglan);
        train.AppendWagon(turretWagon.transform, turretWagon.Node.Length);
        train.SetLoad(train.EngineWeight + state.Chain.TotalWeight);
        step = Step.WithTurret;
        train.SetLimits(minDistance, ForwardLimit);
        train.ControlsEnabled = true;
        lever.gameObject.SetActive(true);
        hint.Show("Taret takıldı. Yola devam!");
    }

    WagonView FindView(WagonNode node)
    {
        foreach (WagonView wagon in wagons)
            if (wagon.Definition.id == node.Id) return wagon;
        throw new MissingReferenceException("Bu bölümde vagon modeli yok: " + node.Id);
    }
}
