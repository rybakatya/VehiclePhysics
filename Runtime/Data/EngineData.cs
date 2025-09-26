using UnityEngine;


[System.Serializable]
public class RuntimeEngineData : RuntimeVehiclePartBase
{
    [Header("Idle Control")]
    [Range(0.0f, 1.0f)]
    public float idleThrottle = 0.804f;
    [Range(0.0f, 1.0f)]
    public float throttleStability = 0.962f;
    public float idleRPM = 861.8f;

    [Header("Rev Limiter")]
    public float redlineRPM = 7200;
    public float throttleCutoffDuration = 0.12f;

    [Header("Engine Parameters")]
    public AnimationCurve torqueCurve;

    public float starterTorque = 70;
    public float initialFrictionTorque = 50;
    public float frictionLossCoefficient = 0.025f;
    public float inertia = 0.5f;
}

[CreateAssetMenu(fileName = "EngineData", menuName = "Vehicle Physics/EngineData")]
public class EngineData : VehiclePartBase
{
    public RuntimeEngineData data;
}
