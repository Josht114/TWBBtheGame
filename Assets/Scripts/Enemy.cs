using UnityEngine;

/// <summary>Chases the player and ends the game on contact.</summary>
[RequireComponent(typeof(Rigidbody))]
public class Enemy : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private float speed = 3f;

    private Rigidbody body;

    private void Awake() => body = GetComponent<Rigidbody>();

    private void FixedUpdate()
    {
        Vector3 direction = target.position - body.position;
        direction.y = 0f;
        Vector3 velocity = direction.normalized * speed;
        velocity.y = body.linearVelocity.y;
        body.linearVelocity = velocity;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Player")) GameManager.Instance.PlayerCaught();
    }
}
