using IronCaravan.Collections;
using IronCaravan.Simulation;
using UnityEngine;

/// <summary>Saldırıdaki haydutları sahnede gösterir. Haydut ve toz modelleri havuzdan gelir.</summary>
public class RaidView : MonoBehaviour
{
    [SerializeField] BanditView banditPrefab;
    [SerializeField] DustPuff dustPrefab;
    [Tooltip("Rayın ortasından en yakın haydut sırasına, metre")] [SerializeField] float laneDistance = 3.4f;
    [SerializeField] float laneSpacing = 1.8f;
    [Tooltip("Kaçarken yana açılma hızı")] [SerializeField] float fleeSpeed = 9f;
    [SerializeField] int banditPoolSize = 8;
    [SerializeField] int dustPoolSize = 48;

    const int LanesPerSide = 2;

    ObjectPool<BanditView> bandits;
    ObjectPool<DustPuff> dust;
    BanditRaid raid;
    BanditView[] views;
    Vector3 lineStart;

    void Awake()
    {
        bandits = new ObjectPool<BanditView>(CreateBandit, banditPoolSize);
        dust = new ObjectPool<DustPuff>(CreateDust, dustPoolSize);
    }

    BanditView CreateBandit()
    {
        BanditView view = Instantiate(banditPrefab, transform);
        view.Hide();
        return view;
    }

    DustPuff CreateDust()
    {
        DustPuff puff = Instantiate(dustPrefab, transform);
        puff.gameObject.SetActive(false);
        puff.Finished += ReturnDust;
        return puff;
    }

    void ReturnDust(DustPuff puff) => dust.Release(puff);

    /// <param name="start">Hattın başladığı yer; hat +x yönünde düz gider</param>
    public void Begin(BanditRaid value, Vector3 start)
    {
        raid = value;
        lineStart = start;
        views = new BanditView[value.Count];
    }

    public Vector3 ChestOf(Bandit bandit) => views[bandit.Index].Chest;

    /// <summary>Son düşen haydut da kaybolunca true döner.</summary>
    public bool Refresh(float deltaTime)
    {
        bool empty = true;
        for (int i = 0; i < views.Length; i++)
        {
            Bandit bandit = raid[i];
            BanditView view = views[i];
            if (view == null)
            {
                if (!bandit.IsAlive) continue;
                view = views[i] = bandits.Get();
                view.Appear(Mathf.Repeat(i * 0.37f, 1f));
            }
            empty = false;

            if (bandit.IsAlive) Ride(view, bandit, deltaTime);
            else if (bandit.State == BanditState.Dead)
            {
                if (!view.IsFalling) view.Fall();
                view.TickFall(deltaTime);
                if (view.FallFinished) Return(i);
            }
            else Return(i);
        }
        return empty;
    }

    void Ride(BanditView view, Bandit bandit, float deltaTime)
    {
        int side = bandit.Index % 2 == 0 ? -1 : 1; // önce kameraya yakın taraf
        float across = laneDistance + bandit.Index / 2 % LanesPerSide * laneSpacing + bandit.FleeTime * fleeSpeed;
        Vector3 position = lineStart + new Vector3(bandit.Position, 0f, side * across);
        float yaw = bandit.State == BanditState.Fleeing ? 90f - side * 45f : 90f;
        if (view.Ride(position, Quaternion.Euler(0f, yaw, 0f), deltaTime))
            dust.Get().Play(position + Vector3.left * 1.2f + Vector3.up * 0.2f);
    }

    void Return(int index)
    {
        views[index].Hide();
        bandits.Release(views[index]);
        views[index] = null;
    }
}
