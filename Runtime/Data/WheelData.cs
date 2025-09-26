using System;
using System.Runtime.InteropServices;
using Unity.Collections.LowLevel.Unsafe;
using UnityEngine;


[CreateAssetMenu(fileName = "WheelData", menuName = "Vehicle Physics/WheelData")]
public class WheelData : VehiclePartBase
{
    public RuntimeWheelData data;
}

[System.Serializable]
public class RuntimeWheelData : RuntimeVehiclePartBase
{
    public float wheelRadius = 0.32f;
    public float wheelInertia = 2;
}
