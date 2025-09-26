using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Audio;

public class WheelAudio : MonoBehaviour
{
    public VehicleSoundBank soundbank;


    bool wasSpinning = false;

    public WheelBase wheel;
    private AudioSource source;

    public AudioMixerGroup mixer;
    private void Start()
    {
        source = wheel.transform.gameObject.AddComponent<AudioSource>();
        source.clip = soundbank.wheelSpin;
        source.playOnAwake = false;
        source.outputAudioMixerGroup = mixer;
        source.loop = true;
    }


    private void Update()
    {

        if(wasSpinning == false && wheel.isSpinning == true)
        {
            wasSpinning = true;
            source.Play();
        }
        if (source.isPlaying)
            source.volume = Mathf.Clamp(RemapTo01(wheel.slipAngle, 0, 45), 0.4f, 1);

        if(wasSpinning == true && wheel.isSpinning == false)
        {
            wasSpinning = false;
            source.Stop();
        }
    }

    float RemapTo01(float value, float inputMin, float inputMax)
    {
        // Ensure the input range is valid to avoid division by zero
        if (inputMax == inputMin)
        {
            return 1f; // Or handle as an error, depending on requirements
        }

        // Calculate the normalized value within the 0-1 range
        return (value - inputMin) / (inputMax - inputMin);
    }
}
