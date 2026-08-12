using System.Collections;
using UnityEngine;

// Rương cần Collider2D để phát hiện Player chạm vào.
[RequireComponent(typeof(Collider2D))]
public class ChestReward : MonoBehaviour
{
    // ==================== CÀI ĐẶT TRONG INSPECTOR ====================

    [Header("Phần thưởng")]
    [SerializeField] private int coinReward = 10;
    [SerializeField] private bool requiresKey;

    [Header("Animation và âm thanh")]
    [SerializeField] private Animator animator;
    [SerializeField] private AudioClip openChestSound;

    [Header("Xu xuất hiện trên rương")]
    [SerializeField] private GameObject rewardCoinVisual;
    [SerializeField] private float rewardAppearDelay = 0.15f;
    [SerializeField] private float disappearDelay = 1.2f;

    // ==================== COMPONENT VÀ TRẠNG THÁI ====================

    private Collider2D chestCollider;
    private bool opened;

    // ==================== HÀM UNITY ====================

    private void Awake()
    {
        chestCollider = GetComponent<Collider2D>();

        // Đồng xu phía trên rương phải được ẩn trước khi rương mở.
        if (rewardCoinVisual != null)
        {
            rewardCoinVisual.SetActive(false);
        }
    }

    private void Reset()
    {
        // Tự đặt Collider2D thành Trigger khi thêm script vào rương.
        Collider2D currentCollider = GetComponent<Collider2D>();

        if (currentCollider != null)
        {
            currentCollider.isTrigger = true;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Rương đã mở rồi thì không xử lý lại.
        if (opened)
        {
            return;
        }

        PlayerInventory inventory = FindPlayerInventory(other);

        // Vật chạm vào không phải Player.
        if (inventory == null)
        {
            return;
        }

        // Rương vàng cần dùng một chìa khóa.
        if (requiresKey && !inventory.TryUseKey())
        {
            Debug.Log("Rương vàng đang bị khóa. Hãy tìm key trước!");
            return;
        }

        OpenChest(inventory);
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

    // ==================== MỞ RƯƠNG ====================

    private void OpenChest(PlayerInventory inventory)
    {
        opened = true;

        // Tắt Collider để rương không bị kích hoạt thêm lần nữa.
        if (chestCollider != null)
        {
            chestCollider.enabled = false;
        }

        StartCoroutine(OpenChestRoutine(inventory));
    }

    private IEnumerator OpenChestRoutine(PlayerInventory inventory)
    {
        PlayOpenAnimation();
        PlayOpenSound();

        // Chờ animation mở rương chạy một đoạn rồi mới hiện phần thưởng.
        yield return new WaitForSeconds(rewardAppearDelay);

        ShowRewardCoin();
        inventory.AddCoins(coinReward);

        Debug.Log(gameObject.name + " đã được mở, nhận " + coinReward + " coins.");

        // Chờ rồi xóa rương cùng hình ảnh đồng xu phần thưởng.
        yield return new WaitForSeconds(disappearDelay);

        Destroy(gameObject);
    }

    private void PlayOpenAnimation()
    {
        if (animator == null)
        {
            Debug.LogWarning(gameObject.name + " chưa được gắn Animator!");
            return;
        }

        animator.SetTrigger("Open");
    }

    private void PlayOpenSound()
    {
        if (openChestSound == null)
        {
            return;
        }

        AudioSource.PlayClipAtPoint(openChestSound, transform.position, 1f);
    }

    private void ShowRewardCoin()
    {
        if (rewardCoinVisual != null)
        {
            rewardCoinVisual.SetActive(true);
        }
    }
}