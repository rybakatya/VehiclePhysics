using UnityEngine;

public class GaugeNeedle : MonoBehaviour
{
    public enum Axis { X, Y, Z }

    [Header("Refs")]
    public Transform needle;

    [Header("Value Range")]
    public float minValue = 0f;
    public float maxValue = 8000f;
    public float input; // set this each frame

    [Header("Angles (degrees)")]
    public Axis axis = Axis.Z;
    public float angleAtMin = 220f;  // dial start angle
    public float angleAtMax =  -40f; // dial end angle (can cross 0/360)

    [Header("Dial Direction")]
    [Tooltip("True = travel from Min to Max clockwise; False = counter-clockwise.")]
    public bool clockwise = true;

    [Header("Smoothing")]
    public bool smooth = true;
    [Tooltip("Max needle speed in degrees per second along the dial arc.")]
    public float slewRateDegPerSec = 1440f;

    // --- internal state ---
    float _s;           // smoothed [0..1] value
    bool  _initialized; // first-frame latch

    void Update()
    {
        if (!needle) return;

        // 1) Normalize input to [0..1]
        if (input < 0)
            input = input * -1;
        float clamped = Mathf.Clamp(input, minValue, maxValue);
        float tTarget = (maxValue <= minValue) ? 0f : Mathf.InverseLerp(minValue, maxValue, clamped);

        // 2) Compute a single, consistent dial arc from angleAtMin -> angleAtMax
        //    cwDist = clockwise distance in [0..360)
        float cwDist = Mathf.Repeat(angleAtMax - angleAtMin, 360f);
        // Choose arc direction: CW uses +cwDist, CCW uses -(360 - cwDist)
        float span = clockwise ? cwDist : (cwDist - 360f); // CW positive, CCW negative; can be >180° in magnitude

        // 3) Smooth the VALUE (t), not the angles — avoids wrap issues and direction flips
        if (!_initialized)
        {
            _s = tTarget; // snap on first frame
            _initialized = true;
        }
        else if (smooth)
        {
            // Convert deg/sec into fraction/sec along the chosen span
            float absSpan = Mathf.Max(0.0001f, Mathf.Abs(span));
            float slewFracPerSec = slewRateDegPerSec / absSpan; // how fast we can traverse [0..1]
            _s = Mathf.MoveTowards(_s, tTarget, slewFracPerSec * Time.deltaTime);
        }
        else
        {
            _s = tTarget;
        }

        // 4) Final angle along the dial arc, then write only the chosen axis
        float angle = angleAtMin + span * _s;           // unwrapped
        float display = Mathf.Repeat(angle, 360f);      // wrap to [0..360)

        Vector3 e = needle.localEulerAngles;
        switch (axis)
        {
            case Axis.X: e.x = display; break;
            case Axis.Y: e.y = display; break;
            case Axis.Z: e.z = display; break;
        }
        needle.localEulerAngles = e;
    }
}
