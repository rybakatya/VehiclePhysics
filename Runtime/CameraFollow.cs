using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [Header("Target")]
    public Transform target; // assign the vehicle transform here

    public float smoothSpeed = 250;
    

    private void LateUpdate()
    {
        if (!target) return;

        var pos = Vector3.Lerp(transform.position, target.position, Time.deltaTime * smoothSpeed);
        var rot = Quaternion.Lerp(transform.rotation, target.rotation, Time.deltaTime * smoothSpeed);
        transform.SetPositionAndRotation(target.position, target.rotation); 
    }
}
