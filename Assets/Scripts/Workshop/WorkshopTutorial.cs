using System;
using UnityEngine;

/// <summary>
/// Atölye öğreticisi (demo 3.1): kolu it ve çizgide dur → iki vagonu geri gelerek bağla →
/// vagonları birer kez geliştir → para bitince geliştirilemediğini gör → ok "Yola Çık"ı gösterir.
/// </summary>
[DefaultExecutionOrder(10)] // WorkshopController.Start vagonları gizledikten sonra çalışır
public class WorkshopTutorial : MonoBehaviour
{
    enum Step { Drive, CoupleFirst, CoupleSecond, Upgrade, OutOfMoney, Done }

    [Serializable]
    struct UpgradeLesson
    {
        public WagonView wagon;
        public string message;
    }

    [Tooltip("Kapatırsan öğretici atlanır, kartlar hemen açılır (deneme için)")]
    [SerializeField] bool playTutorial = true;
    [SerializeField] WorkshopController workshop;
    [SerializeField] PrototypeTrain train;
    [SerializeField] PlaceholderWorkshopUI workshopUI;
    [SerializeField] GameObject workshopPanel;
    [SerializeField] ThrottleLever lever;
    [SerializeField] HintBox hint;
    [Tooltip("Atölyede ne yapıldığını anlatan yazı")] [SerializeField] HintBox workshopNote;
    [Tooltip("Yola Çık düğmesini gösteren ok")] [SerializeField] GameObject departArrow;
    [SerializeField] GameObject stopLine;

    [Header("Sırayla bağlanacak vagonlar")]
    [SerializeField] WagonView firstWagon;
    [SerializeField] WagonView secondWagon;
    [Tooltip("Vagonların park yeri, ray üzerinde metre")] [SerializeField] float firstParking = 12.5f;
    [SerializeField] float secondParking = 2.5f;

    [Header("Sırayla geliştirilecek vagonlar")]
    [SerializeField] UpgradeLesson[] upgradeLessons;

    [Header("Sarı çizgi")]
    [Tooltip("Lokomotifin duracağı yer, ray üzerinde metre")] [SerializeField] float stopDistance = 42f;
    [SerializeField] float stopTolerance = 2.5f;
    [Tooltip("Lokomotifin gidebileceği en ileri yer")] [SerializeField] float maxDistance = 50f;

    Step step;
    bool overshot;
    int lesson;

    void Start()
    {
        workshopNote.Hide();
        departArrow.SetActive(false);
        if (!playTutorial)
        {
            OpenWorkshop();
            FinishTutorial();
            hint.Hide();
            departArrow.SetActive(false);
            return;
        }
        workshopPanel.SetActive(false);
        Park(firstWagon, firstParking);
        Park(secondWagon, secondParking);
        train.SetLimits(0f, maxDistance);
        train.ControlsEnabled = true;
        lever.gameObject.SetActive(true);
        hint.Show("Kolu yavaşça it, sarı çizgide dur.");
    }

    void OnEnable() => workshop.UpgradeDenied += OnUpgradeDenied;
    void OnDisable() => workshop.UpgradeDenied -= OnUpgradeDenied;

    void Update()
    {
        switch (step)
        {
            case Step.Drive:
                // Oyuncu çizgide durmadan geri gelip vagona dokunursa takılmasın, vagon yine bağlansın.
                if (TryCouple(firstWagon, firstParking))
                {
                    stopLine.SetActive(false);
                    BeginSecondWagon();
                    return;
                }
                if (train.Speed != 0f) return;
                if (train.Distance > stopDistance + stopTolerance && !overshot)
                {
                    overshot = true;
                    hint.Show("Çizgiyi geçtin. Kolu aşağı çekip biraz geri gel.");
                }
                if (Mathf.Abs(train.Distance - stopDistance) > stopTolerance) return;
                step = Step.CoupleFirst;
                stopLine.SetActive(false);
                hint.Show("Geri gel, vagonu al.");
                break;
            case Step.CoupleFirst:
                if (TryCouple(firstWagon, firstParking)) BeginSecondWagon();
                break;
            case Step.CoupleSecond:
                if (!TryCouple(secondWagon, secondParking)) return;
                OpenWorkshop();
                step = Step.Upgrade;
                workshopNote.Show("Burada vagonlarını geliştirir, takar ve çıkarırsın.");
                ShowLesson();
                break;
            case Step.Upgrade:
                if (upgradeLessons[lesson].wagon.Upgrade.Level == 0) return;
                if (++lesson < upgradeLessons.Length)
                {
                    ShowLesson();
                    return;
                }
                step = Step.OutOfMoney;
                workshopUI.LockToUpgrade();
                hint.Show("Paran bitti. Geliştir'e bir daha basmayı dene.");
                break;
        }
    }

    void BeginSecondWagon()
    {
        step = Step.CoupleSecond;
        hint.Show("Bu da sana emanet. Biraz daha geri gel.");
    }

    void ShowLesson()
    {
        workshopUI.LockToUpgrade(upgradeLessons[lesson].wagon);
        hint.Show(upgradeLessons[lesson].message);
    }

    /// <summary>Sürüşü bitirir, vagon kartlarını açar.</summary>
    void OpenWorkshop()
    {
        train.ControlsEnabled = false;
        lever.gameObject.SetActive(false);
        stopLine.SetActive(false);
        workshopPanel.SetActive(true);
    }

    void OnUpgradeDenied(WagonView wagon)
    {
        if (step == Step.OutOfMoney) FinishTutorial();
    }

    void FinishTutorial()
    {
        step = Step.Done;
        workshopNote.Hide();
        workshopUI.Unlock();
        departArrow.SetActive(true);
        hint.Show("Paran bitince geliştirme yapamazsın. Şimdi yola çık!");
    }

    void Park(WagonView wagon, float distance)
    {
        wagon.gameObject.SetActive(true);
        train.ParkOnTrack(wagon.transform, distance);
    }

    /// <summary>Tren geri gelip vagona dokunduysa durdurur ve bağlar.</summary>
    bool TryCouple(WagonView wagon, float parking)
    {
        float contact = parking + train.NextWagonOffset(wagon.Node.Length);
        if (train.Distance > contact) return false;
        train.StopAt(contact);
        workshop.CoupleWagon(wagon);
        return true;
    }
}
