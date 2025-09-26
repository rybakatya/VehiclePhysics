using UnityEngine;
using UnityEditor;

// === Suspension Class ===
public class Suspension : MonoBehaviour
{
    public Rigidbody vehicleBody;
    public SuspensionData suspensionDataDTO;
    public WheelData wheelDataDTO;
    [HideInInspector] public RuntimeSuspensionData suspensionData;
    [HideInInspector] public RuntimeWheelData wheelData;

    [HideInInspector] private bool isGrounded;
    [HideInInspector] public float currentLength;
    [HideInInspector] public Vector3 fZ;
    [HideInInspector] public RaycastHit hit;

    private float lastLength;

    private void Start()
    {
        wheelData = wheelDataDTO.data;
        suspensionData = suspensionDataDTO.data;
    }

    public bool IsWheelOnGround => isGrounded;
    public void UpdateSuspension(float deltaTime)
    {
        if (Physics.Raycast(transform.position, -transform.up, out hit,
            suspensionData.restLength + wheelData.wheelRadius, suspensionData.layerMask))
        {
            isGrounded = true;
            currentLength = Mathf.Clamp(hit.distance - wheelData.wheelRadius, suspensionData.minLength, suspensionData.maxLength);

            float springDisplacement = suspensionData.restLength - currentLength;
            float springForce = springDisplacement * suspensionData.springStiffness;

            float springVelocity = (lastLength - currentLength) / deltaTime;
            float damperForce = springVelocity * suspensionData.damperStiffness;

            fZ = hit.normal.normalized * (springForce + damperForce);
            lastLength = currentLength;

            vehicleBody.AddForceAtPosition(fZ, transform.position);
        }
        else
        {
            isGrounded = false;
            lastLength = currentLength = suspensionData.restLength;
            fZ = Vector3.zero;
        }
    }
}