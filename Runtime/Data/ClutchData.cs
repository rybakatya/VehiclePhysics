using UnityEngine;

[System.Serializable]
public class RuntimeClutchData : RuntimeVehiclePartBase
{
    public float clutchTorqueCapacity = 500.0f;
    public float clutchStiffness = 35.0f;
    [Range(0.0f, 1.0f)]
    public float clutchDamping = 0.7f;
    public AnimationCurve clutchBiteRate;
}


[CreateAssetMenu(fileName = "ClutchData", menuName = "Vehicle Physics/ClutchData")]
public class ClutchData : VehiclePartBase
{
    public RuntimeClutchData data;
}
