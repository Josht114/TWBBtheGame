using UnityEngine;

/// <summary>Moves the player with WASD / arrow keys.</summary>
[RequireComponent(typeof(Rigidbody))]
public class PlayerController : MonoBehaviour
{
    [SerializeField] private float speed = 7f;

    private Rigidbody body;
    private Vector3 input;

    private void Awake() => body = GetComponent<Rigidbody>();

    private void Update()
    {
        input = new Vector3(Input.GetAxisRaw("Horizontal"), 0f, Input.GetAxisRaw("Vertical"));
        input = Vector3.ClampMagnitude(input, 1f);
    }

    private void FixedUpdate()
    {
        Vector3 velocity = input * speed;
        velocity.y = body.linearVelocity.y;
        body.linearVelocity = velocity;
    }
}
