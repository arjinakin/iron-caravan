using System;
using System.Collections.Generic;
using IronCaravan.Simulation;
using UnityEngine;

/// <summary>Hız kolunu simülasyona iletir ve tren parçalarını raya yerleştirir.</summary>
public class PrototypeTrain : MonoBehaviour
{
    [Header("Ray (sahnedeki rayla aynı olmalı)")]
    [SerializeField] float halfStraight = 30f;
    [SerializeField] float radius = 15f;

    [Header("Tren")]
    [Tooltip("Her zaman bağlı araçlar: lokomotif, tender")]
    [SerializeField] Transform[] engineCars;
    [SerializeField] float[] engineLengths;
    [Tooltip("Lokomotif + tender, ton")]
    [SerializeField] float engineWeight = 60f;
    [Tooltip("İvme = çekiş gücü / toplam ağırlık")]
    [SerializeField] float pullForce = 270f;
    [SerializeField] float couplerGap = 0.5f;
    [SerializeField] float bogieHalfSpacing = 1.6f;
    [SerializeField] float startDistance = 25f;

    readonly List<Transform> cars = new List<Transform>();
    readonly List<float> offsets = new List<float>();
    readonly List<float> lengths = new List<float>();
    readonly List<bool> reversed = new List<bool>(); // döner platformda çevrilmiş, arkası öne bakan araçlar
    ITrack track;
    HillProfile hill; // düz hatta null
    TrainMotion motion;
    StationApproach approach;
    float approachDirection;
    bool leverHeld, leverBrake, limited;
    float leverValue, minDistance, maxDistance;

    const float LeverDeadZone = 0.1f;

    /// <summary>Tren kendi gidip hedefte durdu.</summary>
    public event Action Arrived;

    public bool ControlsEnabled { get; set; } = true;
    public float EngineWeight => engineWeight;

    /// <summary>Lokomotifin ray üzerindeki yeri, metre.</summary>
    public float Distance => motion.Distance;
    public float Speed => motion == null ? 0f : motion.Speed;
    public float Braking => motion.Braking;

    /// <summary>İleri en yüksek hız, m/s. Fırtınada düşer.</summary>
    public float TopSpeed
    {
        get => motion.MaxForward;
        set => motion.MaxForward = value;
    }

    void Awake()
    {
        track ??= new OvalTrack(halfStraight, radius);
        motion = new TrainMotion(startDistance);
        ClearWagons();
        SetLoad(engineWeight);
    }

    /// <summary>Oval yerine başka bir hat kullanır. Trenin altındaki kısım değişmiyorsa tren yerinde kalır.</summary>
    public void SetTrack(ITrack value) => track = value;

    /// <summary>Hatta yokuş ekler; vagonlar eğimle birlikte yatar.</summary>
    public void SetHill(HillProfile value) => hill = value;

    /// <summary>Treni yalnızca lokomotif ve tender kalacak şekilde sıfırlar.</summary>
    public void ClearWagons()
    {
        cars.Clear();
        offsets.Clear();
        lengths.Clear();
        reversed.Clear();
        for (int i = 0; i < engineCars.Length; i++) AppendWagon(engineCars[i], engineLengths[i]);
    }

    /// <summary>Aracı trenin arkasına yerleştirir.</summary>
    /// <param name="backward">Aracın önü trenin arkasına bakıyor</param>
    public void AppendWagon(Transform car, float length, bool backward = false)
    {
        int last = cars.Count - 1;
        offsets.Add(last < 0 ? 0f : NextWagonOffset(length));
        cars.Add(car);
        lengths.Add(length);
        reversed.Add(backward);
        PlaceCars(motion.Distance);
    }

    public void SetLoad(float totalWeight) => motion.SetLoad(pullForce, totalWeight);

    /// <summary>Hız kolu tutuluyor. -1 geri, 0 fren, +1 ileri.</summary>
    public void HoldLever(float value)
    {
        leverHeld = true;
        leverValue = value;
    }

    /// <summary>Hız kolu bırakıldı: tren fren yapıp durur.</summary>
    public void ReleaseLever()
    {
        leverHeld = false;
        leverBrake = true;
    }

    /// <summary>Lokomotifin gidebileceği aralığı sınırlar (açık uçlu ray için).</summary>
    public void SetLimits(float min, float max)
    {
        limited = true;
        minDistance = min;
        maxDistance = max;
    }

    /// <summary>Treni verilen yere koyup durdurur.</summary>
    public void StopAt(float distance)
    {
        motion.PlaceAt(distance);
        PlaceCars(distance);
    }

    /// <summary>Trenin arkasına bağlanacak vagonun merkezi, lokomotiften kaç metre geride kalır.</summary>
    public float NextWagonOffset(float length) => TailOffset + couplerGap + length * 0.5f;

