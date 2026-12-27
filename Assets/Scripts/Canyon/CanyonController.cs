using IronCaravan.Simulation;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Kanyon akışı (demo 3.4): tren uçurumda durur → oyuncu ray döşer → tren dener.
/// Yol kopuksa geri döner, tamamsa karşıya geçer ve yıldız verilir.
/// </summary>
public class CanyonController : LevelController
{
    enum Step { Arriving, Building, Testing, AtBreak, Returning, Crossing, Done, Leaving, Left }

    [SerializeField] CanyonDefinition canyon;
    [SerializeField] PrototypeTrain train;
    [SerializeField] OverviewCamera overview;
    [SerializeField] HintBox hint;
    [Tooltip("Kanyon geçilince Bozkır'a geçiş")] [SerializeField] JourneyFlow journey;
    [Tooltip("Kare numarası sırasıyla: alt satırdan başla, soldan sağa")] [SerializeField] TrackCellView[] cells;

    [Header("Hat")]
    [Tooltip("Izgaranın sol alt köşesi")] [SerializeField] Vector3 gridCorner;
    [SerializeField] float cellSize = 12f;
    [Tooltip("Izgaradan önceki ve sonraki düz rayın uzunluğu")] [SerializeField] float bankLength = 150f;
    [Tooltip("Lokomotifin ortası rayın ucundan kaç metre geride dursun")] [SerializeField] float noseMargin = 5f;
    [Tooltip("Tren karşıda kaç metre ilerleyip dursun")] [SerializeField] float exitLength = 32f;
    [Tooltip("Devam'a basınca kaç metre gidilince Bozkır sahnesine geçilsin (kanyon ekrandan çıkmış olmalı)")] [SerializeField] float leaveLength = 165f;
    [SerializeField] float leaveSpeed = 14f;
    [SerializeField] float speed = 8f;
    [SerializeField] float acceleration = 3f;
    [SerializeField] float braking = 4f;
    [Tooltip("Kopuk yerde bekleme, saniye")] [SerializeField] float breakPause = 1.2f;

    [Header("Ekran")]
    [SerializeField] GameObject buildPanel;
    [SerializeField] Button straightButton, curveButton, eraseButton;
    [SerializeField] Text straightText, curveText;
    [SerializeField] Button undoButton, redoButton, sendButton;
    [SerializeField] CanyonResultPanel resultPanel;
    [SerializeField] Color toolColor = new Color(0.36f, 0.25f, 0.15f);
    [SerializeField] Color selectedColor = new Color(0.62f, 0.14f, 0.10f);

    const int East = 1;

    JourneyState state;
    TrackGrid grid;
    TrackEditHistory history;
    int[] exits;
    TrackPieceType tool = TrackPieceType.Straight; // None: sil
    Step step;
    float returnTime, finishDistance;
    int breakCell = -1;
    bool taughtRotate, taughtUndo, taughtSend;

    float EdgeStop => bankLength - noseMargin;

    void Awake()
    {
        grid = canyon.CreateGrid();
        history = new TrackEditHistory(grid);
        exits = new int[grid.CellCount];
        train.SetTrack(BuildPath(0));
        train.Arrived += OnTrainStopped;
        foreach (TrackCellView cell in cells) cell.Tapped += OnCellTapped;
        straightButton.onClick.AddListener(() => SelectTool(TrackPieceType.Straight));
        curveButton.onClick.AddListener(() => SelectTool(TrackPieceType.Curve));
        eraseButton.onClick.AddListener(() => SelectTool(TrackPieceType.None));
        undoButton.onClick.AddListener(UndoEdit);
        redoButton.onClick.AddListener(RedoEdit);
        sendButton.onClick.AddListener(SendTrain);
        resultPanel.Continued.AddListener(LeaveCanyon);
    }

    void OnDestroy()
    {
        if (train != null) train.Arrived -= OnTrainStopped;
    }

    public override void Prepare(JourneyState journey)
    {
        state = journey;
        hint.Show("Kanyon göründü...");
    }

    void Update()
    {
        if (step == Step.Leaving && train.Distance >= finishDistance + leaveLength)
        {
            step = Step.Left;
            journey.Travel(state);
        }
        if (step != Step.AtBreak || Time.time < returnTime) return;
        step = Step.Returning;
        train.DriveTo(EdgeStop, speed, acceleration, braking);
    }

    void OnTrainStopped()
    {
        switch (step)
        {
            case Step.Arriving:
                overview.ShowOverview();
                hint.Show("Köprü yıkık! Parça seç, sonra bir kareye dokun.");
                BeginBuilding();
                break;
            case Step.Testing:
                step = Step.AtBreak;
                returnTime = Time.time + breakPause;
                ShowBreak();
                break;
            case Step.Returning:
                BeginBuilding();
                ShowBreak();
                break;
            case Step.Crossing:
                Finish();
                break;
        }
    }

    void BeginBuilding()
    {
        step = Step.Building;
        buildPanel.SetActive(true);
        Refresh();
    }

    void SelectTool(TrackPieceType type)
    {
        tool = type;
        Refresh();
    }

