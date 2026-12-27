using IronCaravan.Simulation;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Manevra sahası akışı (demo 3.6): vagonlar döner platformda ters çevrilir → oyuncu en ağır vagonu öne sürükler →
/// Oto Diz kalanını ağırdan hafife dizer → tren yola çıkar. Yolcu vagonu hep lokomotifin arkasında kalır.
/// </summary>
public class YardController : LevelController
{
    enum Step { Arriving, Aligning, OnTable, PullingAhead, Turning, Returning, Arranging, Sorting, Ready, Leaving, Done }

    [SerializeField] PrototypeTrain train;
    [SerializeField] OverviewCamera overview;
    [SerializeField] HintBox hint;
    [Tooltip("\"Manevra Sahası\" yazısı")] [SerializeField] PlaceBanner banner;
    [SerializeField] Turntable turntable;
    [Tooltip("Yolcu vagonu dışındaki vagonlar")] [SerializeField] WagonDragger[] wagons;
    [Tooltip("wagons ile aynı sırada")] [SerializeField] WeightLabel[] labels;

    [Header("Hat (ray üzerinde metre)")]
    [SerializeField] Vector3 lineStart;
    [SerializeField] float lineLength = 900f;
    [SerializeField] float tableAt = 420f;
    [Tooltip("Yazı platforma kaç metre kala çıksın")] [SerializeField] float bannerLead = 60f;
    [Tooltip("Platform dönerken lokomotif kaç metre öne çekilsin")] [SerializeField] float pullLength = 12f;
    [SerializeField] float leaveLength = 70f;
    [SerializeField] float speed = 6f;
    [SerializeField] float acceleration = 3f;

    [Header("Ekran")]
    [SerializeField] Button turnButton;
    [SerializeField] Button sortButton;
    [SerializeField] Button departButton;
    [Tooltip("Vagon raydan bu kadar uzağa bırakılırsa eski yerine döner, metre")] [SerializeField] float dropRange = 7f;

    const float AlignTolerance = 0.05f;

    JourneyState state;
    TrainChain loose;        // platformda trenden ayrı duran vagonlar
    WagonDragger[] order;    // yolcu vagonunun arkasındakiler, önden arkaya
    Vector3[] slots;         // aynı sırada, vagonların duracağı yerler
    Step step;
    float coupledAt;         // lokomotifin vagonlara bağlı durduğu yer
    bool welcomed;

    WagonNode Passengers => state.Chain.First;

    void Awake()
    {
        var path = new RailPath(1, lineStart.x, lineStart.z, 1f, 0f);
        path.AddStraight(lineLength);
        train.SetTrack(path);
        train.Arrived += OnTrainStopped;
        turntable.Turned += OnTurned;
        turnButton.onClick.AddListener(BeginTurn);
        sortButton.onClick.AddListener(SortWagons);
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
        if (step == Step.Sorting && !AnyMoving()) FinishSorting();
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
                BeginArranging();
                break;
            case Step.Leaving:
                step = Step.Done;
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
        ReadOrder(loose.First);
        train.DriveTo(coupledAt, speed, acceleration, acceleration);
        hint.Show("Sıra ters döndü: en arkadaki vagon şimdi önde.");
    }

    void BeginArranging()
    {
        step = Step.Arranging;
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
        hint.Show("Pazar yokuşlu. En ağırı " + HeaviestName() + ": en öne sürükle.");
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
        if (node.Previous != front)
        {
            state.Chain.Remove(node);
            state.Chain.InsertAfter(front, node);
        }
        PlaceWagons(null);
        if (!CheckOrder() && !sortButton.gameObject.activeSelf)
            hint.Show("Olmadı. " + HeaviestName() + " en öne gelmeli, yeniden sürükle.");
    }

    /// <summary>En ağır vagon öndeyse Oto Diz açılır; hepsi sıralıysa tren hazırdır.</summary>
    bool CheckOrder()
    {
        if (state.Chain.IsSortedByWeight(Passengers.Next))
        {
            step = Step.Sorting; // son vagon yerine otursun, sonra yola çıkılır
            ShowButton(null);
            AllowDrag(false);
            return true;
        }
        AllowDrag(true);
        if (order[0].View.Node.Weight < HeaviestWeight()) return false;
        if (!sortButton.gameObject.activeSelf)
        {
            ShowButton(sortButton);
            hint.Show("Güzel! Kalanı Oto Diz ağırdan hafife dizsin.");
        }
        return true;
    }

    void SortWagons()
    {
        if (step != Step.Arranging || AnyHeld()) return;
        step = Step.Sorting;
        ShowButton(null);
        AllowDrag(false);
        TrainChain rest = state.Chain.SplitAfter(Passengers);
        rest.SortByWeight();
        state.Chain.Concat(rest);
        ReadOrder();
        PlaceWagons(null);
    }

    void FinishSorting()
    {
        step = Step.Ready;
        ShowButton(departButton);
        hint.Show("Vagonlar ağırdan hafife dizildi. Yola çık!");
    }

    void Depart()
    {
        if (step != Step.Ready) return;
        step = Step.Leaving;
        ShowButton(null);
        ShowLabels(false);
        foreach (WagonDragger wagon in order) train.AppendWagon(wagon.transform, wagon.View.Node.Length, true);
        overview.ReturnToTrain();
        train.DriveTo(coupledAt + leaveLength, speed, acceleration, acceleration);
        hint.Show("Tren hazır! Sıradaki durak: Pazar (yapım aşamasında).");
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
            // Öne geçen vagon üstten, geriye kayan raydan gider; Oto Diz'de çarpışmazlar.
            bool over = step == Step.Sorting && slots[i].x > position.x;
            wagon.Slider.MoveTo(slots[i], over);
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

    WagonDragger Heaviest()
    {
        WagonDragger best = order[0];
        foreach (WagonDragger wagon in order)
            if (wagon.View.Node.Weight > best.View.Node.Weight) best = wagon;
        return best;
    }

    float HeaviestWeight() => Heaviest().View.Node.Weight;
    string HeaviestName() => Heaviest().View.Definition.displayName;

    bool AnyMoving()
    {
        foreach (WagonDragger wagon in order)
            if (wagon.Slider.IsMoving) return true;
        return false;
    }

    bool AnyHeld()
    {
        foreach (WagonDragger wagon in order)
            if (wagon.IsHeld) return true;
        return false;
    }

    void AllowDrag(bool allowed)
    {
        foreach (WagonDragger wagon in order) wagon.CanDrag = allowed;
    }

    void ShowButton(Button button)
    {
        turnButton.gameObject.SetActive(button == turnButton);
        sortButton.gameObject.SetActive(button == sortButton);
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