    /// <summary>Trenin arka ucu lokomotiften kaç metre geride.</summary>
    public float TailOffset => offsets[offsets.Count - 1] + lengths[lengths.Count - 1] * 0.5f;

    /// <summary>Bağlı bütün araçların kapladığı alan. O(n).</summary>
    public void GetExtent(out Vector3 min, out Vector3 max)
    {
        min = max = cars[0].position;
        for (int i = 0; i < cars.Count; i++)
        {
            Vector3 center = cars[i].position, half = cars[i].forward * (lengths[i] * 0.5f);
            min = Vector3.Min(min, Vector3.Min(center - half, center + half));
            max = Vector3.Max(max, Vector3.Max(center - half, center + half));
        }
    }

    /// <summary>Aracın merkezi lokomotiften kaç metre geride; trende değilse -1. O(n).</summary>
    public float OffsetOf(Transform car)
    {
        int index = cars.IndexOf(car);
        return index < 0 ? -1f : offsets[index];
    }

    /// <summary>Verilen aracı ve arkasındakileri trenden ayırır; araçlar oldukları yerde kalır.</summary>
    public void DetachFrom(Transform car)
    {
        int index = cars.IndexOf(car);
        if (index < 0) throw new ArgumentException("Araç trende değil.", nameof(car));
        cars.RemoveRange(index, cars.Count - index);
        offsets.RemoveRange(index, offsets.Count - index);
        lengths.RemoveRange(index, lengths.Count - index);
        reversed.RemoveRange(index, reversed.Count - index);
    }

    /// <summary>Trene bağlı olmayan bir aracı ray üzerine koyar.</summary>
    public void ParkOnTrack(Transform car, float distance) => PlaceCar(car, distance, false);

    /// <summary>Treni geriden getirip verilen noktada durdurur, sonra Arrived yayınlar.</summary>
    /// <param name="startSpeed">Tren önceki sahneden bu hızla geliyorsa; verilmezse baştan tam hızdadır</param>
    public void ArriveAt(float stopDistance, float approachLength, float speed, float braking, float? startSpeed = null)
    {
        ControlsEnabled = false;
        approach = new StationApproach(approachLength, speed, braking, 3f, startSpeed ?? speed);
        approachDirection = 1f;
        motion.PlaceAt(stopDistance - approachLength);
        PlaceCars(motion.Distance);
    }

    /// <summary>Treni bulunduğu yerden hedefe (ileri veya geri) götürüp durdurur, sonra Arrived yayınlar.</summary>
    public void DriveTo(float target, float speed, float acceleration, float braking)
    {
        ControlsEnabled = false;
        float distance = target - motion.Distance;
        approachDirection = Mathf.Sign(distance);
        approach = new StationApproach(Mathf.Abs(distance), speed, braking, acceleration, motion.Speed * approachDirection);
    }

    void Update()
    {
        if (approach != null)
        {
            motion.DriveAt(approachDirection * approach.Step(Time.deltaTime), Time.deltaTime);
            if (approach.Finished)
            {
                approach = null;
                motion.PlaceAt(motion.Distance);
            }
            motion.WrapDistance(track);
            PlaceCars(motion.Distance);
            if (approach == null) Arrived?.Invoke();
            return;
        }

        float throttle = 0f;
        bool brake = false;
        if (ControlsEnabled && leverHeld)
        {
            brake = Mathf.Abs(leverValue) < LeverDeadZone;
            throttle = leverValue;
        }
        else if (leverBrake)
        {
            if (motion.Speed == 0f) leverBrake = false;
            else brake = true;
        }

        motion.Tick(throttle, brake, Time.deltaTime);
        if (limited) motion.ClampDistance(minDistance, maxDistance);
        motion.WrapDistance(track);
        PlaceCars(motion.Distance);
    }

    void PlaceCars(float headDistance)
    {
        for (int i = 0; i < cars.Count; i++) PlaceCar(cars[i], headDistance - offsets[i], reversed[i]);
    }

    void PlaceCar(Transform car, float center, bool backward)
    {
        Vector3 front = PointAt(center + bogieHalfSpacing);
        Vector3 back = PointAt(center - bogieHalfSpacing);
        car.SetPositionAndRotation((front + back) * 0.5f, Quaternion.LookRotation(backward ? back - front : front - back));
    }

    /// <summary>Ray üzerindeki noktanın dünyadaki yeri.</summary>
    public Vector3 PointAt(float distance)
    {
        track.Sample(distance, out float x, out float z);
        return new Vector3(x, hill == null ? 0f : hill.HeightAt(distance), z);
    }
}
