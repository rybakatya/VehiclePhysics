using UnityEngine;

[CreateAssetMenu]
public class VehicleData : ScriptableObject
{
    public VehicleInputModifiers inputModifiers;
    public AeroDynamics aero;
    public VehicleDimensions dimensions;
}

[System.Serializable]
public class VehicleInputModifiers
{
    public float throttleSensitivity;
    public float clutchSensitivity;
    public float steeringSensitivity;
    public float brakeSensitivity;
    public float handBrakeSensitivity;
}

[System.Serializable]
public class AeroDynamics
{
    public float downForce;
}


[System.Serializable]
public class VehicleDimensions
{
    public float wheelBase;
    public float rearTrackLength;
    public float turningRadius;
}
