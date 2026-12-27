using IronCaravan.Simulation;
using UnityEngine;

/// <summary>
/// Sefer sonu (demo 3.8): kazanç, yıldızlar ve sıralama → açık vagon satın alınıp bağlanır → tren uzaklaşır, demo biter.
/// </summary>
public class FinaleController : MonoBehaviour
{
    enum Step { Waiting, Result, Offer, WagonComing, Coupled, Leaving, Ended }

    [SerializeField] FinaleDefinition finale;
    [SerializeField] PrototypeTrain train;
    [SerializeField] PrototypeFollowCamera followCamera;
    [SerializeField] HintBox hint;
    [SerializeField] JourneyResultPanel resultPanel;
    [SerializeField] WagonOfferPanel offerPanel;
    [SerializeField] EndingScreen ending;

    [Header("Gelen vagon")]
    [SerializeField] WagonView wagon;
    [Tooltip("Trenin arkasından kaç metre geriden gelsin")] [SerializeField] float comingLength = 45f;
    [SerializeField] float comingSpeed = 11f;
    [SerializeField] float comingBraking = 2.5f;
    [Tooltip("Bağlandıktan sonra bütün tren görünsün diye beklenen süre, saniye")] [SerializeField] float coupledTime = 2.5f;

    [Header("Bitiş")]
    [Tooltip("Trenin gideceği yol, metre; ray bundan uzun olmalı")] [SerializeField] float leaveLength = 130f;
    [SerializeField] float leaveSpeed = 14f;
    [SerializeField] float leaveAcceleration = 3f;
    [Tooltip("Tren kalktıktan kaç saniye sonra ekran kararsın")] [SerializeField] float fadeDelay = 4.5f;

    JourneyState state;
    Step step;
    StationApproach coming;
    float wagonDistance;
    float wait;

    void Awake()
    {
        resultPanel.Continued.AddListener(OpenOffer);
        offerPanel.BuyClicked.AddListener(Buy);
        offerPanel.SkipClicked.AddListener(Leave);
    }

    public void Begin(JourneyState journey)
    {
        if (step != Step.Waiting) return;
        step = Step.Result;
        state = journey;
        hint.Hide();
        var board = new Leaderboard(finale.CreateNames(), finale.driverCount, finale.minMoney, finale.maxMoney,
            finale.seed, finale.playerName, state.Earned);
        resultPanel.Show(state, StarRating.FromMoney(state.Earned, finale.twoStars, finale.threeStars), board);
    }

    void OpenOffer()
    {
        if (step != Step.Result) return;
        step = Step.Offer;
        resultPanel.gameObject.SetActive(false);
        offerPanel.Open(wagon.Definition.displayName, finale.wagonPrice, state.Wallet);
    }

    void Buy()
    {
        if (step != Step.Offer) return;
        if (!state.Wallet.TrySpend(finale.wagonPrice))
        {
            offerPanel.Refuse();
            return;
        }
        step = Step.WagonComing;
        offerPanel.gameObject.SetActive(false);
        hint.Show(wagon.Definition.displayName + " geliyor! Kalan paran: $" + state.Wallet.Money);
        coming = new StationApproach(comingLength, comingSpeed, comingBraking);
        wagonDistance = train.Distance - train.NextWagonOffset(wagon.Node.Length) - comingLength;
        train.ParkOnTrack(wagon.transform, wagonDistance);
        wagon.gameObject.SetActive(true);
    }

    void Update()
    {
        switch (step)
        {
            case Step.WagonComing:
                wagonDistance += coming.Step(Time.deltaTime) * Time.deltaTime;
                train.ParkOnTrack(wagon.transform, wagonDistance);
                if (coming.Finished) Couple();
                break;
            case Step.Coupled:
                if (WaitIsOver()) Leave();
                break;
            case Step.Leaving:
                if (!WaitIsOver()) break;
                step = Step.Ended;
                ending.Play();
                break;
        }
    }

    bool WaitIsOver() => (wait -= Time.deltaTime) <= 0f;

    void Couple()
    {
        step = Step.Coupled;
        wait = coupledTime;
        state.Chain.AddLast(wagon.Node);
        GameAudio.Play(GameSound.VagonBaglan);
        train.AppendWagon(wagon.transform, wagon.Node.Length);
        hint.Show(wagon.Definition.displayName + " bağlandı!");
    }

    /// <summary>Kamera yerinde kalır, tren ekrandan çıkar.</summary>
    void Leave()
    {
        step = Step.Leaving;
        GameAudio.Play(GameSound.Duduk);
        wait = fadeDelay;
        offerPanel.gameObject.SetActive(false);
        hint.Hide();
        followCamera.enabled = false;
        train.DriveTo(train.Distance + leaveLength, leaveSpeed, leaveAcceleration, leaveAcceleration);
    }
}
