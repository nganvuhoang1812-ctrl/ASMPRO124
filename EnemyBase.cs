using System.Collections;
using UnityEngine;

/// <summary>
/// Class cha dùng chung cho Slime và các enemy khác.
///
/// Chức năng:
/// - Tuần tra trái/phải.
/// - Dừng Idle sau mỗi lượt tuần tra.
/// - Phát hiện và truy đuổi Player phía trước.
/// - Tấn công Player.
/// - Nhận sát thương và chạy animation Hurt.
/// - Chết khi HP <= 0.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(Animator))]
public abstract class EnemyBase : MonoBehaviour
{
    protected enum EnemyState
    {
        Patrol,
        PatrolIdle,
        Chase,
        Attack,
        Hurt,
        Death,
        ReturnToPatrol
    }

    [Header("===== COMPONENTS =====")]
    [SerializeField] protected Rigidbody2D rb;
    [SerializeField] protected Animator animator;
    [SerializeField] protected SpriteRenderer spriteRenderer;

    [Header("===== MÁU ENEMY =====")]
    [SerializeField, Min(1)] protected int maxHealth = 30;

    [Tooltip("Máu hiện tại của enemy. Không cần tạo UI.")]
    [SerializeField] protected int currentHealth;

    [Header("===== AUDIO =====")]

    [SerializeField]
    protected AudioSource audioSource;

    [SerializeField]
    protected AudioClip attackSound;

    [SerializeField]
    protected AudioClip hurtSound;

    [SerializeField]
    protected AudioClip deathSound;

    [Range(0f, 1f)]
    [SerializeField]
    protected float attackVolume = 1f;

    [Range(0f, 1f)]
    [SerializeField]
    protected float hurtVolume = 1f;

    [Range(0f, 1f)]
    [SerializeField]
    protected float deathVolume = 1f;

    [Header("===== TUẦN TRA =====")]
    [Tooltip("Khoảng cách enemy đi sang mỗi bên tính từ vị trí ban đầu.")]
    [SerializeField, Min(0.1f)] protected float patrolDistance = 3f;

    [Tooltip("Tốc độ tuần tra.")]
    [SerializeField, Min(0f)] protected float patrolSpeed = 1.5f;

    [Tooltip("Thời gian đứng Idle sau khi đi hết một hướng.")]
    [SerializeField, Min(0f)] protected float patrolIdleTime = 1.5f;

    [Tooltip("Khoảng cách được xem là đã đi tới điểm tuần tra.")]
    [SerializeField, Min(0.01f)] protected float pointReachDistance = 0.1f;

    [Header("===== PHÁT HIỆN PLAYER =====")]
    [Tooltip("Điểm bắt đầu raycast phát hiện Player. Có thể để trống.")]
    [SerializeField] protected Transform visionOrigin;

    [Tooltip("Khoảng cách enemy nhìn thấy Player phía trước.")]
    [SerializeField, Min(0.1f)] protected float detectionDistance = 5f;

    [Tooltip("Player đi xa hơn khoảng này thì Enemy ngừng đuổi và quay lại tuần tra. Nên lớn hơn hoặc bằng Detection Distance.")]
    [SerializeField, Min(0.1f)] protected float chaseStopDistance = 8f;

    [Tooltip("Tốc độ truy đuổi Player.")]
    [SerializeField, Min(0f)] protected float chaseSpeed = 2.5f;

    [Tooltip("Layer Player và vật cản. Raycast sẽ dừng ở vật đầu tiên.")]
    [SerializeField] protected LayerMask visionMask;

    [Tooltip("Layer chỉ chứa Player.")]
    [SerializeField] protected LayerMask playerLayer;

    [Header("===== GIỚI HẠN TRUY ĐUỔI =====")]

    [SerializeField, HideInInspector]
    protected float maxChaseTime = 4f;

    [SerializeField, HideInInspector]
    protected float closePlayerGiveUpTime = 1.5f;

    [SerializeField, HideInInspector]
    protected float closePlayerDistance = 1.5f;

    [Tooltip("Điểm kiểm tra mặt đất phía trước enemy.")]
    [SerializeField]
    protected Transform ledgeCheck;

