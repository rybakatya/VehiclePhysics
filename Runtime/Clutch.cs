using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Clutch : MonoBehaviour
{

    [HideInInspector] public RuntimeClutchData clutchData;
    public ClutchData clutchDataDTO;
    bool inGear;
    public float clutchEngagement;
    float velocityEngine;
    float velocityTransmission;
    [HideInInspector]public float slip;
    public float clutchTorque;

    private void Start()
    {
        clutchData = clutchDataDTO.data;
    }

    public bool useAutoClutch = true;
    public void UpdatePhysics(float clutchInput, float brakeInput, float rpm, bool argInGear, float argVelocityIn, float argVelocityOut)
    {
        
        inGear = argInGear;
        if(useAutoClutch == false)
            clutchEngagement = 1.0f - clutchInput;
        if (useAutoClutch == true)
            clutchEngagement = 1 - clutchData.clutchBiteRate.Evaluate(rpm);
        velocityEngine = argVelocityIn;
        velocityTransmission = argVelocityOut;


        if (inGear)
        {
            slip = velocityEngine - velocityTransmission;
        }
        else
        {
            slip = 0.0f;
        }
        if (brakeInput > 0)
            slip = 0;
        //Calculate torque
        float torque = clutchEngagement * slip * clutchData.clutchStiffness; //tau = omega * k
        clutchTorque += (torque - clutchTorque) * clutchData.clutchDamping; //Damping
        clutchTorque = Mathf.Clamp(clutchTorque, -clutchData.clutchTorqueCapacity, clutchData.clutchTorqueCapacity); //Make sure it doesn't exceed the torque capacity of the clutch
    }
}