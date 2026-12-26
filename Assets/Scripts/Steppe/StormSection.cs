using IronCaravan.Simulation;
using UnityEngine;

/// <summary>
/// Bozkır'ın ikinci yarısı: fırtına çıkar → yol ayrımında rota seçilir → raya kaya yuvarlanır →
/// kaza olursa Zaman Pusulası geri sarar → hattın sonu.
/// </summary>
public class StormSection : MonoBehaviour
{
    enum Step { Idle, Calm, ToSwitch, Stopping, Choosing, Riding, Crashed, Done }
    enum StormEvent { Start, Lightning, RockRolls }

    [SerializeField] SteppeDefinition steppe;
    [SerializeField] PrototypeTrain train;
    [SerializeField] HintBox hint;
    [SerializeField] ThrottleLever lever;
    [SerializeField] StormView view;
    [SerializeField] PrototypeFollowCamera followCamera;
    [Tooltip("Yol seçilince kamera kaç metre ileri baksın (kaya görünsün)")] [SerializeField] float lookAhead = 16f;
    [SerializeField] RockView rockView;
    [SerializeField] StormMapPanel mapPanel;
    [SerializeField] LevelFailedPanel failedPanel;

    [Header("Hat (ray üzerinde metre)")]
    [SerializeField] float switchAt = 960f;
    [Tooltip("Tren makastan kaç metre önce dursun")] [SerializeField] float stopBeforeSwitch = 15f;
    [Tooltip("Durağa kaç metre kala tren kendisi yavaşlasın")] [SerializeField] float brakeLength = 45f;
    [Tooltip("Kaya makastan kaç metre sonra rayı kapatsın")] [SerializeField] float rockAt = 165f;
    [SerializeField] float finishAt = 1240f;

    [Header("Eski maden yolu")]
    [Tooltip("Makasın bu yola bağlandığı ray; yalnızca yol seçilince görünür")] [SerializeField] GameObject sideLink;
    [SerializeField] float sideRadius = 60f;
    [Tooltip("Derece")] [SerializeField] float sideAngle = 20f;
    [SerializeField] float sideStraight = 30f;

    const float NoseOffset = 3.2f; // lokomotifin merkezinden burnuna
    const float SafeGap = 12f;     // geri sarma en az buraya kadar sürer

    readonly EventScheduler<StormEvent> events = new EventScheduler<StormEvent>();
    readonly TimeCompass compass = new TimeCompass();
    Vector3 lineStart;
    RockFall rock;
    Step step;
    bool rollPlanned, rewinding;

    /// <summary>Yol seçilmeden buradan ileri gidilmez.</summary>
    public float SwitchStop => switchAt - stopBeforeSwitch;

    void Awake()
    {
        sideLink.SetActive(false);
        mapPanel.Chosen += TakeRoute;
        train.Arrived += OpenMap;
    }

    void OnDestroy()
    {
        if (train != null) train.Arrived -= OpenMap;
    }

    public void Begin(Vector3 trackStart)
    {
        lineStart = trackStart;
        rock = new RockFall(switchAt + rockAt, steppe.rockWarnDistance, train.Braking);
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
            case StormEvent.RockRolls:
                rock.RollAside();
                hint.Show("Yol açıldı, devam et!");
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
        mapPanel.Open(steppe);
    }

    void TakeRoute(bool stormLine)
    {
        if (step != Step.Choosing) return;
        step = Step.Riding;
        if (stormLine) train.TopSpeed = steppe.stormTopSpeed;
        else train.SetTrack(BuildSidePath());
        sideLink.SetActive(!stormLine);
        train.SetLimits(SwitchStop, finishAt + 40f);
        followCamera.LookAhead(lookAhead);
        rockView.Place(train.PointAt(rock.Position));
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
        bool crashed = rock.Tick(deltaTime, train.Distance + NoseOffset, train.Speed);
        compass.Record(deltaTime, new TimeSnapshot(train.Distance, rock.State, rock.Age));
        rockView.Refresh(rock, train);
        if (crashed)
        {
            Crash();
            return;
        }
        // İlkinde uyarı yok: oyuncu kayayı tepede görür. Yeri biliniyorsa yuvarlanmaya başlarken uyarır.
        if (rock.State != before && rock.State == (rock.Known ? RockState.Coming : RockState.Blocking))
            hint.Show("Kaya yola yuvarlandı! Fren yap!");
        if (rock.State == RockState.Blocking && train.Speed == 0f && !rollPlanned)
        {
            rollPlanned = true;
            events.Schedule(steppe.rockClearDelay, StormEvent.RockRolls);
            hint.Show("Tam zamanında! Bekle, kaya yuvarlanıyor.");
        }
        if (train.Distance < finishAt) return;
        step = Step.Done;
        hint.Show("Bozkır geçildi! Sıradaki durak: Manevra (yapım aşamasında).");
    }

    void Crash()
    {
        step = Step.Crashed;
        rewinding = false;
        rock.Reveal();
        train.StopAt(train.Distance);
        train.ControlsEnabled = false;
        lever.gameObject.SetActive(false);
        // Bekleyen kaya olayı, geri sarılan zamanda artık olmamış sayılır.
        events.Clear();
        events.Schedule(steppe.lightningInterval, StormEvent.Lightning);
        hint.Show("Zaman Pusulası'na basılı tut, zaman geri aksın.");
        failedPanel.Open("Tren kayaya çarptı.");
    }

    void UpdateRewind(float deltaTime)
    {
        if (failedPanel.RewindHeld)
        {
            rewinding = true;
            if (!compass.Rewind(deltaTime * steppe.rewindSpeed, out TimeSnapshot moment)) return;
            train.StopAt(moment.TrainDistance);
            rock.Restore(moment.Rock, moment.RockAge);
            rockView.Refresh(rock, train);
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
        rollPlanned = false;
        failedPanel.Close();
        GiveControls("Kaya yuvarlanacak! Kırmızı işaretten önce dur.");
    }

    void GiveControls(string message)
    {
        train.ControlsEnabled = true;
        lever.gameObject.SetActive(true);
        hint.Show(message);
    }
}
