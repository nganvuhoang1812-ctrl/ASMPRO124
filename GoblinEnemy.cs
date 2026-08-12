using System.Collections;
using UnityEngine;

/// <summary>
/// Goblin kế thừa EnemyBase.
///
/// Chức năng đặc biệt:
/// - Có tỉ lệ né đánh thường và Skill K từ phía trước.
/// - Trong lúc né không nhận damage.
/// - Né lùi rồi lao tới phản công.
/// - Dừng trước mặt Player, không lao vượt qua Player.
/// - Phản công gây damage cao hơn đòn thường.
/// - Lao hụt sẽ bị khựng để Player phản công.
/// - Attack Air không kích hoạt né.
/// - Bình thường Player có thể đi xuyên Goblin.
/// - Khi Goblin lao phản công thì bật va chạm vật lý.
/// </summary>
public class GoblinEnemy : EnemyBase
{
    // =========================================================
    // COLLIDER
    // =========================================================

    [Header("===== COLLIDER GOBLIN =====")]

    [Tooltip("Collider vật lý chính của Goblin.")]
    [SerializeField] private BoxCollider2D goblinCollider;

    [Tooltip(
        "Bật để bình thường Collider Goblin là Trigger, " +
        "cho phép Player đi xuyên qua."
    )]
    [SerializeField] private bool triggerWhenNormal = true;

    // =========================================================
    // NÉ ĐÒN
    // =========================================================

    [Header("===== GOBLIN NÉ ĐÒN =====")]

    [Tooltip("Tỉ lệ né đòn. Ví dụ 0.4 tương đương 40%.")]
    [SerializeField, Range(0f, 1f)]
    private float dodgeChance = 0.4f;

    [Tooltip("Tốc độ Goblin né lùi.")]
    [SerializeField, Min(0f)]
    private float dodgeSpeed = 8f;

    [Tooltip("Thời gian Goblin di chuyển lùi khi né.")]
    [SerializeField, Min(0.01f)]
    private float dodgeDuration = 0.2f;

    [Tooltip("Thời gian hồi trước khi Goblin có thể né tiếp.")]
    [SerializeField, Min(0f)]
    private float dodgeCooldown = 4f;

    [Tooltip(
        "Khoảng sai số khi xác định đòn đánh đến từ phía trước."
    )]
    [SerializeField, Min(0f)]
    private float frontCheckTolerance = 0.05f;

    // =========================================================
    // PHẢN CÔNG
    // =========================================================

    [Header("===== GOBLIN PHẢN CÔNG =====")]

    [Tooltip("Bán kính gây damage của đòn phản công.")]
    [SerializeField, Min(0.1f)]
    private float counterAttackRadius = 1.2f;

    [Tooltip("Thời gian chờ sau khi né trước khi phản công.")]
    [SerializeField, Min(0f)]
    private float counterDelay = 0.3f;

    [Tooltip("Tốc độ Goblin lao về phía Player.")]
    [SerializeField, Min(0f)]
    private float counterDashSpeed = 8f;

    [Tooltip("Thời gian tối đa Goblin được phép lao.")]
    [SerializeField, Min(0.01f)]
    private float counterDashDuration = 0.35f;

    [Tooltip("Khoảng cách Goblin dừng lại trước Player.")]
    [SerializeField, Min(0.05f)]
    private float counterStopDistance = 0.7f;

    [Tooltip(
        "Khoảng cách tối đa để đòn phản công gây damage."
    )]
    [SerializeField, Min(0.1f)]
    private bool trackPlayerWhileCounterDashing = true;

    [Tooltip(
        "Hệ số damage phản công. Ví dụ 1.5 là 150% damage."
    )]
    [SerializeField, Min(1f)]
    private float counterDamageMultiplier = 1.5f;

    [Tooltip("Thời gian Goblin đứng khựng sau phản công.")]
    [SerializeField, Min(0f)]
    private float missRecoveryTime = 0.5f;

    // =========================================================
    // TRẠNG THÁI RIÊNG
    // =========================================================

    private bool isDodging;
    private bool isPreparingCounter;
    private bool isCounterAttacking;
    private bool isCounterDashing;
    private bool isRecovering;

