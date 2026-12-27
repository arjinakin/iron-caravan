using IronCaravan.Simulation;
using UnityEngine;

/// <summary>
/// Bozkır'ın ikinci yarısı: fırtına çıkar → yol ayrımında rota seçilir → yüksekten düşen kaya rayı geçer →
/// kaza olursa Zaman Pusulası geri sarar → fırtına diner, tren Manevra'ya akar.
/// </summary>
public class StormSection : MonoBehaviour
{
    enum Step { Idle, Calm, ToSwitch, Stopping, Choosing, Riding, Crashed, Leaving, Left }
    enum StormEvent { Start, Lightning }

    [SerializeField] SteppeDefinition steppe;
    [SerializeField] PrototypeTrain train;
    [SerializeField] HintBox hint;
    [SerializeField] ThrottleLever lever;
    [SerializeField] StormView view;
    [SerializeField] PrototypeFollowCamera followCamera;
    [Tooltip("Yol seçilince kamera kaç metre ileri baksın (kaya görünsün)")] [SerializeField] float lookAhead = 14f;
    [SerializeField] RockView rockView;
    [Tooltip("Ekranın yanındaki \"kaya düşebilir\" uyarısı")] [SerializeField] GameObject rockWarning;
    [SerializeField] StormMapPanel mapPanel;
    [SerializeField] LevelFailedPanel failedPanel;

    [Header("Hat (ray üzerinde metre)")]
    [SerializeField] float switchAt = 960f;
    [Tooltip("Tren makastan kaç metre önce dursun")] [SerializeField] float stopBeforeSwitch = 15f;
    [Tooltip("Durağa kaç metre kala tren kendisi yavaşlasın")] [SerializeField] float brakeLength = 45f;
    [Tooltip("Kaya makastan kaç metre sonra raydan geçsin")] [SerializeField] float rockAt = 165f;
    [SerializeField] float finishAt = 1240f;
    [Tooltip("Bitişten kaç metre sonra Manevra sahnesine geçilsin (fırtına dinmiş, kayalar ekrandan çıkmış olmalı)")] [SerializeField] float leaveLength = 160f;
    [SerializeField] float leaveSpeed = 14f;
    [Tooltip("Manevra'ya geçiş")] [SerializeField] JourneyFlow journey;

    [Header("Eski maden yolu")]
    [Tooltip("Makasın bu yola bağlandığı ray; yalnızca yol seçilince görünür")] [SerializeField] GameObject sideLink;
    [Tooltip("Yan yolun ucundaki tampon; tren bu yoldan geçecekse kalkar")] [SerializeField] GameObject sideBuffer;
    [Tooltip("Makasın yanındaki kol")] [SerializeField] SwingArm switchLever;
    [SerializeField] float sideRadius = 60f;
    [Tooltip("Derece")] [SerializeField] float sideAngle = 20f;
    [SerializeField] float sideStraight = 30f;

    const float NoseOffset = 3.2f; // lokomotifin merkezinden burnuna
    const float SafeGap = 28f;     // geri sarma en az buraya kadar sürer

    readonly EventScheduler<StormEvent> events = new EventScheduler<StormEvent>();
    readonly TimeCompass compass = new TimeCompass();
    JourneyState state;
    Vector3 lineStart;
    RockFall rock;
    Step step;
    bool rewinding;

    /// <summary>Yol seçilmeden buradan ileri gidilmez.</summary>
    public float SwitchStop => switchAt - stopBeforeSwitch;

    void Awake()
    {
        sideLink.SetActive(false);
        rockWarning.SetActive(false);
        mapPanel.Chosen += TakeRoute;
        train.Arrived += OpenMap;
    }

    void OnDestroy()
    {
        if (train != null) train.Arrived -= OpenMap;
    }

    public void Begin(Vector3 trackStart, JourneyState journeyState)
    {
        state = journeyState;
        lineStart = trackStart;
        rock = new RockFall(switchAt + rockAt, steppe.rockStopDistance);
        step = Step.Calm;
        events.Schedule(steppe.stormDelay, StormEvent.Start);
    }

    void Update()
    {
        if (step == Step.Idle) return;
        float deltaTime = Time.deltaTime;
        events.Advance(deltaTime);
        while (events.TryTake(out StormEvent next)) Handle(next);

        if (step == Step.ToSwitch && train.Distance >= SwitchStop - brakeLength) StopAtSwitch();
        else if (step == Step.Riding) Ride(deltaTime);
        else if (step == Step.Crashed) UpdateRewind(deltaTime);
        else if (step == Step.Leaving && train.Distance >= finishAt + leaveLength)
        {
            step = Step.Left;
            journey.Travel(state);
        }
    }

    void Handle(StormEvent next)
    {
        switch (next)
        {
            case StormEvent.Start:
                step = Step.ToSwitch;
                view.Begin();
                events.Schedule(steppe.lightningInterval * 0.5f, StormEvent.Lightning);
                hint.Show("Fırtına başladı! İleride yol ayrımı var.");
                break;
            case StormEvent.Lightning:
                view.Flash();
                events.Schedule(steppe.lightningInterval, StormEvent.Lightning);
                break;
        }
    }

