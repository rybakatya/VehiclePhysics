using UnityEngine;

public class BrushWheel : WheelBase
{
    public Rigidbody vehicleBody;
    public WheelData wheelDataDTO;





    private Suspension suspension;
    public BrushTireData tireData;
    [HideInInspector] public Vector3 fX, fY;  // Force vectors in world coords (longitudinal and lateral)
    [HideInInspector] public float Fx, Fy, Mz;
   

    const float DEG2RAD = Mathf.Deg2Rad;
    const float EPSILON = 1e-6f;

    private void Start()
    {
        suspension = GetComponent<Suspension>();

        camber = 0f;
    }

    void UpdateIsSpinning()
    {
        if (suspension.IsWheelOnGround)
        {
            // Wheelspin if forward patch speed is non-trivial AND slip ratio is above threshold
            float vLong = Mathf.Abs(linearVelocityLocal.z);
            isSpinning = (slipRatio > spinSlipThreshold);
        }
        else
        {
            isSpinning = false;
        }
    }
    // Pre-update: compute wheel motion relative to ground
    public override void UpdatePhysicsPre(float deltaTime)
    {
        if (suspension.IsWheelOnGround)
        {
            // Calculate the wheel patch velocity in local wheel coordinates
            GetWheelMotionOnGround(suspension.hit);
        }
        else
        {
            // Wheel is off the ground, no contact forces
            ResetContactForces();
        }
    }

  

    // Main physics update: drivetrain (torques) and tire forces
    public override void UpdatePhysicsDrivetrain(float deltaTime, float driveTorque, float brakeTorque)
    {
        // Integrate wheel rotation from drive and brake torques, accounting for friction torque from tire
        if (suspension.IsWheelOnGround)
        {
            // Calculate slips based on wheel and ground motion
            CalculateSlip();  // updates slipRatio and slipAngle (degrees)
            slipPercentage = slipRatio * 100f;
            sideSlip = slipAngle;  // (store slip angle in degrees for telemetry)
            // Convert vertical force to kN for reference (as in original code)
            Fz = suspension.fZ.magnitude * 0.001f;

            // Compute tire forces using brush model
            CalcBrushForces();
            
            // Apply friction forces at the contact point
            fX = Fx * longitudinalDir;  // longitudinal force vector
            fY = Fy * lateralDir;       // lateral force vector

            // Tire friction generates a torque on the wheel that opposes its rotation
            float frictionTorque = Fx * wheelDataDTO.data.wheelRadius;
            // Determine the direction of braking torque to always oppose wheel rotation


            float brakeSign = (Mathf.Abs(wheelAngularVelocity) > 0.1f)
                    ? Mathf.Sign(wheelAngularVelocity)
                    : Mathf.Sign(driveTorque);
            if (brakeTorque == 0f) brakeSign = 0f;   // no brake, no sign

            // Net wheel torque = drive torque (engine) - friction torque (from tire) - brake torque
            float netTorque = driveTorque - frictionTorque - brakeTorque * brakeSign;
            // Angular acceleration = net torque / wheel inertia
            float wheelAngularAcceleration = netTorque / wheelDataDTO.data.wheelInertia;
            // Integrate wheel angular velocity
            wheelAngularVelocity += wheelAngularAcceleration * deltaTime;

            // If wheel speed is very low and braking force exceeds drive, stop the wheel completely
            if (Mathf.Abs(wheelAngularVelocity) < 0.05f && brakeTorque > Mathf.Abs(driveTorque - frictionTorque))
            {
                wheelAngularVelocity = 0f;
            }
        }
        else
        {
            float brakeSign = (Mathf.Abs(wheelAngularVelocity) > 0.1f)
                    ? Mathf.Sign(wheelAngularVelocity)
                    : Mathf.Sign(driveTorque);
            if (brakeTorque == 0f) brakeSign = 0f;   // no brake, no sign

            float netTorque = driveTorque - brakeTorque * brakeSign;
            float wheelAngularAcceleration = netTorque / wheelDataDTO.data.wheelInertia;
            wheelAngularVelocity += wheelAngularAcceleration * deltaTime;
            // (Fx, Fy remain zero when not on ground)
            Fx = Fy = 0f;
        }
        UpdateIsSpinning();
        
    }

   

    // Post-update: apply the computed forces to the vehicle’s rigidbody
    public override void UpdatePhysicsPost()
    {
        if (suspension.IsWheelOnGround)
        {
            // Apply both longitudinal and lateral forces at the contact point on the vehicle body
            vehicleBody.AddForceAtPosition(fX + fY, suspension.hit.point);
        }
    }
    float vLong;
    float vLat;


    void CalculateSlip()
    {
        float r = wheelDataDTO.data.wheelRadius;

        vLong = linearVelocityLocal.z;  // forward (+) / backward (-)
        vLat = linearVelocityLocal.x;  // to the left (+) if lateralDir is right-handed
        float wCirc = wheelAngularVelocity * r;

        // Low-speed static gate (prevents idle creep without changing high-speed feel)
        const float V_STATIC = 0.20f; // m/s
        if (Mathf.Abs(vLong) < V_STATIC && Mathf.Abs(vLat) < V_STATIC && Mathf.Abs(wCirc) < V_STATIC)
        {
            slipRatio = 0f;
            slipAngle = 0f;
            return;
        }

        // Use |vLong| for both kappa denom and alpha so reverse doesn't flip signs/explode
        float vAbsLong = Mathf.Max(0.3f, Mathf.Abs(vLong));  // robust denom at crawl

        // Longitudinal slip ratio (same as yours, but with |vLong|)
        slipRatio = (wCirc - vLong) / vAbsLong;

        // CRUCIAL: slip angle should not jump by 180° when reversing.
        // Using |vLong| constrains α to (-90..+90) regardless of reverse/forward.
        slipAngle = Mathf.Atan2(-vLat, vAbsLong) * Mathf.Rad2Deg;
    }


