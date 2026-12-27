using System.Collections;
using IronCaravan.Simulation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>Oyun çalışırken: sahneler hatasız açılır, geri sarma ve döner platform doğru çalışır.</summary>
public class ScenePlayTests
{
    static readonly string[] Scenes = { "Atolye", "Bolum1", "Kanyon", "Bozkir", "Manevra", "Pazar" };

    static T Find<T>() where T : Object
    {
        T found = Object.FindAnyObjectByType<T>();
        Assert.IsNotNull(found, typeof(T).Name + " sahnede yok");
        return found;
    }

    [TearDown]
    public void ResetTime() => Time.timeScale = 1f;

    // Konsola düşen her hata testi kendiliğinden bozar.
    [UnityTest]
    public IEnumerator Scene_OpensAndRunsWithoutErrors([ValueSource(nameof(Scenes))] string scene)
    {
        yield return SceneManager.LoadSceneAsync(scene);
        yield return new WaitForSeconds(1f);
        Assert.AreEqual(scene, SceneManager.GetActiveScene().name);
        Assert.Greater(Find<PrototypeTrain>().TailOffset, 0f);
    }

    [UnityTest]
    public IEnumerator Rewind_PutsTrainBackWhereItStarted()
    {
        yield return SceneManager.LoadSceneAsync("Atolye");
        yield return null;
        var train = Find<PrototypeTrain>();
        var compass = new TimeCompass();
        float start = train.Distance;
        train.GetExtent(out Vector3 startMin, out Vector3 startMax);

        train.HoldLever(1f);
        for (float time = 0f; time < 1.5f; time += Time.deltaTime)
        {
            compass.Record(Time.deltaTime, new TimeSnapshot(train.Distance, RockState.Waiting, 0f));
            yield return null;
        }
        train.ReleaseLever();
        train.enabled = false;
        Assert.Greater(train.Distance, start + 1f, "Tren hiç gitmedi");

        while (compass.Rewind(0.05f, out TimeSnapshot moment)) train.StopAt(moment.TrainDistance);
        train.GetExtent(out Vector3 min, out Vector3 max);
        Assert.AreEqual(start, train.Distance, 0.1f);
        Assert.Less(Vector3.Distance(startMin, min), 0.1f);
        Assert.Less(Vector3.Distance(startMax, max), 0.1f);
    }

    [UnityTest]
    public IEnumerator Turntable_TurnsHalfAndGivesCarsBack()
    {
        yield return SceneManager.LoadSceneAsync("Manevra");
        yield return null;
        // Kopyası denenir: asıl platformu bölüm dinler ve sırası gelmeden dönmesini beklemez.
        Turntable table = Object.Instantiate(Find<Turntable>());
        Vector3 center = table.transform.position;
        Transform parent = new GameObject("Vagonlar").transform;
        Transform car = new GameObject("Vagon").transform;
        car.SetParent(parent);
        car.position = center + new Vector3(3f, 0f, 0f);

        bool turned = false;
        table.Turned += () => turned = true;
        Time.timeScale = 10f;
        table.Turn(new[] { car });
        for (float time = 0f; !turned && time < 20f; time += Time.deltaTime) yield return null;

        Assert.IsTrue(turned, "Platform dönmeyi bitirmedi");
        Assert.AreSame(parent, car.parent);
        Assert.Less(Vector3.Distance(center + new Vector3(-3f, 0f, 0f), car.position), 0.01f);
    }
}
