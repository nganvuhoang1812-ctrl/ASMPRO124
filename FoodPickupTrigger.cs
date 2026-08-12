using UnityEngine;

/// <summary>
/// Gắn trên GameObject con có Collider2D Is Trigger.
/// Khi Player chạm vào, gửi thông tin về FoodPickup ở object cha.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class FoodPickupTrigger : MonoBehaviour
{
    [SerializeField]
    private FoodPickup foodPickup;

    private Collider2D pickupCollider;

    private void Awake()
    {
        pickupCollider =
            GetComponent<Collider2D>();

        pickupCollider.isTrigger = true;

        if (foodPickup == null)
        {
            foodPickup =
                GetComponentInParent<FoodPickup>();
        }
    }

    private void OnTriggerEnter2D(
        Collider2D other)
    {
        if (foodPickup == null)
        {
            return;
        }

        foodPickup.TryPickup(other);
    }
}