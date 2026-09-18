using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform target;              // the object to follow (we'll drag the Player in)
    public float smoothSpeed = 5f;        // higher = snappier, lower = more lag/smoothing
    public Vector3 offset = new Vector3(0f, 0f, -10f); // stays behind the car in Z so camera can see it

    void FixedUpdate()
    {
        Vector3 desiredPosition = target.position + offset;
        Vector3 smoothedPosition = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed * Time.deltaTime);
        transform.position = smoothedPosition;
    }
}