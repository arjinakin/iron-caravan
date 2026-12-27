using UnityEngine;

/// <summary>Sefer sonunun sayıları ve sıralamadaki uydurma sürücüler.</summary>
[CreateAssetMenu(menuName = "Iron Caravan/Sefer Sonu Tanımı")]
public class FinaleDefinition : ScriptableObject
{
    [Header("Yıldızlar: kazanç en az bu kadarsa (dolar)")]
    public int twoStars = 200;
    public int threeStars = 300;

    [Header("Sıralama (deneme verisi)")]
    public string playerName = "Nevra (sen)";
    public int driverCount = 10000;
    public int minMoney = 40;
    public int maxMoney = 420;
    [Tooltip("Aynı sayı hep aynı sürücüleri üretir")] public int seed = 1882;
    [Tooltip("Her ad her soyadla eşleşir")] public string[] firstNames;
    public string[] lastNames;

    [Header("Satılık vagon")]
    public int wagonPrice = 100;

    public string[] CreateNames()
    {
        var names = new string[firstNames.Length * lastNames.Length];
        for (int i = 0; i < names.Length; i++)
            names[i] = firstNames[i / lastNames.Length] + " " + lastNames[i % lastNames.Length];
        return names;
    }
}