    private float nextDodgeTime;
    private float lockedFacingDirection;
    private float counterDashEndTime;

    private Coroutine specialActionCoroutine;

    // =========================================================
    // UNITY
    // =========================================================

    protected override void Awake()
    {
        // Bắt buộc gọi để EnemyBase lấy Rigidbody,
        // Animator, SpriteRenderer và khởi tạo máu.
        base.Awake();

        if (goblinCollider == null)
        {
            goblinCollider =
                GetComponent<BoxCollider2D>();
        }

        // Bình thường cho Player đi xuyên Goblin.
        SetGoblinTrigger(triggerWhenNormal);
    }

    protected override void Update()
    {
        if (currentState == EnemyState.Death)
        {
            base.Update();
            return;
        }

        /*
         * Khi Goblin đang dùng hành động đặc biệt,
         * không chạy AI Chase/Patrol thông thường.
         */
        if (IsUsingSpecialAction())
        {
            if (animator != null)
            {
                animator.SetBool(
                    movingParameter,
                    isDodging
                );
            }

            return;
        }

        base.Update();
    }

    protected override void FixedUpdate()
    {
        if (currentState == EnemyState.Death)
        {
            base.FixedUpdate();
            return;
        }

        if (isDodging)
        {
            MoveWhileDodging();
            return;
        }

        if (isCounterDashing)
        {
            MoveWhileCounterDashing();
            return;
        }

        if (isPreparingCounter ||
            isCounterAttacking ||
            isRecovering)
        {
            StopMovement();
            return;
        }

        base.FixedUpdate();
    }

    // =========================================================
    // BẬT/TẮT TRIGGER
    // =========================================================

    private void SetGoblinTrigger(bool isTrigger)
    {
        if (goblinCollider == null)
        {
            return;
        }

        goblinCollider.isTrigger = isTrigger;
    }

    // =========================================================
    // NHẬN DAMAGE CÓ VỊ TRÍ
    // =========================================================

    /// <summary>
    /// Đánh thường và Skill K gọi hàm này.
    /// Goblin sử dụng vị trí nguồn đánh để xác định trước/sau.
    /// </summary>
    public override void TakeDamage(
        int damage,
        Vector3 attackSourcePosition)
    {
        if (currentState == EnemyState.Death ||
            damage <= 0)
        {
            return;
        }

        // Trong lúc né, Goblin miễn damage.
        if (isDodging)
        {
            return;
        }

        /*
         * Có thể né khi:
         * - Đòn đến từ phía trước.
         * - Né đã hồi.
         * - Không làm hành động đặc biệt.
         * - Random thành công.
         */
        if (CanDodgeAttack(attackSourcePosition))
        {
            StartDodgeCounter();
            return;
        }

        /*
         * Nếu không né được thì hủy phản công hiện tại
         * và nhận damage bình thường.
         */
        CancelSpecialAction();

        // Khi Hurt, Player có thể đi xuyên Goblin.
        SetGoblinTrigger(true);

        base.TakeDamage(damage);
    }

    /// <summary>
    /// Damage không có vị trí, ví dụ Attack Air.
    /// Attack Air không kích hoạt né.
    /// </summary>
    public override void TakeDamage(int damage)
    {
        if (currentState == EnemyState.Death ||
            damage <= 0)
        {
            return;
        }

        CancelSpecialAction();
        SetGoblinTrigger(true);

        base.TakeDamage(damage);
    }

    // =========================================================
    // KIỂM TRA NÉ
    // =========================================================

    private bool CanDodgeAttack(
        Vector3 attackSourcePosition)
    {
        if (Time.time < nextDodgeTime)
        {
            return false;
        }

        if (IsUsingSpecialAction())
        {
            return false;
        }

        if (currentState == EnemyState.Hurt ||
            currentState == EnemyState.Death)
        {
            return false;
        }

        if (!IsAttackFromFront(
                attackSourcePosition))
        {
            return false;
        }

        return Random.value <= dodgeChance;
    }

