using UnityEngine;
using UnityEngine.InputSystem;

public class VehicleInput : Driver
{
    public InputActionAsset inputActions; // assign your InputActionAsset here (the asset itself)
    private InputActionMap vehicleMap;

    private InputAction throttleAction;
    private InputAction brakeAction;
    private InputAction handbrakeAction;
    private InputAction clutchAction;
    private InputAction steerAction;
    private InputAction startAction;
    private InputAction shiftUpAction;
    private InputAction shiftDownAction;

    public override void Initialize()
    {
        vehicleMap = inputActions.FindActionMap("Vehicle", true); // replace with your map name

        // Grab actions by name
        throttleAction = vehicleMap.FindAction("Throttle", true);
        brakeAction = vehicleMap.FindAction("Brake", true);
        handbrakeAction = vehicleMap.FindAction("Handbrake", true);
        clutchAction = vehicleMap.FindAction("Clutch", true);
        steerAction = vehicleMap.FindAction("Steer", true);
        startAction = vehicleMap.FindAction("Starter", true);
        shiftUpAction = vehicleMap.FindAction("ShiftUp", true);
        shiftDownAction = vehicleMap.FindAction("ShiftDown", true);
    }


    public override void Tick()
    {
        throttleValue = throttleAction.ReadValue<float>();
        brakeValue = brakeAction.ReadValue<float>();
        handbrakeValue = handbrakeAction.ReadValue<float>();
        clutchValue = clutchAction.ReadValue<float>();
        steerValue = steerAction.ReadValue<float>();
        startValue = startAction.IsPressed();
        shiftUpValue = shiftUpAction.WasPressedThisFrame();
        shiftDownValue = shiftDownAction.WasPressedThisFrame();

    }
}
