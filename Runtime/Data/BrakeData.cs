using JetBrains.Annotations;
using UnityEngine;

[System.Serializable]
public class RuntimeVehiclePartBase
{

}


[System.Serializable]
public class RuntimeBrakeData : RuntimeVehiclePartBase
{
    [Header("Brake Settings")]
    public float maxBrakeTorque = 5000;
    public float handbrakeTorque = 2000;
    public float brakeBalance = 0.607f;

    [Header("ABS Settings")]
    public bool useABS = true;
    public float absThreshold = 0.3f;
    public float absModulation = 10.0f;
}

[CreateAssetMenu(fileName = "BrakeData", menuName = "Vehicle Physics/BrakeData")]
public class BrakeData : VehiclePartBase
{

    public RuntimeBrakeData brakeData;


    
}
