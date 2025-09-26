using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public class Steering : MonoBehaviour
{
    public enum SteeringBehavior { Left, Right, Disabled };
    public Rigidbody body;
    [Header("Inputs")]
    public SteeringBehavior steeringBehavior;
    float wheelbase; //Distance between front and rear wheels
    float rearTrackLength; //Distance between the left and right rear wheels
    float turningRadius; //Search up online or set to your preference to control max steering angle

    public AnimationCurve steeringAtSpeedCurve;

    [Header("Outputs")]
    public float steerAngle;

    public void Initialize(float argWheelBase, float argRearTrackLength, float argTurningRadius)
    {
        wheelbase = argWheelBase;
        rearTrackLength = argRearTrackLength;
        turningRadius = argTurningRadius;
    }
#if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        Handles.Label(transform.root.position + new Vector3(0, 1, 0), angleDeg.ToString());
    }
#endif
    float angleDeg;
    public void UpdatePhysics(float steeringInput)
    {
        
        float angleFromVelocityNormalized = 0f;

        
        Vector3 n = Vector3.up; 
        Vector3 vW = body.linearVelocity;                   
        Vector3 vP = Vector3.ProjectOnPlane(vW, n);          
        float speed = vP.magnitude;

        if (speed > 0.5f)
        {

            Vector3 longCh = Vector3.ProjectOnPlane(transform.root.forward, n).normalized;
            Vector3 latCh = Vector3.Cross(n, longCh).normalized;

           
            float angleDeg = Mathf.Atan2(
                Vector3.Dot(vP, latCh),
                Mathf.Abs(Vector3.Dot(vP, longCh)) + 1e-3f
            ) * Mathf.Rad2Deg;

            angleFromVelocityNormalized = Mathf.Clamp(angleDeg / Mathf.Max(1f, 35f), -1f, 1f);
            
            if(Mathf.Abs(steeringInput) > 0.2f)
                steeringInput *= steeringAtSpeedCurve.Evaluate(speed);
        }

       
        
        steeringInput = Mathf.Clamp(steeringInput + angleFromVelocityNormalized, -1f, 1f);


       
        float inner = Mathf.Atan(wheelbase / (turningRadius + (rearTrackLength / 2.0f))) * Mathf.Rad2Deg * steeringInput;
        float outer = Mathf.Atan(wheelbase / (turningRadius - (rearTrackLength / 2.0f))) * Mathf.Rad2Deg * steeringInput;

        steerAngle = 0.0f;
        if (steeringBehavior != SteeringBehavior.Disabled)
        {
            if (steeringInput > 0.0f) //Turning Right
            {
                if (steeringBehavior == SteeringBehavior.Left) //Left wheel
                {
                    steerAngle = inner;
                }
                if (steeringBehavior == SteeringBehavior.Right) //Right wheel
                {
                    steerAngle = outer;
                }
            }
            if (steeringInput < 0.0f) //Turning Left
            {
                if (steeringBehavior == SteeringBehavior.Left) //Left wheel
                {
                    steerAngle = outer;
                }
                if (steeringBehavior == SteeringBehavior.Right) //Right wheel
                {
                    steerAngle = inner;
                }
            }

            
        }

        // IMPORTANT FOR LATERAL FRICTION!! Set the toplink's rotation accordingly; Allows there to be a lateral velocity at the contact patch
        transform.localRotation = Quaternion.Euler(new Vector3(transform.localEulerAngles.x, steerAngle, transform.localEulerAngles.z));
    }
}