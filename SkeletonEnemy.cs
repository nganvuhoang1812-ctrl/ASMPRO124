using System.Collections;
using UnityEngine;

/// <summary>
/// Skeleton kế thừa EnemyBase.
///
/// Chức năng đặc biệt:
/// - Chặn đánh thường và Skill K từ phía trước.
/// - Player đánh phía sau vẫn gây damage.
/// - Khóa hướng khi đang dựng khiên và phản công.
/// - Khi Player ngừng đánh, Skeleton phản công với damage gấp đôi.
/// - Sau phản công chờ 0.5–1 giây mới quay về phía Player.
/// - Attack Air chỉ đẩy ngang, không hất Skeleton bay lên.
/// - Phát âm thanh khi dựng khiên.
/// - Phát âm thanh khi Player đánh trúng khiên.
/// </summary>
public class SkeletonEnemy : EnemyBase
{
    // =========================================================
    // DEFEND
    // =========================================================

    [Header("===== DEFEND =====")]

    [Tooltip("Tên Bool điều khiển animation dựng khiên.")]
    [SerializeField]
    private string defendParameter = "IsDefending";

    [Tooltip(
        "Sau lần bị đánh phía trước cuối cùng, " +
        "Skeleton giữ khiên thêm bao lâu."
    )]
    [SerializeField, Min(0.1f)]
    private float defendReleaseDelay = 0.6f;

    [Tooltip(
        "Khoảng sai số khi xác định nguồn đánh ở trước hoặc sau Skeleton."
    )]
    [SerializeField, Min(0f)]
    private float directionTolerance = 0.05f;

    // =========================================================
    // AUDIO KHIÊN
    // =========================================================

    [Header("===== AUDIO KHIÊN =====")]

    [Tooltip("Âm thanh phát khi Skeleton bắt đầu dựng khiên.")]
    [SerializeField]
    private AudioClip shieldRaiseSound;

    [Tooltip("Âm thanh phát khi Player đánh trúng mặt trước của khiên.")]
    [SerializeField]
    private AudioClip shieldBlockSound;

    [Tooltip("Âm lượng âm thanh dựng khiên.")]
    [SerializeField, Range(0f, 1f)]
    private float shieldRaiseVolume = 1f;

    [Tooltip("Âm lượng âm thanh va vào khiên.")]
    [SerializeField, Range(0f, 1f)]
    private float shieldBlockVolume = 1f;

    [Tooltip(
        "Khoảng nghỉ tối thiểu giữa hai lần phát âm thanh va vào khiên."
    )]
    [SerializeField, Min(0f)]
    private float shieldBlockSoundCooldown = 0.1f;

    private float nextShieldBlockSoundTime;

    // =========================================================
    // KNOCKBACK RIÊNG SKELETON
    // =========================================================

    [Header("===== KNOCKBACK RIÊNG SKELETON =====")]

    [Tooltip("Lực đẩy ngang khi trúng Attack Air.")]
    [SerializeField, Min(0f)]
    private float skeletonSlamKnockbackX = 3f;

    [Tooltip("Thời gian Skeleton bị đẩy ngang.")]
    [SerializeField, Min(0.01f)]
    private float skeletonSlamKnockbackDuration = 0.15f;

    // =========================================================
    // PHẢN CÔNG
    // =========================================================

    [Header("===== PHẢN CÔNG =====")]

    [Tooltip("Hệ số damage của đòn phản công.")]
    [SerializeField, Min(1f)]
    private float counterDamageMultiplier = 2f;

    [Tooltip(
        "Thời gian tối thiểu chờ sau phản công trước khi quay về phía Player."
    )]
    [SerializeField, Min(0f)]
    private float turnDelayMin = 0.5f;

    [Tooltip(
        "Thời gian tối đa chờ sau phản công trước khi quay về phía Player."
    )]
    [SerializeField, Min(0f)]
    private float turnDelayMax = 1f;

    [Tooltip(
        "Khoảng cách cho phép Skeleton tiếp tục Chase sau phản công."
    )]
    [SerializeField, Min(0.1f)]
    private float counterResumeChaseDistance = 8f;

    // =========================================================
    // TRẠNG THÁI
    // =========================================================

    private bool isDefending;
    private bool isCounterAttacking;
    private bool isWaitingToTurn;

    private float lastBlockedHitTime;

    private Coroutine delayedTurnCoroutine;

    // =========================================================
    // UPDATE
    // =========================================================

    protected override void Update()
    {
        if (currentState == EnemyState.Death)
        {
            base.Update();
            return;
        }

        if (isDefending)
        {
            UpdateDefense();
            SetMovingAnimation(false);
            return;
        }

        if (isCounterAttacking || isWaitingToTurn)
        {
            SetMovingAnimation(false);
            return;
        }

        base.Update();
    }

    protected override void FixedUpdate()
    {
        if (isDefending ||
            isCounterAttacking ||
            isWaitingToTurn)
        {
            StopMovement();
            return;
        }

        base.FixedUpdate();
    }

    // =========================================================
    // NHẬN DAMAGE
    // =========================================================

