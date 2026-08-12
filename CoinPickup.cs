using UnityEngine;

// Đồng xu cần Collider2D để phát hiện Player nhặt.
[RequireComponent(typeof(Collider2D))]
public class CoinPickup : MonoBehaviour
{
    // ==================== CÀI ĐẶT TRONG INSPECTOR ====================

    [Header("Phần thưởng")]
    [SerializeField] private int coinAmount = 2;

    [Header("Âm thanh")]
    [SerializeField] private AudioClip pickupSound;
    [SerializeField, Range(0f, 1f)] private float volume = 1f;

    // ==================== TRẠNG THÁI ====================

    private bool collected;

    // ==================== HÀM UNITY ====================

    private void Reset()
    {
        // Tự đặt Collider2D thành Trigger khi thêm script vào đồng xu.
        Collider2D itemCollider = GetComponent<Collider2D>();

        if (itemCollider != null)
        {
            itemCollider.isTrigger = true;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Đồng xu đã được nhặt thì không xử lý lại.
        if (collected)
        {
            return;
        }

        PlayerInventory inventory = FindPlayerInventory(other);

        // Vật chạm vào không phải Player.
        if (inventory == null)
        {
            return;
        }

        CollectCoin(inventory);
    }

    // ==================== TÌM INVENTORY CỦA PLAYER ====================

    private PlayerInventory FindPlayerInventory(Collider2D other)
    {
        PlayerInventory inventory = other.GetComponent<PlayerInventory>();

        // Dùng khi Collider nằm trong Object con của Player.
        if (inventory == null)
        {
            inventory = other.GetComponentInParent<PlayerInventory>();
        }

        return inventory;
    }

    // ==================== NHẶT XU ====================

    private void CollectCoin(PlayerInventory inventory)
    {
        collected = true;

        inventory.AddCoins(coinAmount);
        PlayPickupSound();

        Destroy(gameObject);
    }

    private void PlayPickupSound()
    {
        if (pickupSound == null)
        {
            return;
        }

        AudioSource.PlayClipAtPoint(pickupSound, transform.position, volume);
    }
}
