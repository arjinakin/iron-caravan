using System;
using IronCaravan.Simulation;
using UnityEngine;

/// <summary>
/// İstasyonun hattı: soldan gelen düz ray ve sağda rotalara ayrılan makas.
/// Rota seçilince makas o yöne bağlanır ve tren o raydan gider.
/// </summary>
public class StationTrack : MonoBehaviour
{
    [Serializable]
    struct Branch
    {
        [Tooltip("Rota haritasında bu kolun gittiği durağın numarası")] public int stop;
        [Tooltip("1 sola, 0 düz, -1 sağa")] [Range(-1, 1)] public int turn;
        [Tooltip("Dönüşten kaç metre sonra yeniden +x yönüne düzelsin; 0 ise düzelmez")] public float straightenAfter;
        [Tooltip("Ana hattı bu kola bağlayan ray; yalnızca kol seçilince görünür")] public GameObject link;
    }

    [SerializeField] PrototypeTrain train;
    [Tooltip("Hattın başladığı yer; tren +x yönünde gider")] [SerializeField] Vector3 lineStart;
    [Tooltip("Hattın başından makasa kadar, metre")] [SerializeField] float junctionDistance = 200f;
    [Tooltip("Kolların dönüş yarıçapı")] [SerializeField] float turnRadius = 30f;
    [Tooltip("Kolların dönüş açısı, derece")] [SerializeField] float turnAngle = 40f;
    [SerializeField] Branch[] branches;
    [Tooltip("Makasın yanındaki kol; rota seçilince döner")] [SerializeField] SwingArm switchLever;

    void Awake()
    {
        train.SetTrack(BuildPath(0, 0f));
        foreach (Branch branch in branches) branch.link.SetActive(false);
    }

    /// <summary>Makası rotanın ilk durağına çevirir.</summary>
    public void SetSwitch(int stop)
    {
        switchLever.Throw(true);
        foreach (Branch branch in branches)
        {
            branch.link.SetActive(branch.stop == stop);
            if (branch.stop == stop) train.SetTrack(BuildPath(branch.turn, branch.straightenAfter));
        }
    }

    RailPath BuildPath(int turn, float straightenAfter)
    {
        var path = new RailPath(4, lineStart.x, lineStart.z, 1f, 0f);
        path.AddStraight(junctionDistance);
        if (turn != 0) path.AddTurn(turn > 0, turnRadius, turnAngle * Mathf.Deg2Rad);
        if (turn != 0 && straightenAfter > 0f)
        {
            path.AddStraight(straightenAfter);
            path.AddTurn(turn < 0, turnRadius, turnAngle * Mathf.Deg2Rad);
        }
        return path;
    }
}
