using UnityEngine;
[CreateAssetMenu(fileName = "TireData", menuName = "Vehicel Physics/BrushTireData")]
public class BrushTireData : TireData
{
    // Brush model parameters (tweak as needed for desired handling)
    public float frictionCoefficient = 1.05f;      // μ: tire-road friction (approx 1.0–1.2 on dry asphalt)
    public float contactPatchLength = 0.20f;       // Contact patch length in meters
    public float tireStiffnessFactor = 5.0f;       // Base stiffness factor (5–10 for high grip, lower for more progressive slide)
}
