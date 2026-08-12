using UnityEngine;

[RequireComponent(typeof(Collider2D))]
[RequireComponent(typeof(SpriteRenderer))]
public class SawTrap : MonoBehaviour
{
    // =========================================================
    // DI CHUYỂN BẪY RĂNG CƯA
    // =========================================================

    [Header("Di chuyển")]
    [SerializeField] private bool canMove = true;

    [Tooltip("Hướng di chuyển. X = 1 là ngang, Y = 1 là dọc.")]
    [SerializeField] private Vector2 moveDirection = Vector2.right;

    [Tooltip("Tầm di chuyển của bẫy.")]
    [SerializeField] private float moveDistance = 4f;

    [Tooltip("Tốc độ di chuyển của bẫy.")]
    [SerializeField] private float moveSpeed = 2f;

    // =========================================================
    // LẬT HÌNH KHI ĐỔI HƯỚNG
    // =========================================================

    [Header("Lật hình")]
    [SerializeField] private bool flipWhenChangeDirection = true;

    [Tooltip("Bật nếu sprite gốc đang quay/mặt sang phải.")]
    [SerializeField] private bool spriteFacesRight = true;

    // =========================================================
    // SÁT THƯƠNG PLAYER
    // =========================================================

    [Header("Sát thương")]
    [SerializeField] private int damage = 10;

    [Tooltip("Thời gian chờ trước khi gây sát thương tiếp.")]
    [SerializeField] private float damageCooldown = 1f;

    private float nextDamageTime;

    // =========================================================
    // VỊ TRÍ DI CHUYỂN
    // =========================================================

    private Vector3 startPosition;
    private Vector3 pointA;
    private Vector3 pointB;

    private bool movingToPointB = true;

    // =========================================================
    // COMPONENT
    // =========================================================

    private SpriteRenderer spriteRenderer;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void Start()
    {
        startPosition = transform.position;

        Vector2 direction = moveDirection.normalized;

        if (direction == Vector2.zero)
        {
            direction = Vector2.right;
        }

        pointA = startPosition;
        pointB = startPosition + (Vector3)(direction * moveDistance);
    }

    private void Update()
    {
        MoveTrap();
    }

    // =========================================================
    // CHO BẪY ĐI QUA ĐI LẠI
    // =========================================================

    private void MoveTrap()
    {
        if (!canMove)
        {
            return;
        }

        Vector3 targetPosition;

        if (movingToPointB)
        {
            targetPosition = pointB;
        }
        else
        {
            targetPosition = pointA;
        }

        Vector3 directionToTarget =
            targetPosition - transform.position;

        FlipTrap(directionToTarget);

        transform.position = Vector3.MoveTowards(
            transform.position,
            targetPosition,
            moveSpeed * Time.deltaTime
        );

        float distanceToTarget = Vector3.Distance(
            transform.position,
            targetPosition
        );

        if (distanceToTarget <= 0.01f)
        {
            movingToPointB = !movingToPointB;
        }
    }

    // =========================================================
    // LẬT SPRITE THEO HƯỚNG DI CHUYỂN
    // =========================================================

    private void FlipTrap(Vector3 direction)
    {
        if (!flipWhenChangeDirection)
        {
            return;
        }

        if (spriteRenderer == null)
        {
            return;
        }

        // Nếu bẫy di chuyển ngang thì lật X.
        if (Mathf.Abs(direction.x) > Mathf.Abs(direction.y))
        {
            bool movingLeft = direction.x < 0f;

            if (spriteFacesRight)
            {
                spriteRenderer.flipX = movingLeft;
            }
            else
            {
                spriteRenderer.flipX = !movingLeft;
            }
        }

        // Nếu bẫy di chuyển dọc thì lật Y.
        else
        {
            bool movingDown = direction.y < 0f;

            spriteRenderer.flipY = movingDown;
        }
    }

    // =========================================================
    // PLAYER CHẠM VÀO BẪY
    // =========================================================

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryDamagePlayer(other.gameObject);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        TryDamagePlayer(other.gameObject);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        TryDamagePlayer(collision.gameObject);
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        TryDamagePlayer(collision.gameObject);
    }

    // =========================================================
    // GÂY SÁT THƯƠNG CHO PLAYER
    // =========================================================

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

        nextDamageTime = Time.time + damageCooldown;

        playerHealth.TakeDamage(damage);
    }

    // =========================================================
    // VẼ TẦM DI CHUYỂN TRONG SCENE
    // =========================================================

    private void OnDrawGizmosSelected()
    {
        Vector3 currentStartPosition;

        if (Application.isPlaying)
        {
            currentStartPosition = startPosition;
        }
        else
        {
            currentStartPosition = transform.position;
        }

        Vector2 direction = moveDirection.normalized;

        if (direction == Vector2.zero)
        {
            direction = Vector2.right;
        }

        Vector3 previewPointA = currentStartPosition;
        Vector3 previewPointB =
            currentStartPosition +
            (Vector3)(direction * moveDistance);

        Gizmos.DrawLine(previewPointA, previewPointB);
        Gizmos.DrawWireSphere(previewPointA, 0.15f);
        Gizmos.DrawWireSphere(previewPointB, 0.15f);
    }
}