using IronCaravan.Simulation;
using UnityEngine;

/// <summary>Sahnedeki vagon modelini bağlı listedeki düğümüne bağlar.</summary>
public class WagonView : MonoBehaviour
{
    [SerializeField] WagonDefinition definition;

    WagonNode node;
    WagonUpgrade upgrade;

    public WagonDefinition Definition => definition;
    public WagonNode Node => node ??= new WagonNode(definition.id, definition.weight, definition.length);
    public WagonUpgrade Upgrade => upgrade ??= new WagonUpgrade(
        definition.baseCapacity, definition.capacityStep, definition.baseCost, definition.costStep);

    /// <summary>Önceki sahneden gelen trendeki düğüme bağlanır; model ve liste aynı vagonu gösterir.</summary>
    public void Bind(WagonNode arrived) => node = arrived;

    /// <summary>Takılı vagonların toplam yük kapasitesi veya koltuk sayısı.</summary>
    public static int SumAttached(WagonView[] wagons, bool seats)
    {
        int total = 0;
        foreach (WagonView wagon in wagons)
            if (wagon.Node.IsAttached && wagon.Definition.carriesPassengers == seats) total += wagon.Upgrade.Capacity;
        return total;
    }
}
