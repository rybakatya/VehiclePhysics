using UnityEngine;

public abstract class WheelBase : MonoBehaviour
{
    [HideInInspector] public float wheelAngularVelocity;
    [HideInInspector] public Vector3 linearVelocityLocal;
     [HideInInspector] public float slipRatio, slipAngle, slipPercentage, sideSlip, Fz, camber;

    [HideInInspector] public RuntimeWheelData wheelData;

    public abstract void UpdatePhysicsPre(float deltaTime);
    public abstract void UpdatePhysicsDrivetrain(float deltaTime, float driveTorque, float brakeTorque);
    public abstract void UpdatePhysicsPost();

    // --- Add to BrushWheel fields ---
    [Header("Spin Detection")]
    [Tooltip("Slip ratio above this counts as wheelspin when on-ground.")]
    public float spinSlipThreshold = 0.12f;   // ~12% slip

    [Tooltip("Min angular speed (rad/s) to count as spinning when airborne.")]
    public float spinMinOmegaAir = 10f;       // ~95 RPM
    public bool isSpinning;
}
