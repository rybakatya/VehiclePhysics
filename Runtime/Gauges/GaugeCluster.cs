using UnityEngine;

public class GaugeCluster : MonoBehaviour
{

    public Engine engine;
    public WheelBase[] poweredWheels;

    public GaugeNeedle tachometer;
    public GaugeNeedle speedo;

    private void Update()
    {
        tachometer.input = engine.engineRPM;
        float combinedSpeed = 0.0f;
        for (int i = 0; i < poweredWheels.Length; i++)
        {
            var av = poweredWheels[i].wheelAngularVelocity;
            var wr = poweredWheels[i].wheelData.wheelRadius;


            // rad/s -> linear speed (m/s), given radius in meters
            float wheelMS = av * wr;

            // m/s -> mph
            float wheelMPH = wheelMS * 2.2369363f;
            combinedSpeed += wheelMPH;
        }
    
        speedo.input = combinedSpeed / poweredWheels.Length;
    }
}