    [Tooltip("Khoảng cách kiểm tra mặt đất phía dưới.")]
    [SerializeField, Min(0.1f)]
    protected float ledgeCheckDistance = 1f;

    [Tooltip("Layer mặt đất dùng cho Enemy.")]
    [SerializeField] protected LayerMask enemyGroundLayer;

    [Header("===== TẤN CÔNG =====")]
    [Tooltip("Vị trí vùng gây sát thương.")]
    [SerializeField] protected Transform attackPoint;

    [Tooltip("Bán kính tấn công.")]
    [SerializeField, Min(0.01f)] protected float attackRadius = 0.7f;

    [Tooltip("Sát thương enemy gây cho Player.")]
    [SerializeField, Min(0)] protected int attackDamage = 10;

    [Tooltip("Thời gian chờ giữa hai lần tấn công.")]
    [SerializeField, Min(0f)] protected float attackCooldown = 1.5f;

    [Tooltip("Khoảng cách để enemy bắt đầu animation Attack.")]
    [SerializeField, Min(0.01f)] protected float attackStartDistance = 0.9f;

    [Header("===== ATTACK AIR KNOCKBACK =====")]

    [Tooltip("Cho phép enemy bị đẩy bởi Attack Air.")]
    [SerializeField] protected bool canReceiveSlamKnockback = true;

    private bool isSlamKnockback;
    private Vector2 slamKnockbackVelocity;
    private Coroutine slamKnockbackCoroutine;

    [Header("===== HURT VÀ DEATH =====")]
    [Tooltip("Thời gian enemy không thể di chuyển hoặc tấn công khi Hurt.")]
    [SerializeField, Min(0f)] protected float hurtLockTime = 0.35f;

    [Tooltip("Thời gian chờ animation Death trước khi Destroy.")]
    [SerializeField, Min(0f)] protected float deathDestroyDelay = 1f;

    [Header("===== ANIMATOR PARAMETERS =====")]
    [SerializeField] protected string movingParameter = "IsMoving";
    [SerializeField] protected string attackParameter = "Attack";
    [SerializeField] protected string hurtParameter = "Hurt";
    [SerializeField] protected string deathParameter = "Death";

    [Header("===== HURT ANTI SPAM =====")]

    [Tooltip(
    "Sau khi chạy Hurt, Enemy miễn animation Hurt trong khoảng thời gian này. " +
    "Enemy vẫn mất máu và vẫn có thể tấn công."
)]
    [SerializeField, Min(0f)]
    protected float hurtCooldown = 0.5f;
    protected float nextHurtTime;
    protected EnemyState currentState;

    protected Transform player;
    protected Vector2 spawnPosition;
    protected Vector2 leftPatrolPoint;
    protected Vector2 rightPatrolPoint;
    protected Vector2 currentPatrolTarget;

    protected float nextAttackTime;
    protected float originalGravityScale;
    private float attackPointOriginalX;

    protected bool facingRight = true;
    protected bool damageAlreadyDealt;
    protected bool initialized;
    protected float chaseStartTime;
    protected float closePlayerTimer;

    protected Coroutine stateCoroutine;

