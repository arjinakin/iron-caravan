using IronCaravan.Simulation;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Manevra sahası akışı (demo 3.6): vagonlar döner platformda ters çevrilir → oyuncu vagonları sürükleyip
/// soldan sağa hafiften ağıra dizer → tren yola çıkar. Yolcu vagonu hep lokomotifin arkasında kalır.
/// </summary>
public class YardController : LevelController
{
    enum Step { Arriving, Aligning, OnTable, PullingAhead, Turning, Returning, Arranging, Settling, Ready, Leaving, Left }

    [SerializeField] PrototypeTrain train;
    [SerializeField] OverviewCamera overview;
    [SerializeField] HintBox hint;
    [Tooltip("\"Manevra Sahası\" yazısı")] [SerializeField] PlaceBanner banner;
    [SerializeField] Turntable turntable;
    [Tooltip("Tren yola çıkınca kolları kalkan semaforlar")] [SerializeField] SwingArm[] signals;
    [Tooltip("Yolcu vagonu dışındaki vagonlar")] [SerializeField] WagonDragger[] wagons;
    [Tooltip("wagons ile aynı sırada")] [SerializeField] WeightLabel[] labels;

    [Header("Hat (ray üzerinde metre)")]
    [SerializeField] Vector3 lineStart;
    [SerializeField] float lineLength = 900f;
    [SerializeField] float tableAt = 420f;
    [Tooltip("Yazı platforma kaç metre kala çıksın")] [SerializeField] float bannerLead = 60f;
    [Tooltip("Platform dönerken lokomotif kaç metre öne çekilsin")] [SerializeField] float pullLength = 12f;
    [Tooltip("Kaç metre gidince Pazar sahnesine geçilsin (saha ekrandan çıkmış olmalı)")] [SerializeField] float leaveLength = 190f;
    [SerializeField] float leaveSpeed = 14f;
    [Tooltip("Pazar'a geçiş")] [SerializeField] JourneyFlow journey;
    [SerializeField] float speed = 6f;
    [SerializeField] float acceleration = 3f;

    [Header("Ekran")]
    [SerializeField] Button turnButton;
    [SerializeField] Button departButton;
    [Tooltip("Vagon raydan bu kadar uzağa bırakılırsa eski yerine döner, metre")] [SerializeField] float dropRange = 7f;

    [Tooltip("Kaç yanlış denemeden sonra nasıl dizileceği yazılsın")] [SerializeField] int mistakesBeforeHint = 2;
    [Tooltip("\"Yanlış deneme\" yazısı kaç saniye dursun")] [SerializeField] float mistakeTime = 1.8f;

    const float AlignTolerance = 0.05f;

    JourneyState state;
    TrainChain loose;        // platformda trenden ayrı duran vagonlar
    WagonDragger[] order;    // yolcu vagonunun arkasındakiler, önden arkaya
    Vector3[] slots;         // aynı sırada, vagonların duracağı yerler
    Step step;
    float coupledAt;         // lokomotifin vagonlara bağlı durduğu yer
    bool welcomed;
    int mistakes;
    float guideIn;           // nasıl dizileceğini yazmaya kalan süre; 0 ise beklenmiyor
    TrainChain target;       // doğru dizilmiş kopya

    WagonNode Passengers => state.Chain.First;

    void Awake()
    {
        var path = new RailPath(1, lineStart.x, lineStart.z, 1f, 0f);
        path.AddStraight(lineLength);
        train.SetTrack(path);
        train.Arrived += OnTrainStopped;
        turntable.Turned += OnTurned;
        turnButton.onClick.AddListener(BeginTurn);
        departButton.onClick.AddListener(Depart);
        foreach (WagonDragger wagon in wagons)
        {
            wagon.Dragged += OnDragged;
            wagon.Dropped += OnDropped;
        }
        ShowButton(null);
        ShowLabels(false);
    }

    void OnDestroy()
    {
        if (train != null) train.Arrived -= OnTrainStopped;
    }

    public override void Prepare(JourneyState journey)
    {
        state = journey;
        hint.Hide();
        order = new WagonDragger[state.Chain.Count - 1];
        slots = new Vector3[order.Length];
        ReadOrder();
    }

