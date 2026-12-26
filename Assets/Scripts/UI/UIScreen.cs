using IronCaravan.Simulation;
using UnityEngine;

/// <summary>Ekran yığınına konabilen panel.</summary>
public class UIScreen : MonoBehaviour, IScreen
{
    public void Show() => gameObject.SetActive(true);
    public void Hide() => gameObject.SetActive(false);
}