    public override void TakeDamage(
        int damage,
        Vector3 attackSourcePosition)
    {
        if (currentState == EnemyState.Death ||
            damage <= 0)
        {
            return;
        }

        bool attackFromFront =
            IsAttackFromFront(attackSourcePosition);

        /*
         * Đang dựng khiên và bị đánh phía trước:
         * chặn damage, làm mới thời gian giữ khiên
         * và phát âm thanh va vào khiên.
         */
        if (isDefending && attackFromFront)
        {
            lastBlockedHitTime = Time.time;
            PlayShieldBlockSound();
            return;
        }

        /*
         * Đòn đầu tiên từ phía trước:
         * dựng khiên và chặn luôn đòn đó.
         */
        if (!isDefending && attackFromFront)
        {
            BeginOrRefreshDefense();
            PlayShieldBlockSound();
            return;
        }

        /*
         * Đánh từ phía sau:
         * hủy trạng thái đặc biệt và nhận damage bình thường.
         */
        ResetSpecialCombatStates();

        base.TakeDamage(damage);
    }

    /// <summary>
    /// Damage không có vị trí, ví dụ Attack Air.
    /// Không bị khiên chặn.
    /// </summary>
    public override void TakeDamage(int damage)
    {
        if (currentState == EnemyState.Death ||
            damage <= 0)
        {
            return;
        }

        ResetSpecialCombatStates();
        base.TakeDamage(damage);
    }

    // =========================================================
    // KIỂM TRA TRƯỚC VÀ SAU
    // =========================================================

    private bool IsAttackFromFront(
        Vector3 attackSourcePosition)
    {
        float horizontalDifference =
            attackSourcePosition.x -
            transform.position.x;

        if (Mathf.Abs(horizontalDifference)
            <= directionTolerance)
        {
            return true;
        }

        bool sourceIsOnRight =
            horizontalDifference > 0f;

        return facingRight
            ? sourceIsOnRight
            : !sourceIsOnRight;
    }

    // =========================================================
    // DEFEND
    // =========================================================

    private void BeginOrRefreshDefense()
    {
        if (currentState == EnemyState.Death ||
            currentState == EnemyState.Hurt)
        {
            return;
        }

        lastBlockedHitTime = Time.time;

        if (isDefending)
        {
            return;
        }

        isDefending = true;
        isCounterAttacking = false;
        isWaitingToTurn = false;

        if (delayedTurnCoroutine != null)
        {
            StopCoroutine(delayedTurnCoroutine);
            delayedTurnCoroutine = null;
        }

        currentState = EnemyState.PatrolIdle;
        damageAlreadyDealt = false;

        StopMovement();

        if (stateCoroutine != null)
        {
            StopCoroutine(stateCoroutine);
            stateCoroutine = null;
        }

        PlayShieldRaiseSound();

        if (animator != null)
        {
            animator.ResetTrigger(attackParameter);
            animator.ResetTrigger(hurtParameter);

            animator.SetBool(movingParameter, false);
            animator.SetBool(defendParameter, true);
        }
    }

    private void UpdateDefense()
    {
        float timeWithoutAttack =
            Time.time - lastBlockedHitTime;

        if (timeWithoutAttack < defendReleaseDelay)
        {
            return;
        }

        StartCounterAttack();
    }

    private void CancelDefense()
    {
        if (!isDefending)
        {
            return;
        }

        isDefending = false;

        if (animator != null)
        {
            animator.SetBool(defendParameter, false);
        }
    }

    // =========================================================
    // PHẢN CÔNG
    // =========================================================

    private void StartCounterAttack()
    {
        if (!isDefending ||
            currentState == EnemyState.Death)
        {
            return;
        }

        isDefending = false;
        isCounterAttacking = true;
        isWaitingToTurn = false;

        currentState = EnemyState.Attack;

        damageAlreadyDealt = false;
        nextAttackTime = Time.time + attackCooldown;

        StopMovement();

        /*
         * Không đổi hướng tại đây.
         * Skeleton phản công theo đúng hướng đã dựng khiên.
         */
        if (animator != null)
        {
            animator.SetBool(defendParameter, false);

            animator.ResetTrigger(hurtParameter);
            animator.ResetTrigger(attackParameter);
            animator.SetTrigger(attackParameter);
        }
    }

    // =========================================================
    // DAMAGE CỦA SKELETON
    // =========================================================