    private bool IsAttackFromFront(
        Vector3 attackSourcePosition)
    {
        float horizontalDifference =
            attackSourcePosition.x -
            transform.position.x;

        /*
         * Nếu nguồn đánh quá gần tâm Goblin,
         * xem như đến từ phía trước.
         */
        if (Mathf.Abs(horizontalDifference)
            <= frontCheckTolerance)
        {
            return true;
        }

        bool sourceIsOnRight =
            horizontalDifference > 0f;

        /*
         * Goblin nhìn phải:
         * phía trước là bên phải.
         *
         * Goblin nhìn trái:
         * phía trước là bên trái.
         */
        return facingRight
            ? sourceIsOnRight
            : !sourceIsOnRight;
    }

    // =========================================================
    // BẮT ĐẦU NÉ VÀ PHẢN CÔNG
    // =========================================================

    private void StartDodgeCounter()
    {
        CancelSpecialAction();

        // Trong lúc né Player đi xuyên Goblin.
        SetGoblinTrigger(true);

        nextDodgeTime =
            Time.time + dodgeCooldown;

        /*
         * Khóa hướng hiện tại.
         * Nếu Goblin nhìn phải thì giá trị là 1.
         * Nếu nhìn trái thì giá trị là -1.
         */
        lockedFacingDirection =
            facingRight ? 1f : -1f;

        specialActionCoroutine =
            StartCoroutine(
                DodgeCounterCoroutine()
            );
    }

    private IEnumerator DodgeCounterCoroutine()
    {
        // -----------------------------------------------------
        // GIAI ĐOẠN 1: NÉ LÙI
        // -----------------------------------------------------

        isDodging = true;
        isPreparingCounter = false;
        isCounterAttacking = false;
        isCounterDashing = false;
        isRecovering = false;

        currentState =
            EnemyState.PatrolIdle;

        damageAlreadyDealt = false;

        if (stateCoroutine != null)
        {
            StopCoroutine(stateCoroutine);
            stateCoroutine = null;
        }

        if (animator != null)
        {
            animator.ResetTrigger(
                attackParameter
            );

            animator.ResetTrigger(
                hurtParameter
            );

            // Tạm dùng animation Run để thể hiện né.
            animator.SetBool(
                movingParameter,
                true
            );
        }

        yield return new WaitForSeconds(
            dodgeDuration
        );

        isDodging = false;

        StopMovement();

        // -----------------------------------------------------
        // GIAI ĐOẠN 2: CHỜ PHẢN CÔNG
        // -----------------------------------------------------

        isPreparingCounter = true;

        if (animator != null)
        {
            animator.SetBool(
                movingParameter,
                false
            );
        }

        yield return new WaitForSeconds(
            counterDelay
        );

        isPreparingCounter = false;

        if (currentState == EnemyState.Death)
        {
            specialActionCoroutine = null;
            yield break;
        }

        // -----------------------------------------------------
        // GIAI ĐOẠN 3: PHẢN CÔNG
        // -----------------------------------------------------

        StartCounterAttack();

        specialActionCoroutine = null;
    }

    // =========================================================
    // DI CHUYỂN NÉ
    // =========================================================

    private void MoveWhileDodging()
    {
        if (rb == null)
        {
            return;
        }

        /*
         * Goblin nhìn phải thì né sang trái.
         * Goblin nhìn trái thì né sang phải.
         */
        float dodgeDirection =
            -lockedFacingDirection;

        rb.linearVelocity = new Vector2(
            dodgeDirection * dodgeSpeed,
            rb.linearVelocity.y
        );
    }

    // =========================================================
    // BẮT ĐẦU PHẢN CÔNG
    // =========================================================

private void StartCounterAttack()
{
    isCounterAttacking = true;
    isCounterDashing = true;

    currentState = EnemyState.Attack;
    damageAlreadyDealt = false;

    nextAttackTime =
        Time.time + attackCooldown;

    SetGoblinTrigger(true);
    StopMovement();

    counterDashEndTime =
        Time.time + counterDashDuration;

    if (player != null)
    {
        float direction =
            Mathf.Sign(
                player.position.x -
                transform.position.x
            );

        if (!Mathf.Approximately(direction, 0f))
        {
            lockedFacingDirection = direction;

            /*
             * Hàm này phải đồng thời đổi:
             * - Sprite hướng nhìn.
             * - AttackPoint sang phía tương ứng.
             */
            SetFacingDirection(direction);
        }
    }

    if (animator != null)
    {
        animator.SetBool(
            movingParameter,
            false
        );

        animator.ResetTrigger(
            hurtParameter
        );

        animator.ResetTrigger(
            attackParameter
        );

        animator.SetTrigger(
            attackParameter
        );
    }
}

