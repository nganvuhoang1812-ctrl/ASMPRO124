using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class TrapArrow : MonoBehaviour
{
    [Header("Di chuyển")]
    [SerializeField] private float moveSpeed = 8f;
    [SerializeField] private float maxDistance = 8f;

    [Header("Sát thương")]
    [SerializeField] private int damage = 10;

    [Header("Hướng Sprite")]
    [SerializeField] private bool spriteFacesRight = true;

    private Vector3 startPosition;
    private Vector2 moveDirection;

    private SpriteRenderer spriteRenderer;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();

        Collider2D arrowCollider = GetComponent<Collider2D>();
        arrowCollider.isTrigger = true;
    }

    private void Start()
    {
        startPosition = transform.position;

        if (moveDirection == Vector2.zero)
        {
            moveDirection = Vector2.right;
        }

        SetArrowRotation();
        SetArrowSpriteDirection();
    }

    private void Update()
    {
        MoveArrow();
        CheckDistance();
    }

    public void SetDirection(Vector2 direction)
    {
        moveDirection = direction.normalized;

        if (moveDirection == Vector2.zero)
        {
            moveDirection = Vector2.right;
        }
    }

    private void MoveArrow()
    {
        transform.position +=
            (Vector3)moveDirection *
            moveSpeed *
            Time.deltaTime;
    }

    private void CheckDistance()
    {
        float distance = Vector3.Distance(
            startPosition,
            transform.position
        );

        if (distance >= maxDistance)
        {
            Destroy(gameObject);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        PlayerHealth playerHealth =
            other.GetComponent<PlayerHealth>();

        if (playerHealth == null)
        {
            playerHealth =
                other.GetComponentInParent<PlayerHealth>();
        }

        if (playerHealth == null)
        {
            return;
        }

        playerHealth.TakeDamage(damage);

        Destroy(gameObject);
    }

    private void SetArrowRotation()
    {
        float angle = Mathf.Atan2(
            moveDirection.y,
            moveDirection.x
        ) * Mathf.Rad2Deg;

        transform.rotation =
            Quaternion.Euler(0f, 0f, angle);
    }

    private void SetArrowSpriteDirection()
    {
        if (spriteRenderer == null)
        {
            return;
        }

        bool movingLeft = moveDirection.x < 0f;

        if (spriteFacesRight)
        {
            spriteRenderer.flipX = movingLeft;
        }
        else
        {
            spriteRenderer.flipX = !movingLeft;
        }
    }
}