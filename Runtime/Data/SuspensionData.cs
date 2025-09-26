using UnityEngine;


[System.Serializable]
public class RuntimeSuspensionData : RuntimeVehiclePartBase
{
    public float antiRollbarStiffness;
    [Header("Hit Detection - Inputs")]
    public LayerMask layerMask;

    [Header("Suspension - Inputs")]
    public float restLength = 0.33f;   // 35cm rest
    public float travel = 0.15f;       // 15cm usable compression
    public float minLength => restLength - travel;
    public float maxLength => restLength + travel;
    public float springStiffness = 55000;
    public float damperStiffness = 5000;
}


[CreateAssetMenu(fileName = "NewSuspensionData", menuName = "Vehicle Physics/Suspension Data", order = 1)]
//[CreateAssetMenu(menuName = "VehiclePhysics/Suspension Data")]
public class SuspensionData : VehiclePartBase
{
    public RuntimeSuspensionData data;
}
