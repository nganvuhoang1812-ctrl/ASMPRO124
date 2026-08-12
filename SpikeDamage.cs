using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class SpikeDamage : MonoBehaviour
{
    [Header("Sát thương")]
    [SerializeField] private int damage = 10;

    [Header("Thời gian gây sát thương lại")]
    [SerializeField] private float damageInterval = 1f;

    private float nextDamageTime;

    private void OnTriggerStay2D(Collider2D other)
    {
        TryDamagePlayer(other.gameObject);
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        TryDamagePlayer(collision.gameObject);
    }

    private void TryDamagePlayer(GameObject target)
    {
        if (Time.time < nextDamageTime)
        {
            return;
        }

        PlayerHealth playerHealth =
            target.GetComponent<PlayerHealth>();

        if (playerHealth == null)
        {
            playerHealth =
                target.GetComponentInParent<PlayerHealth>();
        }

        if (playerHealth == null)
        {
            return;
        }

        nextDamageTime =
            Time.time + damageInterval;

        playerHealth.TakeDamage(damage);
    }
}