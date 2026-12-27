using System;
using IronCaravan.Simulation;
using UnityEngine;

/// <summary>
/// Atölye mantığı. UI bu sınıfın metotlarını çağırır, Changed ve Departed olaylarını dinler.
/// UI hakkında hiçbir şey bilmez; ekran değişince bu dosyaya dokunmak gerekmez.
/// </summary>
public class WorkshopController : MonoBehaviour
{
    [SerializeField] PrototypeTrain train;
    [SerializeField] WagonView[] wagons;
    [Tooltip("Başlangıç parası, dolar. Öğretici için üç vagonun ilk geliştirme fiyatlarının toplamı olmalı")]
    [SerializeField] int startMoney = 350;

    [Tooltip("Kapalıysa yola çıkınca sürüş bu sahnede başlamaz, bölüm sahnesine geçilir")]
    [SerializeField] bool driveInThisScene = true;

    readonly TrainChain chain = new TrainChain();

    /// <summary>Vagon dizilimi, para veya kapasite değişti.</summary>
    public event Action Changed;
    /// <summary>Oyuncu yola çıktı.</summary>
    public event Action Departed;
    /// <summary>Para yetmediği için geliştirme yapılamadı.</summary>
    public event Action<WagonView> UpgradeDenied;

    public TrainChain Chain => chain;
    public Wallet Wallet { get; private set; }
    public bool HasDeparted { get; private set; }
    public bool CanDepart => !HasDeparted && TotalCapacity > 0;
    public float TotalWeight => train.EngineWeight + chain.TotalWeight;

    /// <summary>Takılı vagonların toplam yük kapasitesi.</summary>
    public int TotalCapacity => WagonView.SumAttached(wagons, false);
    public int TotalSeats => WagonView.SumAttached(wagons, true);

    void Awake() => Wallet = new Wallet(startMoney);

    void Start()
    {
        train.ControlsEnabled = false;
        foreach (WagonView wagon in wagons)
            if (wagon.Definition.fixedToTrain) chain.AddLast(wagon.Node);
        Refresh();
    }

    /// <summary>Vagon bağlıysa çıkarır, değilse trenin sonuna takar.</summary>
    public void ToggleWagon(WagonView wagon)
    {
        if (HasDeparted || wagon.Definition.fixedToTrain) return;
        if (wagon.Node.IsAttached) chain.Remove(wagon.Node);
        else
        {
            chain.AddLast(wagon.Node);
            GameAudio.Play(GameSound.VagonBaglan);
        }
        Refresh();
    }

    /// <summary>Trenin geri gelip dokunduğu vagonu sona bağlar.</summary>
    public void CoupleWagon(WagonView wagon)
    {
        chain.AddLast(wagon.Node);
        train.AppendWagon(wagon.transform, wagon.Node.Length);
        train.SetLoad(TotalWeight);
        GameAudio.Play(GameSound.VagonBaglan);
        Changed?.Invoke();
    }

    /// <summary>Bağlı vagonu bir sıra öne alır.</summary>
    public void MoveWagonForward(WagonView wagon)
    {
        if (HasDeparted || !wagon.Node.IsAttached) return;
        if (chain.MoveForward(wagon.Node)) Refresh();
    }

    /// <summary>Para yetiyorsa vagonun kapasitesini artırır, yetmiyorsa UpgradeDenied yayınlar.</summary>
    public void UpgradeWagon(WagonView wagon)
    {
        if (HasDeparted) return;
        if (wagon.Upgrade.TryUpgrade(Wallet)) Changed?.Invoke();
        else UpgradeDenied?.Invoke(wagon);
    }

    /// <summary>"Yola Çık": en az bir yük taşıyan vagon bağlıysa sürüşü başlatır.</summary>
    public void Depart()
    {
        if (!CanDepart) return;
        HasDeparted = true;
        train.ControlsEnabled = driveInThisScene;
        GameAudio.Play(GameSound.Duduk);
        Departed?.Invoke();
    }

    public WagonView FindView(WagonNode node)
    {
        foreach (WagonView wagon in wagons)
            if (wagon.Node == node) return wagon;
        return null;
    }

    void Refresh()
    {
        train.ClearWagons();
        foreach (WagonView wagon in wagons) wagon.gameObject.SetActive(wagon.Node.IsAttached);
        for (WagonNode node = chain.First; node != null; node = node.Next)
            train.AppendWagon(FindView(node).transform, node.Length);
        train.SetLoad(TotalWeight);
        Changed?.Invoke();
    }
}