    // =========================================================
    // LAO VỀ PHÍA PLAYER
    // =========================================================

    private void MoveWhileCounterDashing()
    {
        if (rb == null)
        {
            return;
        }

        if (player == null)
        {
            StopCounterDash();
            return;
        }

        float horizontalDifference =
            player.position.x -
            transform.position.x;

        float distanceX =
            Mathf.Abs(
                horizontalDifference
            );

        /*
         * Đã đến đủ gần Player:
         * dừng lại, không lao xuyên qua.
         */
        if (distanceX <= counterStopDistance)
        {
            StopCounterDash();
            return;
        }

        /*
         * Hết thời gian lao:
         * dừng lại để không lao quá xa.
         */
        if (Time.time >= counterDashEndTime)
        {
            StopCounterDash();
            return;
        }

        float dashDirection =
            lockedFacingDirection;

        /*
         * Cập nhật hướng theo Player khi đang lao.
         */
        if (trackPlayerWhileCounterDashing)
        {
            dashDirection =
                Mathf.Sign(
                    horizontalDifference
                );

            if (!Mathf.Approximately(
                    dashDirection,
                    0f))
            {
                lockedFacingDirection =
                    dashDirection;

                SetFacingDirection(
                    dashDirection
                );
            }
        }

        /*
         * Giới hạn tốc độ trong frame cuối,
         * tránh đi vượt qua khoảng cách dừng.
         */
        float maximumSpeedBeforePlayer =
            Mathf.Max(
                0f,
                (distanceX -
                 counterStopDistance) /
                Time.fixedDeltaTime
            );

        float actualDashSpeed =
            Mathf.Min(
                counterDashSpeed,
                maximumSpeedBeforePlayer
            );

        rb.linearVelocity = new Vector2(
            dashDirection *
            actualDashSpeed,
            rb.linearVelocity.y
        );
    }

    private void StopCounterDash()
    {
        isCounterDashing = false;

        if (rb != null)
        {
            rb.linearVelocity =
                new Vector2(
                    0f,
                    rb.linearVelocity.y
                );
        }
    }

    // =========================================================
    // DAMAGE PHẢN CÔNG
    // =========================================================

public override void AnimationEvent_DealDamage()
{
    if (currentState != EnemyState.Attack ||
        damageAlreadyDealt)
    {
        return;
    }

    Vector2 damageCenter =
        attackPoint != null
            ? attackPoint.position
            : transform.position;

    float damageRadius =
        isCounterAttacking
            ? counterAttackRadius
            : attackRadius;

    Collider2D playerCollider =
        Physics2D.OverlapCircle(
            damageCenter,
            damageRadius,
            playerLayer
        );

    if (playerCollider == null)
    {
        Debug.Log(
            isCounterAttacking
                ? "Goblin phản công hụt: không tìm thấy Player trong vùng đánh."
                : "Goblin đánh hụt: không tìm thấy Player trong vùng đánh."
        );

        return;
    }

    PlayerHealth playerHealth =
        playerCollider.GetComponentInParent<PlayerHealth>();

    if (playerHealth == null)
    {
        Debug.LogWarning(
            "Goblin tìm thấy Player Collider nhưng không tìm thấy PlayerHealth.",
            playerCollider.gameObject
        );

        return;
    }

    /*
     * Chỉ đánh dấu đã gây damage sau khi
     * thực sự tìm thấy PlayerHealth.
     */
    damageAlreadyDealt = true;

    int finalDamage = attackDamage;

    if (isCounterAttacking)
    {
        finalDamage = Mathf.RoundToInt(
            attackDamage *
            counterDamageMultiplier
        );
    }

    playerHealth.TakeDamage(
        finalDamage,
        transform.position
    );

    Debug.Log(
        isCounterAttacking
            ? $"Goblin phản công gây {finalDamage} damage."
            : $"Goblin tấn công gây {finalDamage} damage."
    );
}