    public override void AnimationEvent_DealDamage()
    {
        if (currentState != EnemyState.Attack ||
            damageAlreadyDealt)
        {
            return;
        }

        Vector2 center =
            attackPoint != null
                ? attackPoint.position
                : transform.position;

        Collider2D playerCollider =
            Physics2D.OverlapCircle(
                center,
                attackRadius,
                playerLayer
            );

        if (playerCollider == null)
        {
            return;
        }

        PlayerHealth playerHealth =
            playerCollider.GetComponentInParent<PlayerHealth>();

        if (playerHealth == null)
        {
            return;
        }

        damageAlreadyDealt = true;

        int finalDamage = attackDamage;

        if (isCounterAttacking)
        {
            finalDamage =
                Mathf.RoundToInt(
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
                ? $"Skeleton phản công gây {finalDamage} damage."
                : $"Skeleton tấn công gây {finalDamage} damage."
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

        if (animator != null)
        {
            animator.ResetTrigger(attackParameter);
        }

        if (!isCounterAttacking)
        {
            base.AnimationEvent_EndAttack();
            return;
        }

        isCounterAttacking = false;
        isWaitingToTurn = true;

        currentState = EnemyState.PatrolIdle;

        StopMovement();

        if (delayedTurnCoroutine != null)
        {
            StopCoroutine(delayedTurnCoroutine);
        }

        delayedTurnCoroutine =
            StartCoroutine(
                DelayedTurnAfterCounter()
            );
    }

    private IEnumerator DelayedTurnAfterCounter()
    {
        float minimum =
            Mathf.Min(turnDelayMin, turnDelayMax);

        float maximum =
            Mathf.Max(turnDelayMin, turnDelayMax);

        float randomDelay =
            Random.Range(minimum, maximum);

        yield return new WaitForSeconds(randomDelay);

        if (currentState == EnemyState.Death)
        {
            delayedTurnCoroutine = null;
            yield break;
        }

        isWaitingToTurn = false;

        if (player != null)
        {
            float direction =
                Mathf.Sign(
                    player.position.x -
                    transform.position.x
                );

            if (!Mathf.Approximately(direction, 0f))
            {
                SetFacingDirection(direction);
            }

            float distanceToPlayer =
                Vector2.Distance(
                    transform.position,
                    player.position
                );

            if (distanceToPlayer <=
                counterResumeChaseDistance)
            {
                StartChase();
            }
            else
            {
                currentState =
                    EnemyState.ReturnToPatrol;
            }
        }
        else
        {
            currentState =
                EnemyState.ReturnToPatrol;
        }

        delayedTurnCoroutine = null;
    }

    // =========================================================
    // ATTACK AIR KNOCKBACK
    // =========================================================

    public override void ApplySlamKnockback(
        Vector2 attackCenter,
        float forceX,
        float forceY,
        float duration)
    {
        if (IsDead())
        {
            return;
        }

        base.ApplySlamKnockback(
            attackCenter,
            skeletonSlamKnockbackX,
            0f,
            skeletonSlamKnockbackDuration
        );
    }

    // =========================================================
    // AUDIO KHIÊN
    // =========================================================

    private void PlayShieldRaiseSound()
    {
        if (audioSource == null ||
            shieldRaiseSound == null)
        {
            return;
        }

        audioSource.PlayOneShot(
            shieldRaiseSound,
            shieldRaiseVolume
        );
    }

    private void PlayShieldBlockSound()
    {
        if (audioSource == null ||
            shieldBlockSound == null)
        {
            return;
        }

        if (Time.time < nextShieldBlockSoundTime)
        {
            return;
        }

        nextShieldBlockSoundTime =
            Time.time +
            shieldBlockSoundCooldown;

        audioSource.PlayOneShot(
            shieldBlockSound,
            shieldBlockVolume
        );
    }

    // =========================================================
    // ANIMATION
    // =========================================================

    private void SetMovingAnimation(bool moving)
    {
        if (animator == null)
        {
            return;
        }

        animator.SetBool(
            movingParameter,
            moving
        );
    }

    // =========================================================
    // DỌN TRẠNG THÁI
    // =========================================================

    private void ResetSpecialCombatStates()
    {
        isDefending = false;
        isCounterAttacking = false;
        isWaitingToTurn = false;

        if (delayedTurnCoroutine != null)
        {
            StopCoroutine(delayedTurnCoroutine);
            delayedTurnCoroutine = null;
        }

        if (animator != null)
        {
            animator.SetBool(defendParameter, false);
            animator.SetBool(movingParameter, false);
            animator.ResetTrigger(attackParameter);
        }

        damageAlreadyDealt = false;
    }

    // =========================================================
    // HURT
    // =========================================================

    protected override IEnumerator HurtCoroutine()
    {
        ResetSpecialCombatStates();

        currentState = EnemyState.Hurt;

        StopMovement();

        if (animator != null)
        {
            animator.SetBool(defendParameter, false);
            animator.SetBool(movingParameter, false);

            animator.ResetTrigger(attackParameter);
            animator.SetTrigger(hurtParameter);
        }

        yield return new WaitForSeconds(hurtLockTime);

        if (currentState != EnemyState.Hurt)
        {
            yield break;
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
            currentState =
                EnemyState.ReturnToPatrol;
        }

        stateCoroutine = null;
    }

    // =========================================================
    // DEATH
    // =========================================================

    protected override void Die()
    {
        ResetSpecialCombatStates();
        base.Die();
    }

    // =========================================================
    // ON DISABLE
    // =========================================================

    private void OnDisable()
    {
        if (delayedTurnCoroutine != null)
        {
            StopCoroutine(delayedTurnCoroutine);
            delayedTurnCoroutine = null;
        }

        isDefending = false;
        isCounterAttacking = false;
        isWaitingToTurn = false;
    }
}