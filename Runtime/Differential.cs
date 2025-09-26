using UnityEngine;

public class Differential : MonoBehaviour
{
    public DifferentialData diffDataDTO;
    [HideInInspector] public RuntimeDifferentialData diffData;

    

    [Header("Wheel speed source (choose one)")]

    public WheelBase leftWheel;   
    public WheelBase rightWheel;
    [Tooltip("If your Wheel exposes RPM instead of rad/s, enable this.")]
    public bool wheelsProvideRPM = false;



    float leftOmegaRad;
    float rightOmegaRad;

    private void Start()
    {
        diffData = diffDataDTO.data;
    }

    public Vector2 GetDownstreamTorque(float argTorqueIn)
    {
        float total = argTorqueIn * diffData.finalDriveRatio;
        float left  = 0.5f * total;
        float right = 0.5f * total;


        Vector2 omega = ReadWheelOmegasRad();

        switch (diffData.type)
        {

            case DiffType.LSD:
            {
                float dOmega = omega.x - omega.y; 
                float lockCoef = (total >= 0f) ? diffData.lsdLockCoefAccel : diffData.lsdLockCoefDecel;

                float coupling = diffData.lsdPreloadNm + Mathf.Abs(dOmega) * lockCoef;
                coupling = Mathf.Min(coupling, diffData.lsdMaxCouplingNm);

                if (dOmega > 0f) { left -= coupling; right += coupling; }    
                else if (dOmega < 0f) { left += coupling; right -= coupling; }

                ApplyTbrClamp(total, diffData.lsdTorqueBiasRatio, ref left, ref right);
                break;
            }

            case DiffType.Locked:
            {
             
                float dOmega = omega.x - omega.y;
                float coupling = Mathf.Min(Mathf.Abs(dOmega) * diffData.lockStiffness, diffData.lockMaxCouplingNm);

                if (dOmega > 0f) { left -= coupling; right += coupling; }
                else if (dOmega < 0f) { left += coupling; right -= coupling; }

                ApplyTbrClamp(total, 10f, ref left, ref right);
                break;
            }
        }


        float sum = left + right;
        if (Mathf.Abs(sum) > 1e-6f)
        {
            float scale = total / sum;
            left *= scale; right *= scale;
        }
        else
        {
            left = right = 0f;
        }

        return new Vector2(left, right);
    }


    public float GetUpstreamAngularVelocity(Vector2 argAngularVelocityIn)
    {
        return (argAngularVelocityIn.x + argAngularVelocityIn.y) * 0.5f * diffData.finalDriveRatio;
    }





    Vector2 ReadWheelOmegasRad()
    {
        if (leftWheel != null && rightWheel != null)
        {
            float l = leftWheel.wheelAngularVelocity;
            float r = rightWheel.wheelAngularVelocity;
            if (wheelsProvideRPM)
            {
                const float TwoPiOver60 = 2f * Mathf.PI / 60f;
                l *= TwoPiOver60;
                r *= TwoPiOver60;
            }
            return new Vector2(l, r);
        }
        return new Vector2(leftOmegaRad, rightOmegaRad);
    }

    static void ApplyTbrClamp(float total, float tbr, ref float left, ref float right)
    {
        float absTotal = Mathf.Abs(total);
        if (absTotal < 1e-5f) { left = right = 0f; return; }

        float aL = Mathf.Abs(left);
        float aR = Mathf.Abs(right);
        float hi = Mathf.Max(aL, aR);
        float lo = Mathf.Min(aL, aR);

        if (lo < 1e-6f || hi > lo * tbr)
        {
            float sign = Mathf.Sign(total);
            float low  = absTotal / (1f + tbr); // hi = tbr*low, hi+low=total
            float high = absTotal - low;

            bool leftWasHigh = (aL >= aR);
            left  = sign * (leftWasHigh ? high : low);
            right = sign * (leftWasHigh ? low  : high);
        }
    }
}