    // Calculate tire forces Fx, Fy (and aligning moment Mz) using the brush model
    void CalcBrushForces()
    {
        // Get slips in proper units
        float kappa = slipRatio;
        float alpha = slipAngle * DEG2RAD;  // convert slip angle to radians for tan()

        // Compute effective stiffness (bristle stiffness) based on tireStiffnessFactor and contact patch:contentReference[oaicite:20]{index=20}
        float stiffness = 500000f * tireData.tireStiffnessFactor * (tireData.contactPatchLength * tireData.contactPatchLength);
        // Vertical force (N) from suspension (Fz was stored in kN for reference)
        float Fz_N = suspension.fZ.magnitude;
        // Coulomb friction force limit
        float friction = tireData.frictionCoefficient * Fz_N;

        // If no load or no slip, no force
        if (Fz_N < EPSILON || (Mathf.Abs(kappa) < EPSILON && Mathf.Abs(alpha) < EPSILON))
        {
            Fx = 0f;
            Fy = 0f;
            Mz = 0f;
            return;
        }

        // Combined deflection of bristles:contentReference[oaicite:21]{index=21}
        float deflect = Mathf.Sqrt((stiffness * kappa) * (stiffness * kappa)
                                   + (stiffness * Mathf.Tan(alpha)) * (stiffness * Mathf.Tan(alpha)));

        if (deflect < EPSILON)
        {
            // Extremely small deflection (should be caught by slip check above) – no force
            Fx = 0f;
            Fy = 0f;
            Mz = 0f;
            return;
        }

        // Critical sticking length in contact patch:contentReference[oaicite:22]{index=22}
        // (Determines if entire patch can stick or if sliding occurs)
        float crit_length = (friction * (1f - kappa) * tireData.contactPatchLength) / (2f * deflect);

        if (crit_length >= tireData.contactPatchLength)
        {
            // **Full adhesion region**: entire contact patch is sticking (no sliding)
            // Forces grow with slip (approximately linear for small slips)
            Fx = stiffness * kappa / Mathf.Max(EPSILON, (1f - kappa));
            Fy = stiffness * Mathf.Tan(alpha) / Mathf.Max(EPSILON, (1f - kappa));
        }
        else
        {
            // **Partial sliding region**: some of the patch has exceeded μFz and is sliding
            // Compute the "brushy" factor (from integrated bristle deformation):contentReference[oaicite:23]{index=23}
            float brushy = (1f - (friction * (1f - kappa) / (4f * deflect))) / deflect;
            // Tire forces capped by friction
            Fx = friction * stiffness * kappa * brushy;
            Fy = friction * stiffness * Mathf.Tan(alpha) * brushy;
        }

        // Aligning moment (self-aligning torque) can be estimated by tire trail * Fy.
        // For simplicity, assume pneumatic trail proportional to remaining stick length:
        float stickLength = Mathf.Min(crit_length, tireData.contactPatchLength);
        float trail = (stickLength / 2f);  // simple approximation: half of sticking region

        // Hard friction circle (or ellipse if you prefer) – preserves handling, avoids runaway

        float Fmax = tireData.frictionCoefficient * Fz_N;
        float mag = Mathf.Sqrt(Fx * Fx + Fy * Fy);
        if (mag > Fmax)
        {
            float s = Fmax / (mag + EPSILON);
            Fx *= s;
            Fy *= s;
        }



        Mz = -trail * Fy;  // aligning torque: negative sign for right-hand rule (Fy * trail behind wheel center)
    }

    void GetWheelMotionOnGround(RaycastHit hit)
    {
        Vector3 vPatch = vehicleBody.GetPointVelocity(hit.point);
        Vector3 n = hit.normal;

        // Wheel's (steer-aware) forward projected to ground:
        Vector3 longDirWheel = Vector3.ProjectOnPlane(transform.forward, n).normalized;

        // Chassis forward projected to ground:
        Vector3 longDirChassis = Vector3.ProjectOnPlane(vehicleBody.transform.forward, n).normalized;

        // If wheel’s forward points “backward” vs chassis, flip it (preserves steering, fixes sign)
        if (Vector3.Dot(longDirWheel, longDirChassis) < 0f)
            longDirWheel = -longDirWheel;

        Vector3 latDirWheel = Vector3.Cross(n, longDirWheel).normalized;

        longitudinalDir = longDirWheel;
        lateralDir = latDirWheel;

        // Local patch velocity (X=lateral, Z=longitudinal)
        linearVelocityLocal = new Vector3(
            Vector3.Dot(vPatch, lateralDir),
            0f,
            Vector3.Dot(vPatch, longitudinalDir)
        );
    }


    Vector3 longitudinalDir;
    Vector3 lateralDir;
    void ResetContactForces()
    {
        // Reset forces when wheel is off-ground
        slipRatio = 0f; 
        slipAngle = 0f;
        Fx = 0f;
        Fy = 0f;
        Mz = 0f;
        fX = Vector3.zero;
        fY = Vector3.zero;
    }




  

}
