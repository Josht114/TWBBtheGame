using UnityEngine;

/// <summary>Spinning pickup that scores when the player touches it.</summary>
public class Coin : MonoBehaviour
{
    [SerializeField] private float spinSpeed = 120f;

    private void Update() => transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        GetComponent<Collider>().enabled = false;
        GameManager.Instance.CollectCoin();
        Destroy(gameObject);
    }
}
