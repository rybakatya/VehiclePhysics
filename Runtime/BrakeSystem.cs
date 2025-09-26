using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BrakeSystem : MonoBehaviour
{
    public BrakeData brakeDataDTO;

    [HideInInspector] public RuntimeBrakeData brakeData;
    [Header("Wheels")]
    public WheelBase[] frontWheels;
    public WheelBase[] rearWheels;

    public Suspension[] frontSprings;
    public Suspension[] rearSprings;

    [Header("Debug")]
    public bool showDebug = false;
    public float[] wheelBrakeTorques;
    public bool absActive = false;

    // Internal
    bool[] wheelABSActive;
    float absTimer = 0.0f;
    float brakeInput = 0f;
    float handbrakeInput = 0f;

    public void Initialize()
    {
        brakeData = brakeDataDTO.brakeData;
        int totalWheels = frontWheels.Length + rearWheels.Length;
        wheelBrakeTorques = new float[totalWheels];
        wheelABSActive = new bool[totalWheels];
    }

    // Called from Vehicle.Update() with input
    public void UpdateInputs(float brake, float handbrake)
    {
        float targetBrake = Mathf.Max(brake, 0f);
        brakeInput = brake;
        handbrakeInput = handbrake;

        if (targetBrake <= 0.01f) brakeInput = 0f;
    }

    // Called from Vehicle.FixedUpdate()
    public void UpdatePhysics(float deltaTime)
    {
        CalculateBrakeTorques();
    }

    void CalculateBrakeTorques()
    {
        float totalBrakeForce = brakeInput * brakeData.maxBrakeTorque;
        float frontBrakeForce = totalBrakeForce * brakeData.brakeBalance;
        float rearBrakeForce = totalBrakeForce * (1.0f - brakeData.brakeBalance);

        // Add handbrake (rear only)
        rearBrakeForce += handbrakeInput * brakeData.handbrakeTorque;

        float frontTorquePerWheel = frontWheels.Length > 0 ? frontBrakeForce / frontWheels.Length : 0f;
        float rearTorquePerWheel = rearWheels.Length > 0 ? rearBrakeForce / rearWheels.Length : 0f;

        if (brakeData.useABS && (brakeInput > 0.01f || handbrakeInput > 0.01f))
            ApplyABS(ref frontTorquePerWheel, ref rearTorquePerWheel);

        // Store torques
        for (int i = 0; i < frontWheels.Length; i++)
            wheelBrakeTorques[i] = frontTorquePerWheel;
        for (int i = 0; i < rearWheels.Length; i++)
            wheelBrakeTorques[frontWheels.Length + i] = rearTorquePerWheel;
    }

    void ApplyABS(ref float frontTorque, ref float rearTorque)
    {
        absActive = false;
        absTimer += Time.fixedDeltaTime;

        for (int i = 0; i < frontWheels.Length; i++)
            wheelABSActive[i] = IsWheelLocking(frontWheels[i], frontSprings[i].IsWheelOnGround) ? (absActive = true) : false;

        for (int i = 0; i < rearWheels.Length; i++)
            wheelABSActive[frontWheels.Length + i] = IsWheelLocking(rearWheels[i], rearSprings[i].IsWheelOnGround) ? (absActive = true) : false;

        if (absActive)
        {
            float absModFactor = 0.5f + 0.5f * Mathf.Sin(absTimer * brakeData.absModulation);
            bool frontABS = false, rearABS = false;

            for (int i = 0; i < frontWheels.Length; i++) if (wheelABSActive[i]) frontABS = true;
            for (int i = 0; i < rearWheels.Length; i++) if (wheelABSActive[frontWheels.Length + i]) rearABS = true;

            if (frontABS) frontTorque *= absModFactor;
            if (rearABS) rearTorque *= absModFactor;
        }
    }

    bool IsWheelLocking(WheelBase wheel, bool grounded)
    {
        if (grounded) return false;

        float wheelSpeed = Mathf.Abs(wheel.wheelAngularVelocity * wheel.wheelData.wheelRadius);
        float vehicleSpeed = Mathf.Abs(wheel.linearVelocityLocal.z);

        if (vehicleSpeed < 2.0f || (brakeInput < 0.05f && handbrakeInput < 0.05f)) return false;

        float slipRatio = vehicleSpeed > 0.5f ? Mathf.Abs(wheelSpeed - vehicleSpeed) / vehicleSpeed : 0f;
        return slipRatio > brakeData.absThreshold;
    }

    public float GetBrakeTorqueForWheel(int wheelIndex)
    {
        if (wheelIndex < 0 || wheelIndex >= wheelBrakeTorques.Length) return 0f;
        return wheelBrakeTorques[wheelIndex];
    }
}