    void StopAtSwitch()
    {
        step = Step.Stopping;
        lever.gameObject.SetActive(false);
        train.DriveTo(SwitchStop, train.TopSpeed, 3f, 3f);
    }

    void OpenMap()
    {
        if (step != Step.Stopping) return;
        step = Step.Choosing;
        hint.Show("Fırtına ana hattı yavaşlattı. Yeni yolunu seç.");
        journey.Preload(); // tren dururken: hazırlık bir kareyi uzatır, giderken takılma gibi görünür
        mapPanel.Open(steppe);
    }

    void TakeRoute(bool stormLine)
    {
        if (step != Step.Choosing) return;
        step = Step.Riding;
        if (stormLine) train.TopSpeed = steppe.stormTopSpeed;
        else train.SetTrack(BuildSidePath());
        sideLink.SetActive(!stormLine);
        sideBuffer.SetActive(stormLine);
        switchLever.Throw(!stormLine);
        train.SetLimits(SwitchStop, finishAt + 40f);
        followCamera.LookAhead(lookAhead);
        rockView.Place(rock, train);
        GiveControls(stormLine ? "Ana hat fırtınalı, tren yavaş gidiyor." : "Makas eski maden yoluna döndü. Devam!");
    }

    RailPath BuildSidePath()
    {
        float angle = sideAngle * Mathf.Deg2Rad;
        var path = new RailPath(4, lineStart.x, lineStart.z, 1f, 0f);
        path.AddStraight(switchAt);
        path.AddTurn(true, sideRadius, angle);
        path.AddStraight(sideStraight);
        path.AddTurn(false, sideRadius, angle);
        return path;
    }

    void Ride(float deltaTime)
    {
        RockState before = rock.State;
        float ageBefore = rock.Age;
        bool wasCrossed = rock.Crossed;
        float nose = train.Distance + NoseOffset;
        bool crashed = rock.Tick(deltaTime, train.Distance - train.TailOffset, nose, train.Speed);
        compass.Record(deltaTime, new TimeSnapshot(train.Distance, rock.State, rock.Age));
        rockView.Refresh(rock);
        PlayRock(before, ageBefore);
        if (crashed)
        {
            Crash();
            return;
        }
        bool warn = !rock.Crossed && rock.GapTo(nose) <= steppe.rockWarnDistance;
        if (rockWarning.activeSelf != warn) rockWarning.SetActive(warn);
        if (rock.State != before && rock.State == RockState.Falling)
            hint.Show(train.Speed == 0f ? "Kaya düşüyor! Bekle, önünden geçsin." : "Kaya düşüyor! Fren yap!");
        if (rock.Crossed && !wasCrossed)
        {
            hint.Show("Kaya geçti, yol açık. Devam et!");
            followCamera.LookAhead(0f);
        }
        if (train.Distance < finishAt) return;
        Leave();
    }

    void PlayRock(RockState before, float ageBefore)
    {
        if (rock.State != RockState.Falling) return;
        if (before != RockState.Falling) GameAudio.Play(GameSound.KayaDusus);
        else if (ageBefore < RockFall.ReachTime && rock.Age >= RockFall.ReachTime) GameAudio.Play(GameSound.KayaCarpma);
    }

    void Leave()
    {
        step = Step.Leaving;
        events.Clear(); // şimşek de biter
        view.End();
        lever.gameObject.SetActive(false);
        // Hedef uzakta: sahne değişirken tren hâlâ gidiyor olur.
        train.TopSpeed = leaveSpeed;
        train.DriveTo(finishAt + leaveLength * 3f, leaveSpeed, 3f, 3f);
        hint.Show("Fırtına dindi, Bozkır geçildi! Sıradaki durak: Manevra.");
    }

    void Crash()
    {
        step = Step.Crashed;
        rewinding = false;
        rock.Reveal();
        rockWarning.SetActive(false);
        train.StopAt(train.Distance);
        GameAudio.Play(GameSound.Kaza);
        train.ControlsEnabled = false;
        lever.gameObject.SetActive(false);
        hint.Show("Zaman Pusulası'na basılı tut, zaman geri aksın.");
        failedPanel.Open("Tren kayaya çarptı.");
    }

    void UpdateRewind(float deltaTime)
    {
        GameAudio.Loop(GameSound.GeriSarma, failedPanel.RewindHeld && !compass.IsEmpty);
        if (failedPanel.RewindHeld)
        {
            rewinding = true;
            if (!compass.Rewind(deltaTime * steppe.rewindSpeed, out TimeSnapshot moment)) return;
            train.StopAt(moment.TrainDistance);
            rock.Restore(moment.Rock, moment.RockAge);
            rockView.Refresh(rock);
            return;
        }
        if (!rewinding) return;

        rewinding = false;
        bool farEnough = rock.State == RockState.Waiting && rock.GapTo(train.Distance + NoseOffset) >= SafeGap;
        if (!farEnough && !compass.IsEmpty)
        {
            hint.Show("Biraz daha basılı tut.");
            return;
        }
        step = Step.Riding;
        failedPanel.Close();
        GiveControls("Kaya düşecek! Kırmızı işaretten önce dur.");
    }

    void GiveControls(string message)
    {
        train.ControlsEnabled = true;
        lever.gameObject.SetActive(true);
        hint.Show(message);
    }
}
