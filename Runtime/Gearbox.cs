using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Gearbox : MonoBehaviour
{
    public GearboxData gearboxDataDTO;
    [HideInInspector] public RuntimeGearboxData gearboxData;
    public int currentGear;
    bool shifting;


    
    [HideInInspector]public bool inGear;
    private float currentGearRatio;
    // public string indicator;

    public void Initialize()
    {
        gearboxData = gearboxDataDTO.data;
        //Be in neutral on startup
        inGear = false;
        currentGear = 1;
    }

   

    public void UpdatePhysics()
    {
        
        if (inGear)
        {
            currentGearRatio = gearboxData.gearRatios[currentGear];
        }
        else
        {
            currentGearRatio = 0.0f;
        }
        if (currentGearRatio == 0.0f)
        {
            inGear = false;
        }

       
    }

    public float GetDownstreamTorque(float argTorque) //Uncomment once drivetrain is complete
    {
        return argTorque * currentGearRatio;
    }

    public float GetUpstreamAngularVelocity(float argAngularVelocity) //Uncomment once drivetrain is complete
    {
        return argAngularVelocity * currentGearRatio;
    }

    public IEnumerator ShiftUp()
    {
        if ((currentGear < gearboxData.gearRatios.Length - 1) && (!shifting)) //If not currently in top gear,
        {
            //Shift to neutral,
            // shiftUp = false;
            shifting = true;
            inGear = false;
            int nextGear = currentGear + 1;
            currentGear = 1;

            //Wait,
            yield return new WaitForSeconds(gearboxData.shiftDuration);

            //Shift up
            currentGear = nextGear;
            inGear = true;
            shifting = false;
        }
    }

    public IEnumerator ShiftDown()
    {
        if ((currentGear > 0) && (!shifting)) //If not currently in bottom gear,
        {
            //Shift to neutral,
            // shiftDown = false;
            shifting = true;
            inGear = false;
            int nextGear = currentGear - 1;
            currentGear = 1;

            //Wait,
            yield return new WaitForSeconds(gearboxData.shiftDuration);

            //Shift down
            currentGear = nextGear;
            inGear = true;
            shifting = false;
        }
    }
}