    void OnCellTapped(TrackCellView view)
    {
        if (step != Step.Building) return;
        int cell = System.Array.IndexOf(cells, view);
        TrackPiece piece = grid[cell];

        if (grid.IsBlocked(cell)) hint.Show("Burada kaya var, ray döşenmez.");
        else if (tool == TrackPieceType.None)
        {
            if (piece.Type != TrackPieceType.None) Edit(new RemovePiece(cell));
        }
        else if (piece.Type == tool)
        {
            Edit(new RotatePiece(cell));
            Teach(ref taughtUndo, "Yanlış mı oldu? Geri Al son hamleyi siler, Yinele geri getirir.");
        }
        else if (grid.Remaining(tool) == 0) hint.Show("Bu parçadan kalmadı. Fazlasını Sil ile kaldır.");
        else
        {
            Edit(new PlacePiece(cell, tool));
            Teach(ref taughtRotate, "Aynı kareye tekrar dokunursan parça döner.");
        }
    }

    void Edit(ITrackCommand command)
    {
        history.Execute(command);
        GameAudio.Play(GameSound.RayKoy);
        Refresh();
    }

    void UndoEdit()
    {
        if (step != Step.Building || !history.Undo()) return;
        Refresh();
        Teach(ref taughtSend, "İki yakayı bağla, Treni Gönder'e bas. Az parça, çok yıldız!");
    }

    void RedoEdit()
    {
        if (step == Step.Building && history.Redo()) Refresh();
    }

    void Teach(ref bool taught, string message)
    {
        if (taught) return;
        taught = true;
        hint.Show(message);
    }

    void SendTrain()
    {
        if (step != Step.Building) return;
        int count = grid.Trace(exits, out bool complete, out breakCell);
        if (count == 0)
        {
            ShowBreak();
            return;
        }

        RailPath path = BuildPath(count);
        train.SetTrack(path);
        buildPanel.SetActive(false);
        step = complete ? Step.Crossing : Step.Testing;
        finishDistance = path.Length + exitLength;
        hint.Show(complete ? "Köprü sağlam, geçiyoruz!" : "Tren yolu deniyor...");
        train.DriveTo(complete ? finishDistance : path.Length - noseMargin, speed, acceleration, braking);
    }

    void ShowBreak()
    {
        if (breakCell >= 0) cells[breakCell].ShowBreak(true);
        hint.Show(breakCell >= 0 ? "Yol burada kopuk. Düzeltip yeniden dene." : "Bu yol karşıya çıkmıyor. Düzeltip yeniden dene.");
    }

    /// <summary>Uçuruma kadar olan düz ray + izlenen parçalar. Son virajın yönü düz devam eder.</summary>
    RailPath BuildPath(int pieceCount)
    {
        float z = gridCorner.z + (canyon.entryRow + 0.5f) * cellSize;
        var path = new RailPath(pieceCount + 1, gridCorner.x - bankLength, z, 1f, 0f);
        path.AddStraight(bankLength);
        int heading = East;
        for (int i = 0; i < pieceCount; i++)
        {
            if (exits[i] == heading) path.AddStraight(cellSize);
            else path.AddTurn(exits[i] == (heading + 3) % 4, cellSize * 0.5f);
            heading = exits[i];
        }
        return path;
    }

    void Finish()
    {
        step = Step.Done;
        int stars = StarRating.Rate(grid.PlacedCount, canyon.bestPieceCount, canyon.piecesPerLostStar);
        int reward = stars * canyon.moneyPerStar;
        state.Wallet.Earn(reward);
        state.CanyonReward += reward;
        hint.Hide();
        journey.Preload(); // tren dururken: hazırlık bir kareyi uzatır, giderken takılma gibi görünür
        overview.ReturnToTrain();
        resultPanel.Show(stars, grid.PlacedCount, reward);
    }

    void LeaveCanyon()
    {
        resultPanel.gameObject.SetActive(false);
        step = Step.Leaving;
        GameAudio.Play(GameSound.Duduk);
        // Hedef uzakta: sahne değişirken tren hâlâ gidiyor olur.
        train.DriveTo(finishDistance + leaveLength * 3f, leaveSpeed, acceleration, braking);
        hint.Show("Kanyon geçildi! Sıradaki durak: Bozkır.");
    }

    void Refresh()
    {
        for (int i = 0; i < cells.Length; i++)
        {
            cells[i].Show(grid[i]);
            cells[i].ShowBreak(false);
        }
        straightText.text = "Düz (" + grid.Remaining(TrackPieceType.Straight) + ")";
        curveText.text = "Viraj (" + grid.Remaining(TrackPieceType.Curve) + ")";
        straightButton.image.color = tool == TrackPieceType.Straight ? selectedColor : toolColor;
        curveButton.image.color = tool == TrackPieceType.Curve ? selectedColor : toolColor;
        eraseButton.image.color = tool == TrackPieceType.None ? selectedColor : toolColor;
        undoButton.interactable = history.CanUndo;
        redoButton.interactable = history.CanRedo;
    }
}