    void Update()
    {
        if (!welcomed && train.Distance >= tableAt - bannerLead)
        {
            welcomed = true;
            banner.Show();
        }
        if (step == Step.Settling && !AnyMoving()) FinishArranging();
        if (step == Step.Leaving && train.Distance >= coupledAt + leaveLength)
        {
            step = Step.Left;
            journey.Travel(state);
        }
        if (step == Step.Arranging && guideIn > 0f)
        {
            guideIn -= Time.deltaTime;
            if (guideIn <= 0f) hint.Show("Vagonları soldan sağa küçükten büyüğe diz.");
        }
    }

    void OnTrainStopped()
    {
        switch (step)
        {
            case Step.Arriving:
            case Step.Aligning:
                // Vagon sayısı değişse de vagonların ortası platformun ortasına gelir.
                float target = tableAt + BlockCenterOffset();
                if (Mathf.Abs(train.Distance - target) > AlignTolerance)
                {
                    step = Step.Aligning;
                    train.DriveTo(target, speed, acceleration, acceleration);
                    return;
                }
                step = Step.OnTable;
                coupledAt = train.Distance;
                ShowButton(turnButton);
                hint.Show("Vagonlar döner platformda. Çevir, sıraları ters dönsün.");
                break;
            case Step.PullingAhead:
                step = Step.Turning;
                turntable.Turn(Cars());
                break;
            case Step.Returning:
                state.Chain.Concat(loose);
                GameAudio.Play(GameSound.VagonBaglan);
                BeginArranging();
                break;
        }
    }

    float BlockCenterOffset() =>
        (train.OffsetOf(order[0].transform) + train.OffsetOf(order[order.Length - 1].transform)) * 0.5f;

    void BeginTurn()
    {
        if (step != Step.OnTable) return;
        step = Step.PullingAhead;
        ShowButton(null);
        overview.ShowOverview(); // platformun dönüşü yukarıdan görünsün
        loose = state.Chain.SplitAfter(Passengers);
        train.DetachFrom(order[0].transform);
        train.DriveTo(coupledAt + pullLength, speed, acceleration, acceleration);
        hint.Show("Lokomotif vagonları bırakıp öne çekiliyor.");
    }

    void OnTurned()
    {
        step = Step.Returning;
        loose.Reverse();
        for (WagonNode node = loose.First; node != null; node = node.Next) node.Turned = !node.Turned;
        ReadOrder(loose.First);
        train.DriveTo(coupledAt, speed, acceleration, acceleration);
        hint.Show("Sıra ters döndü: en arkadaki vagon şimdi önde.");
    }

    void BeginArranging()
    {
        step = Step.Arranging;
        target = SortedCopy();
        // Dizme bitene kadar vagonları tren değil, saha taşır.
        float gap = train.NextWagonOffset(0f) - train.TailOffset;
        float offset = train.TailOffset;
        for (int i = 0; i < order.Length; i++)
        {
            float length = order[i].View.Node.Length;
            slots[i] = train.PointAt(coupledAt - offset - gap - length * 0.5f);
            offset += gap + length;
            order[i].transform.position = slots[i];
        }
        ShowLabels(true);
        hint.Show("Pazar yokuşlu, vagonları diz.");
        CheckOrder();
    }

    void OnDragged(WagonDragger wagon)
    {
        MoveInOrder(wagon, IsNearRail(wagon) ? NearestSlot(wagon.transform.position.x) : ChainIndex(wagon));
        PlaceWagons(wagon);
    }

    void OnDropped(WagonDragger wagon)
    {
        if (step != Step.Arranging) return;
        int index = System.Array.IndexOf(order, wagon);
        WagonNode node = wagon.View.Node;
        WagonNode front = index == 0 ? Passengers : order[index - 1].View.Node;
        bool moved = node.Previous != front;
        if (moved)
        {
            state.Chain.Remove(node);
            state.Chain.InsertAfter(front, node);
        }
        PlaceWagons(null);
        CheckOrder();
        if (!moved || step != Step.Arranging) return;
        hint.Show("Yanlış deneme, tekrar dene.");
        if (++mistakes >= mistakesBeforeHint) guideIn = mistakeTime;
    }

    /// <summary>En ağır önde, en hafif arkadaysa dizme biter; değilse oyuncu sürüklemeye devam eder.</summary>
    void CheckOrder()
    {
        bool sorted = MatchesTarget();
        AllowDrag(!sorted);
        if (sorted) step = Step.Settling; // son vagon yerine otursun, sonra yola çıkılır
    }

    /// <summary>Vagonların kopyasını ağırdan hafife dizer (bağlı listede merge sort, O(n log n)). Tren değişmez.</summary>
    TrainChain SortedCopy()
    {
        var copy = new TrainChain();
        for (WagonNode node = Passengers.Next; node != null; node = node.Next)
            copy.AddLast(new WagonNode(node.Id, node.Weight, node.Length));
        copy.SortByWeight();
        return copy;
    }