    // =========================================================
    // KẾT THÚC ATTACK
    // =========================================================

    public override void AnimationEvent_EndAttack()
    {
        if (currentState != EnemyState.Attack)
        {
            return;
        }

        damageAlreadyDealt = false;

        StopCounterDash();

        /*
         * Kết thúc chém:
         * bật lại Trigger để Player đi xuyên Goblin.
         */
        SetGoblinTrigger(true);

        if (animator != null)
        {
            animator.ResetTrigger(
                attackParameter
            );
        }

        /*
         * Attack thông thường vẫn dùng EnemyBase.
         */
        if (!isCounterAttacking)
        {
            base.AnimationEvent_EndAttack();
            return;
        }

        isCounterAttacking = false;

        if (specialActionCoroutine != null)
        {
            StopCoroutine(
                specialActionCoroutine
            );
        }

        specialActionCoroutine =
            StartCoroutine(
                RecoveryAfterCounter()
            );
    }

    // =========================================================
    // KHỰNG SAU PHẢN CÔNG
    // =========================================================

    private IEnumerator RecoveryAfterCounter()
    {
        isRecovering = true;

        currentState =
            EnemyState.PatrolIdle;

        StopMovement();

        SetGoblinTrigger(true);

        if (animator != null)
        {
            animator.SetBool(
                movingParameter,
                false
            );
        }

        yield return new WaitForSeconds(
            missRecoveryTime
        );

        isRecovering = false;

        if (currentState == EnemyState.Death)
        {
            specialActionCoroutine = null;
            yield break;
        }

        ResumeNormalAI();

        specialActionCoroutine = null;
    }

    // =========================================================
    // QUAY LẠI AI THÔNG THƯỜNG
    // =========================================================

    private void ResumeNormalAI()
    {
        if (player != null)
        {
            float direction =
                Mathf.Sign(
                    player.position.x -
                    transform.position.x
                );

            if (!Mathf.Approximately(
                    direction,
                    0f))
            {
                SetFacingDirection(
                    direction
                );
            }

            float distanceToPlayer =
                Vector2.Distance(
                    transform.position,
                    player.position
                );

            currentState =
                distanceToPlayer <=
                chaseStopDistance
                    ? EnemyState.Chase
                    : EnemyState.ReturnToPatrol;
        }
        else
        {
            currentState =
                EnemyState.ReturnToPatrol;
        }
    }

    // =========================================================
    // HỦY HÀNH ĐỘNG ĐẶC BIỆT
    // =========================================================

    private void CancelSpecialAction()
    {
        if (specialActionCoroutine != null)
        {
            StopCoroutine(
                specialActionCoroutine
            );

            specialActionCoroutine = null;
        }

        isDodging = false;
        isPreparingCounter = false;
        isCounterAttacking = false;
        isCounterDashing = false;
        isRecovering = false;

        damageAlreadyDealt = false;

        /*
         * Trở lại trạng thái Trigger thông thường.
         */
        SetGoblinTrigger(true);

        if (rb != null)
        {
            rb.linearVelocity =
                new Vector2(
                    0f,
                    rb.linearVelocity.y
                );
        }

        if (animator != null)
        {
            animator.SetBool(
                movingParameter,
                false
            );

            animator.ResetTrigger(
                attackParameter
            );
        }
    }

    private bool IsUsingSpecialAction()
    {
        return isDodging ||
               isPreparingCounter ||
               isCounterAttacking ||
               isCounterDashing ||
               isRecovering;
    }

    // =========================================================
    // DEATH
    // =========================================================

    protected override void Die()
    {
        /*
         * Bảo đảm Goblin không giữ Collider vật lý
         * hoặc tiếp tục lao khi đã chết.
         */
        CancelSpecialAction();
        SetGoblinTrigger(true);

        base.Die();
    }

    // =========================================================
    // DISABLE
    // =========================================================

    private void OnDisable()
    {
        CancelSpecialAction();

        /*
         * Bảo đảm lần bật object tiếp theo
         * Goblin không giữ Collider vật lý.
         */
        SetGoblinTrigger(true);
    }
}