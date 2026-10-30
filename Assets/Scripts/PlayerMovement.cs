using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    public float moveSpeed = 5f;      // how fast the car drives forward/back
    public float turnSpeed = 200f;    // how fast the car rotates

    private Rigidbody2D rb;           // reference to this object's physics body
    private float turnInput;
    private float moveInput;

    void Start()
    {
        // grab the Rigidbody2D attached to this GameObject, store it once
        rb = GetComponent<Rigidbody2D>();
    }

    void Update()
    {
        // read input every frame (but don't move the object yet — that happens in FixedUpdate)
        moveInput = Input.GetAxis("Vertical");   // W/S or Up/Down: -1 to 1
        turnInput = Input.GetAxisRaw("Horizontal"); // A/D or Left/Right: -1 to 1
    }

    void FixedUpdate()
    {
        // FixedUpdate runs on a fixed timestep, which is the correct place
        // to apply physics movement (Rigidbody), instead of Update.

        // move forward in whatever direction the car is currently facing
        Vector2 forwardMove = transform.up * moveInput * moveSpeed * Time.fixedDeltaTime;
        rb.MovePosition(rb.position + forwardMove);

        // rotate the car based on turn input (negative because positive Z rotation is counter-clockwise)
        float rotationAmount = -turnInput * turnSpeed * Time.fixedDeltaTime;
        rb.MoveRotation(rb.rotation + rotationAmount);
    }
}