    /// <summary>Oyuncunun sırası doğru sırayla aynı mı? Eşit ağırlıktakiler yer değiştirebilir. O(n).</summary>
    bool MatchesTarget()
    {
        WagonNode node = Passengers.Next;
        for (WagonNode wanted = target.First; wanted != null; wanted = wanted.Next, node = node.Next)
            if (node.Weight != wanted.Weight) return false;
        return true;
    }

    void FinishArranging()
    {
        step = Step.Ready;
        GameAudio.Play(GameSound.VagonBaglan);
        journey.Preload(); // tren dururken: hazırlık bir kareyi uzatır, giderken takılma gibi görünür
        ShowButton(departButton);
        hint.Show("Vagonlar dizildi, en ağırı önde. Yola çık!");
    }

    void Depart()
    {
        if (step != Step.Ready) return;
        step = Step.Leaving;
        GameAudio.Play(GameSound.Duduk);
        foreach (SwingArm signal in signals) signal.Throw(true);
        ShowButton(null);
        ShowLabels(false);
        foreach (WagonDragger wagon in order) train.AppendWagon(wagon.transform, wagon.View.Node.Length, wagon.View.Node.Turned);
        overview.ReturnToTrain();
        // Hedef uzakta: sahne değişirken tren hâlâ gidiyor olur.
        train.DriveTo(coupledAt + leaveLength * 3f, leaveSpeed, acceleration, acceleration);
        hint.Show("Tren hazır! Sıradaki durak: Pazar.");
    }

    void ReadOrder() => ReadOrder(Passengers.Next);

    /// <summary>Vagon modellerini bağlı listedeki sıraya göre dizer.</summary>
    void ReadOrder(WagonNode node)
    {
        for (int i = 0; node != null; node = node.Next) order[i++] = FindWagon(node.Id);
    }

    void PlaceWagons(WagonDragger held)
    {
        for (int i = 0; i < order.Length; i++)
        {
            WagonDragger wagon = order[i];
            if (wagon == held) continue;
            Vector3 position = wagon.transform.position;
            if (!wagon.Slider.IsMoving && position == slots[i]) continue;
            wagon.Slider.MoveTo(slots[i]);
        }
    }

    void MoveInOrder(WagonDragger wagon, int target)
    {
        int index = System.Array.IndexOf(order, wagon);
        for (; index < target; index++) order[index] = order[index + 1];
        for (; index > target; index--) order[index] = order[index - 1];
        order[target] = wagon;
    }

    bool IsNearRail(WagonDragger wagon)
    {
        Vector3 position = wagon.transform.position;
        return Mathf.Abs(position.z - lineStart.z) <= dropRange
            && position.x <= slots[0].x + dropRange && position.x >= slots[slots.Length - 1].x - dropRange;
    }

    int NearestSlot(float x)
    {
        int best = 0;
        for (int i = 1; i < slots.Length; i++)
            if (Mathf.Abs(slots[i].x - x) < Mathf.Abs(slots[best].x - x)) best = i;
        return best;
    }

    int ChainIndex(WagonDragger wagon)
    {
        int index = 0;
        for (WagonNode node = wagon.View.Node.Previous; node != Passengers; node = node.Previous) index++;
        return index;
    }

    Transform[] Cars()
    {
        var cars = new Transform[order.Length];
        for (int i = 0; i < cars.Length; i++) cars[i] = order[i].transform;
        return cars;
    }

    bool AnyMoving()
    {
        foreach (WagonDragger wagon in order)
            if (wagon.Slider.IsMoving) return true;
        return false;
    }

    void AllowDrag(bool allowed)
    {
        foreach (WagonDragger wagon in order) wagon.CanDrag = allowed;
    }

    void ShowButton(Button button)
    {
        turnButton.gameObject.SetActive(button == turnButton);
        departButton.gameObject.SetActive(button == departButton);
    }

    void ShowLabels(bool visible)
    {
        for (int i = 0; i < labels.Length; i++)
            labels[i].gameObject.SetActive(visible && wagons[i].gameObject.activeSelf);
    }

    WagonDragger FindWagon(string id)
    {
        foreach (WagonDragger wagon in wagons)
            if (wagon.View.Definition.id == id) return wagon;
        throw new MissingReferenceException("Bu bölümde vagon modeli yok: " + id);
    }
}
