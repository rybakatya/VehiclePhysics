using UnityEngine;

public abstract class Driver : MonoBehaviour
{
    protected float throttleValue;
    protected float brakeValue;
    protected float handbrakeValue;
    protected float clutchValue;
    protected float steerValue;
    protected bool startValue;
    protected bool shiftUpValue;
    protected bool shiftDownValue;

    public float ThrottleValue { get => throttleValue; set { throttleValue = value; }  }
    public float BrakeValue { get => brakeValue; }
    public float HandbrakeValue { get => handbrakeValue; }
    public float ClutchValue { get => clutchValue; }
    public float SteerValue { get => steerValue; }
    public bool StartValue { get => startValue; }
    public bool ShiftUpValue { get => shiftUpValue; }
    public bool ShiftDownValue { get => shiftDownValue; }

    public abstract void Initialize();
    public abstract void Tick();
}
