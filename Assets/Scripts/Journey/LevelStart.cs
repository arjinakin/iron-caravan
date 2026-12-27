using IronCaravan.Simulation;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>Bölüm başlangıcı: atölyede kurulan treni dizer ve durağa getirir.</summary>
public class LevelStart : MonoBehaviour
{
    [SerializeField] PrototypeTrain train;
    [SerializeField] PrototypeFollowCamera followCamera;
    [SerializeField] WagonView[] wagons;
    [FormerlySerializedAs("station")] [SerializeField] LevelController level;

    [Header("Durağa varış")]
    [Tooltip("Lokomotifin duracağı yer, ray üzerinde metre")] [SerializeField] float stopDistance = 35f;
    [Tooltip("Tren duraktan kaç metre önce başlasın")] [SerializeField] float approachLength = 70f;
    [SerializeField] float approachSpeed = 10f;
    [SerializeField] float approachBraking = 2f;

    [Header("Sahne doğrudan Play ile açılırsa")]
    [SerializeField] int testMoney = 0;

    bool begun;

    void Start()
    {
        if (begun) return;
        JourneyState state = CreateTestState();
        level.FillTestState(state);
        Begin(state);
    }

    /// <param name="handoff">Yükleme ekranı olmadan gelindiyse önceki sahnenin görüntüsü</param>
    public void Begin(JourneyState state, SceneHandoff? handoff = null)
    {
        begun = true;
        train.ClearWagons();
        foreach (WagonView wagon in wagons) wagon.gameObject.SetActive(false);
        for (WagonNode node = state.Chain.First; node != null; node = node.Next)
        {
            WagonView view = FindView(node.Id);
            view.Bind(node);
            view.gameObject.SetActive(true);
            train.AppendWagon(view.transform, node.Length, node.Turned);
        }
        train.SetLoad(train.EngineWeight + state.Chain.TotalWeight);
        train.ArriveAt(stopDistance, approachLength, approachSpeed, approachBraking, handoff?.TrainSpeed);
        if (handoff.HasValue) followCamera.Resume(handoff.Value.Camera);
        else followCamera.SnapToTarget();
        level.Prepare(state);
    }

    /// <summary>Atölyeden gelinmediyse bütün vagonlar takılı bir tren kurar.</summary>
    JourneyState CreateTestState()
    {
        var chain = new TrainChain();
        foreach (WagonView wagon in wagons) chain.AddLast(wagon.Node);
        return new JourneyState(new Wallet(testMoney), chain,
            WagonView.SumAttached(wagons, false), WagonView.SumAttached(wagons, true));
    }

    WagonView FindView(string id)
    {
        foreach (WagonView wagon in wagons)
            if (wagon.Definition.id == id) return wagon;
        throw new MissingReferenceException("Bu bölümde vagon modeli yok: " + id);
    }
}
