using UnityEngine;

[System.Serializable]
public class Antirollbar : MonoBehaviour
{
    public SuspensionData suspensionDTO;
    [HideInInspector] public RuntimeSuspensionData suspensionData;
    public WheelBase leftWheel;
    public WheelBase rightWheel;
    public Suspension leftSpring;
    public Suspension rightSpring;
    private void Start()
    {
        suspensionData = suspensionDTO.data;
    }

    public Rigidbody rb;
    public void ApplyAntiRollForce()
    {
        if (leftWheel == null || rightWheel == null || rb == null) return;

        float leftTravel = 0f;
        float rightTravel = 0f;

        if (leftSpring.IsWheelOnGround)
            leftTravel = suspensionData.restLength - leftSpring.currentLength;

        if (rightSpring.IsWheelOnGround)
            rightTravel = suspensionData.restLength - rightSpring.currentLength;

        float antiRollForce = (leftTravel - rightTravel) * suspensionData.antiRollbarStiffness;

        if (leftSpring.IsWheelOnGround)
            rb.AddForceAtPosition(leftWheel.transform.up * -antiRollForce, leftWheel.transform.position);

        if (rightSpring.IsWheelOnGround)
            rb.AddForceAtPosition(rightWheel.transform.up * antiRollForce, rightWheel.transform.position);
    }
}
