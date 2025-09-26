using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Windows;


public class Vehicle : MonoBehaviour
{
    float deltaTime;
    const int SUBSTEPS = 100; //(physics stable @ physics freq. * substeps = 5000+ Hz)
    float subDeltaTime;
    public VehicleData data;
    public Driver input;
    public Engine engine;
    public Clutch clutch;
    public Gearbox gearbox;
    public Differential differential;

    public Suspension[] suspensions;
    public WheelBase[] wheels;
    public Steering[] steerings;
    public Visuals[] visuals;
    public EngineAudio engineAudio;
    public BrakeSystem brakeSystem;

    public Antirollbar frontRollbar;
    public Antirollbar backRollbar;




    float throttleInput;
    
    float clutchInput;
    
    float steeringInput;
    
    
    float starterInput;





    public Rigidbody rb;
    void Start()
    {
        rb = GetComponent<Rigidbody>();
        for (int i = 0; i < wheels.Length; i++)
        {
            steerings[i].Initialize(data.dimensions.wheelBase, data.dimensions.rearTrackLength, data.dimensions.turningRadius);
            visuals[i].Initialize(wheels[i], suspensions[i], steerings[i]);
        }

        input.Initialize();
        brakeSystem.Initialize();
        engine.Initialize();
        gearbox.Initialize();
        engineAudio.Initialize();
    }
    float brakeInput;
    float handBrakeInput;
    void Update()
    {
        input.Tick();
        //Update inputs
        throttleInput = Mathf.MoveTowards(throttleInput, Mathf.Max(input.ThrottleValue, 0.0f), Time.deltaTime * data.inputModifiers.throttleSensitivity);
        brakeInput = Mathf.MoveTowards(brakeInput, Mathf.Max(input.BrakeValue, 0.0f), Time.deltaTime * data.inputModifiers.brakeSensitivity);
        handBrakeInput = Mathf.MoveTowards(handBrakeInput, Mathf.Max(input.HandbrakeValue, 0.0f), Time.deltaTime * data.inputModifiers.handBrakeSensitivity);
        float handbrake = input.HandbrakeValue;
        brakeSystem.UpdateInputs(brakeInput, handbrake);


        clutchInput = Mathf.MoveTowards(clutchInput, System.Convert.ToSingle(input.ClutchValue), Time.deltaTime * data.inputModifiers.clutchSensitivity);
        if(engine.engineRPM < engine.engineData.idleRPM)
        {
            clutchInput = 1;
        }
        steeringInput = input.SteerValue;
        starterInput = System.Convert.ToSingle(input.StartValue);
        if (input.ShiftUpValue)
        {
            StartCoroutine(gearbox.ShiftUp());
        }
        if (input.ShiftDownValue)
        {
            StartCoroutine(gearbox.ShiftDown());
        }
    }
    void DrawArrow(Vector3 from, Vector3 vec, Color col)
    {
        if (vec.sqrMagnitude < 1e-8f) return;
        Vector3 to = from + vec;
        Gizmos.color = col;
        Gizmos.DrawLine(from, to);

        // arrowhead
        Vector3 dir = vec.normalized;
        Vector3 side = Vector3.Cross(dir, Vector3.up);
        if (side.sqrMagnitude < 1e-6f) side = Vector3.Cross(dir, Vector3.right);
        side.Normalize();
        float len = vec.magnitude;
        float head = Mathf.Clamp(len * 0.18f, 0.02f, 0.25f);
        Vector3 h1 = (-dir + 0.5f * side).normalized * head;
        Vector3 h2 = (-dir - 0.5f * side).normalized * head;
        Gizmos.DrawLine(to, to + h1);
        Gizmos.DrawLine(to, to + h2);
    }
    private void OnDrawGizmos()
    {
        DrawArrow(transform.position, rb.linearVelocity, Color.cyan);
    }

    public float stickyThreshold = 0.4f;
    void FixedUpdate()
    {

        var time = Time.time;
        if (time > 3.0f)
        {
            float speed = rb.linearVelocity.magnitude;
            if (speed <= stickyThreshold && throttleInput < 0.1f)
            {
                rb.isKinematic = true;
            }

            if (rb.isKinematic)
            {
                if (throttleInput > 0.0f)
                {
                    rb.isKinematic = false;
                }

            }
        }
        deltaTime = Time.fixedDeltaTime;
        subDeltaTime = deltaTime / (float)SUBSTEPS;

        //Pre-Drivetrain loop
        for (int i = 0; i < wheels.Length; i++)
        {
            suspensions[i].UpdateSuspension(deltaTime);
            wheels[i].UpdatePhysicsPre(deltaTime);
            steerings[i].UpdatePhysics(steeringInput);
        }
        Vector2 driveTorques = Vector2.zero;
        //Drivetrain loop (RWD)
        for (int i = 0; i < SUBSTEPS; i++)
        {
            engine.UpdatePhysics(subDeltaTime, throttleInput, starterInput, clutch.clutchTorque);
            if (engine.engineRPM < engine.engineDataDTO.data.idleRPM - 200)
                clutchInput = 1;
            clutch.UpdatePhysics(clutchInput, brakeInput, engine.engineRPM, gearbox.inGear, engine.angularVelocity, gearbox.GetUpstreamAngularVelocity(differential.GetUpstreamAngularVelocity(new Vector2(wheels[2].wheelAngularVelocity, wheels[3].wheelAngularVelocity))));
            gearbox.UpdatePhysics();

            brakeSystem.UpdatePhysics(subDeltaTime);
            // Get drive torques

            driveTorques = differential.GetDownstreamTorque(gearbox.GetDownstreamTorque(clutch.clutchTorque));
            wheels[0].UpdatePhysicsDrivetrain(subDeltaTime, 0.0f, brakeSystem.GetBrakeTorqueForWheel(0));
            wheels[1].UpdatePhysicsDrivetrain(subDeltaTime, 0.0f, brakeSystem.GetBrakeTorqueForWheel(1));
            wheels[2].UpdatePhysicsDrivetrain(subDeltaTime, driveTorques.x, brakeSystem.GetBrakeTorqueForWheel(2));
            wheels[3].UpdatePhysicsDrivetrain(subDeltaTime, driveTorques.y, brakeSystem.GetBrakeTorqueForWheel(3));

        }
        frontRollbar.ApplyAntiRollForce();
        backRollbar.ApplyAntiRollForce();
        //Post-Drivetrain loop
        for (int i = 0; i < wheels.Length; i++)
        {
            wheels[i].UpdatePhysicsPost();
        }

        float forwardVelocity = Vector3.Dot(rb.linearVelocity, rb.transform.forward);
        rb.AddForce(Vector3.down *  ((forwardVelocity * forwardVelocity) * data.aero.downForce));
    }

    
    void LateUpdate()
    {
        //Update misc.
        for (int i = 0; i < visuals.Length; i++)
        {
            visuals[i].UpdateVisuals(Time.deltaTime);
        }
        engineAudio.UpdateAudio();
    }
}