    protected virtual void Reset()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    protected virtual void Awake()
    {
        GetRequiredComponents();

        currentHealth = maxHealth;
        originalGravityScale = rb.gravityScale;

        chaseStopDistance =
            Mathf.Max(chaseStopDistance, detectionDistance);

        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }
    }

    protected virtual void Start()
    {
        spawnPosition = transform.position;

        leftPatrolPoint =
            spawnPosition + Vector2.left * patrolDistance;

        rightPatrolPoint =
            spawnPosition + Vector2.right * patrolDistance;

        currentPatrolTarget = rightPatrolPoint;
        currentState = EnemyState.Patrol;

        if (attackPoint != null)
        {
            attackPointOriginalX =
                Mathf.Abs(attackPoint.localPosition.x);
        }

        FindPlayer();
        initialized = true;
    }

    protected virtual void Update()
    {
        if (!initialized || currentState == EnemyState.Death)
            return;

        if (player == null)
        {
            FindPlayer();
            return;
        }

        UpdateEnemyState();
        UpdateAnimator();
    }

    protected virtual void FixedUpdate()
    {
        if (!initialized)
        {
            return;
        }

        /*
         * Knockback của Attack Air được ưu tiên cao nhất.
         * Chỉ Attack Air mới bật isSlamKnockback.
         */
        if (isSlamKnockback && currentState != EnemyState.Death)
        {
            MoveWhileSlamKnockback();
            return;
        }

        switch (currentState)
        {
            case EnemyState.Patrol:
                PatrolMovement();
                break;

            case EnemyState.Chase:
                ChaseMovement();
                break;

            case EnemyState.ReturnToPatrol:
                ReturnToPatrolMovement();
                break;

            case EnemyState.PatrolIdle:
            case EnemyState.Attack:
            case EnemyState.Hurt:
            case EnemyState.Death:
                StopMovement();
                break;
        }
    }
    protected virtual void GetRequiredComponents()
    {
        if (rb == null)
            rb = GetComponent<Rigidbody2D>();

        if (animator == null)
            animator = GetComponent<Animator>();

        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();
    }

    protected virtual void FindPlayer()
    {
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");

        if (playerObject != null)
            player = playerObject.transform;
    }

    // =========================================================
    // QUẢN LÝ TRẠNG THÁI
    // =========================================================

    protected virtual void UpdateEnemyState()
    {
        if (currentState == EnemyState.Hurt ||
            currentState == EnemyState.Attack ||
            currentState == EnemyState.Death ||
            currentState == EnemyState.PatrolIdle)
        {
            return;
        }

        if (player == null)
        {
            return;
        }

        float distanceToPlayer = Vector2.Distance(
            transform.position,
            player.position
        );

        /*
         * Khi AttackPoint đã chạm Player thì chém ngay.
         */
        if (CanAttackPlayer())
        {
            StartAttack();
            return;
        }

        if (currentState == EnemyState.Chase)
        {
            /*
             * Không còn bỏ đuổi do quá thời gian hoặc đứng gần quá lâu.
             * Chỉ bỏ đuổi khi Player đi ra khỏi vùng mất dấu.
             * Mép vực vẫn được xử lý trong ChaseMovement().
             */
            if (distanceToPlayer > chaseStopDistance)
            {
                StopChasingAndReturn();
            }

            return;
        }

        /*
         * Khi đang quay về tuần tra, nếu nhìn thấy Player lại
         * thì chuyển sang Chase ngay.
         */
        if (currentState == EnemyState.ReturnToPatrol)
        {
            if (CanSeePlayerInFront())
            {
                StartChase();
            }

            return;
        }

        if (CanSeePlayerInFront())
        {
            StartChase();
        }
    }

    protected virtual void StopChasingAndReturn()
    {
        closePlayerTimer = 0f;

        StopMovement();

        currentState =
            EnemyState.ReturnToPatrol;

        if (animator != null)
        {
            animator.SetBool(
                movingParameter,
                false
            );
        }
    }

    // =========================================================
    // TUẦN TRA
    // =========================================================

    protected virtual void StartChase()
    {
        if (currentState == EnemyState.Chase)
        {
            return;
        }

        currentState = EnemyState.Chase;

        chaseStartTime = Time.time;
        closePlayerTimer = 0f;
    }

    protected virtual void PatrolMovement()
    {
        float direction = Mathf.Sign(currentPatrolTarget.x - transform.position.x);

        SetFacingDirection(direction);

        rb.linearVelocity = new Vector2(
            direction * patrolSpeed,
            rb.linearVelocity.y
        );

        float distanceToTarget =
            Mathf.Abs(transform.position.x - currentPatrolTarget.x);

        if (distanceToTarget <= pointReachDistance)
        {
            transform.position = new Vector3(
                currentPatrolTarget.x,
                transform.position.y,
                transform.position.z
            );

            StartPatrolIdle();
        }
    }

    protected virtual void StartPatrolIdle()
    {
        if (currentState == EnemyState.Death ||
            currentState == EnemyState.Hurt)
        {
            return;
        }

        StopMovement();

        if (stateCoroutine != null)
            StopCoroutine(stateCoroutine);

        stateCoroutine = StartCoroutine(PatrolIdleCoroutine());
    }

    protected virtual IEnumerator PatrolIdleCoroutine()
    {
        currentState = EnemyState.PatrolIdle;

        yield return new WaitForSeconds(patrolIdleTime);

        if (currentState != EnemyState.PatrolIdle)
            yield break;

        bool wasGoingRight = currentPatrolTarget == rightPatrolPoint;

        currentPatrolTarget = wasGoingRight
            ? leftPatrolPoint
            : rightPatrolPoint;

        currentState = EnemyState.Patrol;
        stateCoroutine = null;
    }

    // =========================================================
    // PHÁT HIỆN VÀ TRUY ĐUỔI
    // =========================================================

    protected virtual bool CanSeePlayerInFront()
    {
        if (player == null)
            return false;

        Vector2 origin = visionOrigin != null
            ? visionOrigin.position
            : transform.position;

        Vector2 direction = facingRight ? Vector2.right : Vector2.left;

        RaycastHit2D hit = Physics2D.Raycast(
            origin,
            direction,
            detectionDistance,
            visionMask
        );

        if (hit.collider == null)
            return false;

        return hit.collider.CompareTag("Player");
    }

    protected virtual void ChaseMovement()
    {
        if (player == null)
        {
            StopChasingAndReturn();
            return;
        }

        /*
         * AttackPoint đã chạm Player thì đánh ngay.
         */
        if (CanAttackPlayer())
        {
            StartAttack();
            return;
        }

        float differenceX =
            player.position.x -
            transform.position.x;

        float direction =
            Mathf.Sign(differenceX);

        if (Mathf.Approximately(direction, 0f))
        {
            StopMovement();
            return;
        }

        SetFacingDirection(direction);

        /*
         * Chỉ từ bỏ truy đuổi khi phía trước thật sự là mép vực.
         */
        if (!HasGroundAhead(direction))
        {
            StopChasingAndReturn();
            return;
        }

        /*
         * Ép Rigidbody thức dậy trong trường hợp nó đã Sleep.
         */
        rb.WakeUp();

        rb.linearVelocity =
            new Vector2(
                direction * chaseSpeed,
                rb.linearVelocity.y
            );
    }

    protected virtual bool HasGroundAhead(float direction)
    {
        if (Mathf.Approximately(direction, 0f))
        {
            return true;
        }

        Collider2D enemyCollider =
            GetComponent<Collider2D>();

        if (enemyCollider == null)
        {
            /*
             * Không có Collider thì không khóa chuyển động,
             * tránh Enemy đứng im hoàn toàn.
             */
            return true;
        }

        Bounds bounds =
            enemyCollider.bounds;

        /*
         * Luôn kiểm tra từ mép trước dưới chân Enemy.
         * Không còn phụ thuộc hoàn toàn vào vị trí LedgeCheck.
         */
        Vector2 frontFootOrigin =
            new Vector2(
                bounds.center.x +
                direction *
                (bounds.extents.x + 0.08f),

                bounds.min.y + 0.15f
            );

        RaycastHit2D groundHit =
            Physics2D.Raycast(
                frontFootOrigin,
                Vector2.down,
                ledgeCheckDistance,
                enemyGroundLayer
            );

        return groundHit.collider != null;
    }

    // =========================================================
    // QUAY LẠI KHU VỰC TUẦN TRA
    // =========================================================

    protected virtual void ReturnToPatrolMovement()
    {
        Vector2 returnPoint = GetNearestPatrolPoint();

        float differenceX =
            returnPoint.x -
            transform.position.x;

        float direction = Mathf.Sign(differenceX);

        if (Mathf.Approximately(direction, 0f))
        {
            StartPatrolIdle();
            return;
        }

        SetFacingDirection(direction);

        /*
         * Khi quay về cũng không được đi xuống mép vực.
         */
        if (!HasGroundAhead(direction))
        {
            StopMovement();

            spawnPosition = transform.position;

            leftPatrolPoint =
                spawnPosition +
                Vector2.left * patrolDistance;

            rightPatrolPoint =
                spawnPosition +
                Vector2.right * patrolDistance;

            currentPatrolTarget =
                facingRight
                    ? leftPatrolPoint
                    : rightPatrolPoint;

            StartPatrolIdle();
            return;
        }

        rb.linearVelocity = new Vector2(
            direction * patrolSpeed,
            rb.linearVelocity.y
        );

        float distance =
            Mathf.Abs(
                transform.position.x -
                returnPoint.x
            );

        if (distance <= pointReachDistance)
        {
            transform.position = new Vector3(
                returnPoint.x,
                transform.position.y,
                transform.position.z
            );

            currentPatrolTarget =
                returnPoint == leftPatrolPoint
                    ? rightPatrolPoint
                    : leftPatrolPoint;

            StartPatrolIdle();
        }
    }

    protected virtual Vector2 GetNearestPatrolPoint()
    {
        float distanceToLeft =
            Vector2.Distance(transform.position, leftPatrolPoint);

        float distanceToRight =
            Vector2.Distance(transform.position, rightPatrolPoint);

        return distanceToLeft <= distanceToRight
            ? leftPatrolPoint
            : rightPatrolPoint;
    }

    // =========================================================
    // TẤN CÔNG PLAYER
    // =========================================================

    protected virtual bool CanAttackPlayer()
    {
        if (player == null)
        {
            return false;
        }

        if (Time.time < nextAttackTime)
        {
            return false;
        }

        Vector2 attackCenter = attackPoint != null
            ? attackPoint.position
            : transform.position;

        Collider2D playerCollider = Physics2D.OverlapCircle(
            attackCenter,
            attackRadius,
            playerLayer
        );

        return playerCollider != null;
    }

    protected virtual void StartAttack()
    {
        if (currentState == EnemyState.Attack ||
            currentState == EnemyState.Hurt ||
            currentState == EnemyState.Death)
        {
            return;
        }

        Debug.Log("Enemies bắt đầu Attack!");

        currentState = EnemyState.Attack;
        damageAlreadyDealt = false;
        nextAttackTime = Time.time + attackCooldown;
        PlayAttackSound();
        StopMovement();

        if (player != null)
        {
            float direction = Mathf.Sign(
                player.position.x - transform.position.x
            );

            SetFacingDirection(direction);
        }

        animator.ResetTrigger(hurtParameter);
        animator.ResetTrigger(attackParameter);
        animator.SetTrigger(attackParameter);
    }

    /// <summary>
    /// Gọi hàm này bằng Animation Event tại frame enemy đánh trúng.
    /// </summary>
    public virtual void AnimationEvent_DealDamage()
    {
        if (currentState != EnemyState.Attack || damageAlreadyDealt)
            return;

        damageAlreadyDealt = true;

        Vector2 center = attackPoint != null
            ? attackPoint.position
            : transform.position;

        Collider2D playerCollider = Physics2D.OverlapCircle(
            center,
            attackRadius,
            playerLayer
        );

        if (playerCollider == null)
            return;

        PlayerHealth playerHealth =
            playerCollider.GetComponentInParent<PlayerHealth>();

        if (playerHealth != null)
        {
            playerHealth.TakeDamage(attackDamage, transform.position);
        }
    }

    /// <summary>
    /// Gọi bằng Animation Event ở frame cuối animation Attack.
    /// </summary>
    public virtual void AnimationEvent_EndAttack()
    {
        if (currentState != EnemyState.Attack)
        {
            return;
        }

        damageAlreadyDealt = false;

        if (animator != null)
        {
            animator.ResetTrigger(attackParameter);
        }

        if (player != null &&
            Vector2.Distance(
                transform.position,
                player.position
            ) <= chaseStopDistance)
        {
            StartChase();
        }
        else
        {
            StopChasingAndReturn();
        }
    }

    // =========================================================
    // ENEMY NHẬN SÁT THƯƠNG
    // =========================================================

    /// <summary>
    /// Nhận sát thương kèm vị trí nguồn đánh.
    /// Enemy thường không phân biệt trước/sau nên gọi lại TakeDamage(int).
    /// Skeleton và Goblin có thể override hàm này.
    /// </summary>
    public virtual void TakeDamage(int damage, Vector3 attackSourcePosition)
    {
        TakeDamage(damage);
    }

    /// <summary>
    /// Chỉ được gọi bởi Attack Air/Slam.
    /// Đánh thường và Skill K không gọi hàm này.
    /// </summary>
    public virtual void ApplySlamKnockback
    (
        Vector2 attackCenter,
        float forceX,
        float forceY,
        float duration
    )
    {
        if (!canReceiveSlamKnockback)
        {
            return;
        }

        if (currentState == EnemyState.Death)
        {
            return;
        }

        if (rb == null)
        {
            return;
        }

        if (slamKnockbackCoroutine != null)
        {
            StopCoroutine(slamKnockbackCoroutine);
        }

        float direction =
            transform.position.x >= attackCenter.x
                ? 1f
                : -1f;

        slamKnockbackVelocity = new Vector2(
            direction * Mathf.Abs(forceX),
            forceY
        );

        slamKnockbackCoroutine = StartCoroutine(
            SlamKnockbackCoroutine(duration)
        );
    }

    private IEnumerator SlamKnockbackCoroutine(float duration)
    {
        isSlamKnockback = true;

        float timer = 0f;

        while (timer < duration)
        {
            if (currentState == EnemyState.Death)
            {
                break;
            }

            timer += Time.deltaTime;
            yield return null;
        }

        isSlamKnockback = false;
        slamKnockbackVelocity = Vector2.zero;

        if (rb != null &&
            currentState != EnemyState.Death)
        {
            rb.linearVelocity = new Vector2(
                0f,
                rb.linearVelocity.y
            );
        }

        slamKnockbackCoroutine = null;
    }

    private void MoveWhileSlamKnockback()
    {
        if (rb == null)
        {
            return;
        }

        /*
         * Chỉ điều khiển vận tốc ngang.
         * Giữ vận tốc Y hiện tại để trọng lực hoạt động bình thường,
         * tránh enemy bị treo hoặc bay liên tục.
         */
        rb.linearVelocity = new Vector2(
            slamKnockbackVelocity.x,
            rb.linearVelocity.y
        );
    }
    public virtual void TakeDamage(int damage)
    {
        if (currentState == EnemyState.Death || damage <= 0)
            return;

        currentHealth -= damage;
        currentHealth = Mathf.Max(currentHealth, 0);

        if (currentHealth <= 0)
        {
            PlayDeathSound();
            Die();
            return;
        }

        /*
         * Enemy vẫn mất máu ở mọi đòn đánh,
         * nhưng chỉ chạy Hurt khi đã hết thời gian chống spam Hurt.
         */
        if (Time.time >= nextHurtTime)
        {
            nextHurtTime = Time.time + hurtCooldown;

            PlayHurtSound();
            StartHurt();
        }
    }

    protected virtual void StartHurt()
    {
        if (currentState == EnemyState.Death)
            return;

        if (stateCoroutine != null)
            StopCoroutine(stateCoroutine);

        stateCoroutine = StartCoroutine(HurtCoroutine());
    }

    protected virtual IEnumerator HurtCoroutine()
    {
        currentState = EnemyState.Hurt;

        StopMovement();

        animator.ResetTrigger(attackParameter);
        animator.SetTrigger(hurtParameter);

        yield return new WaitForSeconds(hurtLockTime);

        if (currentState != EnemyState.Hurt)
            yield break;

        if (player != null &&
            Vector2.Distance(transform.position, player.position)
            <= chaseStopDistance)
        {
            StartChase();
        }
        else
        {
            currentState = EnemyState.ReturnToPatrol;
        }

        stateCoroutine = null;
    }

    // =========================================================
    // DEATH
    // =========================================================

    protected virtual void Die()
    {
        if (currentState == EnemyState.Death)
        {
            return;
        }

        currentState = EnemyState.Death;

        if (stateCoroutine != null)
        {
            StopCoroutine(stateCoroutine);
        }

        if (slamKnockbackCoroutine != null)
        {
            StopCoroutine(slamKnockbackCoroutine);
            slamKnockbackCoroutine = null;
        }

        isSlamKnockback = false;
        slamKnockbackVelocity = Vector2.zero;

        StopMovement();

        rb.linearVelocity = Vector2.zero;
        rb.bodyType = RigidbodyType2D.Kinematic;

        DisableColliders();

        animator.ResetTrigger(attackParameter);
        animator.ResetTrigger(hurtParameter);
        animator.SetTrigger(deathParameter);

        stateCoroutine = StartCoroutine(DeathCoroutine());
    }

    protected virtual IEnumerator DeathCoroutine()
    {
        yield return new WaitForSeconds(deathDestroyDelay);

        Destroy(gameObject);
    }

    protected virtual void DisableColliders()
    {
        Collider2D[] enemyColliders = GetComponentsInChildren<Collider2D>();

        foreach (Collider2D enemyCollider in enemyColliders)
        {
            enemyCollider.enabled = false;
        }
    }

    // =========================================================
    // CÁC HÀM HỖ TRỢ
    // =========================================================

    protected virtual void StopMovement()
    {
        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
    }

    protected virtual void SetFacingDirection(float direction)
    {
        if (Mathf.Approximately(direction, 0f))
        {
            return;
        }

        facingRight = direction > 0f;

        spriteRenderer.flipX = !facingRight;

        // Đưa AttackPoint sang đúng phía Slime đang nhìn.
        if (attackPoint != null)
        {
            Vector3 localPosition =
                attackPoint.localPosition;

            localPosition.x =
                facingRight
                    ? attackPointOriginalX
                    : -attackPointOriginalX;

            attackPoint.localPosition = localPosition;
        }

        // VisionOrigin cũng đổi sang đúng phía nhìn.
        if (visionOrigin != null)
        {
            Vector3 localPosition =
                visionOrigin.localPosition;

            localPosition.x =
                Mathf.Abs(localPosition.x) *
                (facingRight ? 1f : -1f);

            visionOrigin.localPosition = localPosition;
        }

        // LedgeCheck đổi sang đúng phía enemy đang nhìn.
        if (ledgeCheck != null)
        {
            Vector3 localPosition =
                ledgeCheck.localPosition;

            localPosition.x =
                Mathf.Abs(localPosition.x) *
                (facingRight ? 1f : -1f);

            ledgeCheck.localPosition = localPosition;
        }
    }

    protected virtual void UpdateAnimator()
    {
        bool isMoving =
            currentState == EnemyState.Patrol ||
            currentState == EnemyState.Chase ||
            currentState == EnemyState.ReturnToPatrol;

        animator.SetBool(movingParameter, isMoving);
    }

    public virtual int GetCurrentHealth()
    {
        return currentHealth;
    }

    public virtual int GetMaxHealth()
    {
        return maxHealth;
    }

    public virtual bool IsDead()
    {
        return currentState == EnemyState.Death;
    }
    // =========================================================
    // PHÁT ÂM THANH
    protected virtual void PlayAttackSound()
    {
        if (audioSource == null)
            return;

        if (attackSound == null)
            return;

        audioSource.PlayOneShot(
            attackSound,
            attackVolume
        );
    }

    protected virtual void PlayHurtSound()
    {
        if (audioSource == null)
            return;

        if (hurtSound == null)
            return;

        audioSource.PlayOneShot(
            hurtSound,
            hurtVolume
        );
    }

    protected virtual void PlayDeathSound()
    {
        if (audioSource == null)
            return;

        if (deathSound == null)
            return;

        audioSource.PlayOneShot(
            deathSound,
            deathVolume
        );
    }

    // =========================================================
    // VẼ VÙNG TRONG SCENE
    // =========================================================

    protected virtual void OnDrawGizmosSelected()
    {
        Vector3 previewSpawnPosition =
            Application.isPlaying ? spawnPosition : transform.position;

        Vector3 previewLeft =
            previewSpawnPosition + Vector3.left * patrolDistance;

        Vector3 previewRight =
            previewSpawnPosition + Vector3.right * patrolDistance;

        // Vùng tuần tra.
        Gizmos.DrawLine(previewLeft, previewRight);
        Gizmos.DrawWireSphere(previewLeft, 0.15f);
        Gizmos.DrawWireSphere(previewRight, 0.15f);

        // Tầm nhìn.
        Vector3 visionPosition = visionOrigin != null
            ? visionOrigin.position
            : transform.position;

        Vector3 visionDirection = facingRight
            ? Vector3.right
            : Vector3.left;

        Gizmos.DrawLine(
            visionPosition,
            visionPosition + visionDirection * detectionDistance
        );

        // Vùng tấn công.
        Vector3 attackPosition = attackPoint != null
            ? attackPoint.position
            : transform.position;

        Gizmos.DrawWireSphere(attackPosition, attackRadius);
    }
}