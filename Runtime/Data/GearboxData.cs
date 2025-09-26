using UnityEngine;




[System.Serializable]
public class RuntimeGearboxData
{
    public float[] gearRatios = new float[]
    {
        -3.4f,
        0,
        4.1f,
        2.32f,
        1.54f,
        1.18f,
        1,
        0.85f
    };
    public float shiftDuration = 0.3f;
}

[CreateAssetMenu(fileName = "GearboxData", menuName = "Vehicle Physics/GearboxData")]
public class GearboxData : VehiclePartBase
{
    public RuntimeGearboxData data;
}
