using UnityEngine;

public enum FoodType
{
    Apple,
    AppleWorm,
    Cherry,
    ChickenLeg,
    Steak,
    Wine
}

/// <summary>
/// Script chính của vật phẩm Food.
///
/// Chức năng:
/// - Tự hủy sau 15 giây.
/// - Nhận lực văng khi vừa rơi.
/// - Khi Player nhặt sẽ gửi hiệu ứng sang PlayerFoodEffects.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class FoodPickup : MonoBehaviour
{
    [Header("===== DỪNG KHI CHẠM ĐẤT =====")]

    [Tooltip("Layer mặt đất.")]
    [SerializeField]
    private LayerMask groundLayer;

    [Tooltip("Vận tốc ngang tối đa khi Food vừa rơi ra.")]
    [SerializeField, Min(0f)]
    private float dropHorizontalSpeed = 1.5f;

    [Tooltip("Vận tốc bay lên khi Food vừa rơi ra.")]
    [SerializeField, Min(0f)]
    private float dropVerticalSpeed = 2.5f;

    [Tooltip("Thời gian chờ trước khi Food được dừng trên mặt đất.")]
    [SerializeField, Min(0f)]
    private float minimumAirTime = 0.15f;

    private float spawnTime;
    private bool hasLanded;
    [Header("===== LOẠI FOOD =====")]

    [SerializeField]
    private FoodType foodType;

    [Header("===== THỜI GIAN =====")]

    [Tooltip("Food tự hủy nếu Player không nhặt.")]
    [SerializeField, Min(0.1f)]
    private float lifeTime = 15f;

    [Tooltip(
        "Thời gian Food chưa thể được nhặt ngay sau khi xuất hiện."
    )]
    [SerializeField, Min(0f)]
    private float pickupDelay = 0.25f;

    [Header("===== VẬT LÝ KHI RƠI =====")]

    [Tooltip("Lực văng ngang ngẫu nhiên.")]
    [SerializeField]
    private Vector2 horizontalForceRange =
        new Vector2(-3.5f, 3.5f);

    [Tooltip("Lực văng lên ngẫu nhiên.")]
    [SerializeField]
    private Vector2 verticalForceRange =
        new Vector2(5f, 7f);

    [Tooltip("Lực xoay ngẫu nhiên khi Food rơi.")]
    [SerializeField, Min(0f)]
    private Rigidbody2D rb;

    private float canPickupTime;
    private bool wasPickedUp;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    private void Start()
    {
        spawnTime = Time.time;
        canPickupTime =
            Time.time + pickupDelay;

        /*
         * Nếu Player không nhặt thì Food
         * sẽ bị hủy sau lifeTime.
         */
        Destroy(
            gameObject,
            lifeTime
        );

        ApplyDropForce();
    }

    private void ApplyDropForce()
    {
        if (rb == null)
        {
            return;
        }

        /*
         * Dùng velocity trực tiếp để lực văng ổn định,
         * không phụ thuộc Mass hoặc Physics Material.
         */
        float randomDirection =
            Random.value < 0.5f
                ? -1f
                : 1f;

        float randomHorizontalSpeed =
            Random.Range(
                dropHorizontalSpeed * 0.5f,
                dropHorizontalSpeed
            );

        float randomVerticalSpeed =
            Random.Range(
                dropVerticalSpeed * 0.8f,
                dropVerticalSpeed
            );

        rb.linearVelocity = new Vector2(
            randomDirection * randomHorizontalSpeed,
            randomVerticalSpeed
        );

        rb.angularVelocity = 0f;
    }

    /// <summary>
    /// Được gọi từ FoodPickupTrigger khi Player chạm Food.
    /// </summary>
    public void TryPickup(Collider2D other)
    {
        if (wasPickedUp ||
            Time.time < canPickupTime)
        {
            return;
        }

        PlayerFoodEffects foodEffects =
            other.GetComponentInParent<PlayerFoodEffects>();

        if (foodEffects == null)
        {
            return;
        }

        wasPickedUp = true;

        foodEffects.ApplyFood(
            foodType
        );

        Destroy(gameObject);
    }

    private void OnCollisionEnter2D(
    Collision2D collision)
    {
        TryStopOnGround(collision);
    }

    private void OnCollisionStay2D(
        Collision2D collision)
    {
        TryStopOnGround(collision);
    }

    private void TryStopOnGround(
        Collision2D collision)
    {
        if (hasLanded ||
            rb == null ||
            Time.time < spawnTime + minimumAirTime)
        {
            return;
        }

        /*
         * Kiểm tra object va chạm có thuộc Ground Layer không.
         */
        bool touchedGround =
            (groundLayer.value &
             (1 << collision.gameObject.layer)) != 0;

        if (!touchedGround)
        {
            return;
        }

        /*
         * Chỉ xem là chạm đất khi mặt va chạm hướng lên.
         * Tránh Food chạm vào cạnh tường rồi dừng giữa không trung.
         */
        bool groundBelowFood = false;

        foreach (ContactPoint2D contact
                 in collision.contacts)
        {
            if (contact.normal.y > 0.5f)
            {
                groundBelowFood = true;
                break;
            }
        }

        if (!groundBelowFood)
        {
            return;
        }

        hasLanded = true;

        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;

        /*
         * Tăng damping sau khi rơi xuống
         * để Food không tiếp tục trượt.
         */
        rb.linearDamping = 10f;
        rb.angularDamping = 10f;

        /*
         * Cho Rigidbody ngủ để tránh rung nhẹ trên Tilemap.
         */
        rb.Sleep();
    }
}