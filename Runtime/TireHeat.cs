using UnityEngine;

public class TireHeat : MonoBehaviour
{
    public WheelBase wheel;
    public ParticleSystem smoke;
    bool isSlipping = false;
    float startSlipTime;

    private void Update()
    {
        if(wheel.isSpinning == true && isSlipping == false)
        {
            isSlipping = true;
            startSlipTime = Time.time;
        }

        if(isSlipping && wheel.isSpinning == false)
        {
            isSlipping = false;
            if (smoke.isPlaying)
                smoke.Stop();
        }
        

        if(wheel.isSpinning == true && isSlipping == true)
        {
            if(Time.time - startSlipTime > 0.3f)
            {
                if (smoke.isPlaying == false)
                    smoke.Play();
            }
        }

    }


}