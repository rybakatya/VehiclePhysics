using UnityEngine;

[CreateAssetMenu(fileName = "VehicleSoundBank", menuName = "Vehicle Physics/VehicleSoundBank")]
public class VehicleSoundBank : ScriptableObject
{
    [Header("Engine Audio")]
    public EngineClip[] engineClips;


    [Header("Wheel Audio")]
    public AudioClip wheelSpin;
}
