using System.Collections;
using UnityEngine;

/// <summary>
/// EyeEnemy kế thừa EnemyBase.
/// - Bay tuần tra bằng AI của EnemyBase.
/// - Khóa vị trí Player trước khi lao.
/// - Lao tới vị trí đã khóa, cắn, bay ngược lên rồi trở về điểm xuất phát cú lao.
/// - Lơ lửng hồi sức trước khi tiếp tục chiến đấu.
/// - Có anti-spam Hurt để không bị khóa animation liên tục.
/// </summary>
public class EyeEnemy : EnemyBase
{
    // =========================================================
    // AUDIO
    // =========================================================

    [Header("===== AUDIO =====")]

    [Tooltip("Âm thanh khi Eye phát hiện Player.")]
    [SerializeField]
    private AudioClip detectPlayerSound;

    [Tooltip("Âm thanh khi Eye bắt đầu lao.")]
    [SerializeField]
    private AudioClip dashSound;

    [SerializeField, Range(0f, 1f)]
    private float detectVolume = 1f;

    [SerializeField, Range(0f, 1f)]
    private float dashVolume = 1f;
    [Header("===== PHÁT HIỆN PLAYER =====")]
    [SerializeField, Min(0.1f)] private float eyeDetectionRange = 8f;
    [SerializeField, Min(0.1f)] private float maximumDetectionHeight = 6f;
    [SerializeField, Min(0.1f)] private float losePlayerRange = 11f;

    [Header("===== CHUẨN BỊ LAO =====")]
    [SerializeField, Min(0f)] private float attackWindupTime = 0.45f;
    [SerializeField] private string eyeAttackParameter = "Attack";
    [SerializeField, Min(0f)] private float targetLockDelay = 0.1f;

    [Header("===== LAO TẤN CÔNG =====")]
    [SerializeField, Min(0.1f)] private float dashSpeed = 14f;
    [SerializeField, Min(0.05f)] private float maximumDashDuration = 0.8f;
    [SerializeField, Min(0.01f)] private float targetReachDistance = 0.18f;
    [SerializeField, Min(0.05f)] private float biteDamageRadius = 0.55f;
    [SerializeField] private Transform bitePoint;
    [SerializeField, Min(0f)] private float biteHoldTime = 0.18f;

    [Header("===== CHOÁNG SAU KHI CẮN =====")]
    [Tooltip("Thời gian Eye đứng yên sau khi lao cắn để Player có thể phản công.")]
    [SerializeField, Min(0.1f)] private float stunAfterBiteDuration = 1.2f;

    [Tooltip("Trong lúc choáng, Eye nhận damage và có thể chạy Hurt animation.")]
    [SerializeField] private bool vulnerableWhileStunned = true;

    [Header("===== BAY LÊN VÀ QUAY VỀ =====")]
    [SerializeField, Min(0f)] private float riseHeightAfterBite = 1.5f;
    [SerializeField, Min(0.1f)] private float riseSpeed = 8f;
    [SerializeField, Min(0.1f)] private float returnSpeed = 7f;
    [SerializeField, Min(0.01f)] private float returnReachDistance = 0.12f;
    [SerializeField, Min(0f)] private float hoverRecoveryTime = 0.8f;

    [Header("===== HỒI CHIÊU =====")]
    [SerializeField, Min(0.5f)] private float dashCooldown = 2.5f;

    [Header("===== ANTI SPAM HURT =====")]
    [SerializeField, Min(0f)] private float eyeHurtCooldown = 0.75f;
    [SerializeField] private bool superArmorWhileDashing = true;
    [SerializeField] private bool superArmorWhileReturning = true;

    private bool isPreparingAttack;
    private bool isDashing;
    private bool isHoldingBite;
    private bool isStunnedAfterBite;
    private bool isRising;
    private bool isReturning;
    private bool isHoverRecovering;
    private bool isWaitingForNextDash;
    private bool damageAlreadyAppliedThisDash;

    private float nextDashTime;
    private float nextAllowedHurtTime;

    private Vector2 lockedTargetPosition;
    private Vector2 dashStartPosition;
    private Vector2 riseTargetPosition;

    private Coroutine attackSequenceCoroutine;

    protected override void Update()
    {
        if (currentState == EnemyState.Death)
        {
            base.Update();
            return;
        }

        if (IsUsingEyeSpecialAction())
        {
            FacePlayerWhileWaiting();
            SetMovingAnimation(false);
            return;
        }

        if (CanStartDashAttack())
        {
            StartDashAttackSequence();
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

        if (isDashing)
        {
            MoveDuringDash();
            return;
        }

        if (isRising)
        {
            MoveDuringRise();
            return;
        }

        if (isReturning)
        {
            MoveDuringReturn();
            return;
        }

        if (isPreparingAttack ||
            isHoldingBite ||
            isStunnedAfterBite ||
            isHoverRecovering ||
            isWaitingForNextDash)
        {
            StopMovement();
            return;
        }

        base.FixedUpdate();
    }

    private bool CanStartDashAttack()
    {
        /*
         * Không được tạo chuỗi tấn công mới khi coroutine cũ
         * vẫn còn tồn tại hoặc chưa hết hồi chiêu.
         */
        if (player == null ||
            attackSequenceCoroutine != null ||
            Time.time < nextDashTime ||
            currentState == EnemyState.Death ||
            currentState == EnemyState.Hurt ||
            IsUsingEyeSpecialAction())
        {
            return false;
        }

        Vector2 difference = player.position - transform.position;

        if (Mathf.Abs(difference.y) > maximumDetectionHeight)
        {
            return false;
        }

        return difference.magnitude <= eyeDetectionRange;
    }

    private bool IsPlayerStillInCombatRange()
    {
        if (player == null)
            return false;

        return Vector2.Distance(transform.position, player.position) <= losePlayerRange;
    }

    private void StartDashAttackSequence()
    {
        if (attackSequenceCoroutine != null ||
            Time.time < nextDashTime)
        {
            return;
        }

        CancelEyeAttackSequence();

        /*
         * Khóa tạm ngay khi bắt đầu để cùng một frame
         * không thể tạo nhiều coroutine Attack.
         */
        nextDashTime = Time.time + 0.1f;

        attackSequenceCoroutine =
            StartCoroutine(DashAttackSequence());
    }

    private IEnumerator DashAttackSequence()
    {
        isPreparingAttack = true;
        PlayDetectSound();
        isDashing = false;
        isHoldingBite = false;
        isStunnedAfterBite = false;
        isRising = false;
        isReturning = false;
        isHoverRecovering = false;
        damageAlreadyAppliedThisDash = false;

        /*
         * Lưu đúng điểm neo để Eye luôn quay lại đây sau khi cắn.
         */
        dashStartPosition = rb != null
            ? rb.position
            : (Vector2)transform.position;

        currentState = EnemyState.PatrolIdle;
        StopMovement();

        if (stateCoroutine != null)
        {
            StopCoroutine(stateCoroutine);
            stateCoroutine = null;
        }

        if (animator != null)
        {
            animator.SetBool(movingParameter, false);
            animator.ResetTrigger(hurtParameter);
            animator.ResetTrigger(attackParameter);
            animator.ResetTrigger(eyeAttackParameter);
            animator.SetTrigger(eyeAttackParameter);
        }

        float safeLockDelay = Mathf.Min(targetLockDelay, attackWindupTime);

        if (safeLockDelay > 0f)
            yield return new WaitForSeconds(safeLockDelay);

        LockCurrentPlayerPosition();

        float remainingWindup = Mathf.Max(0f, attackWindupTime - safeLockDelay);

        if (remainingWindup > 0f)
            yield return new WaitForSeconds(remainingWindup);

        if (currentState == EnemyState.Death)
        {
            attackSequenceCoroutine = null;
            yield break;
        }

        isPreparingAttack = false;
        isDashing = true;

        /*
         * Phát âm thanh lao.
         */
        PlayDashSound();

        float dashEndTime = Time.time + maximumDashDuration;

        while (isDashing && currentState != EnemyState.Death)
        {
            float distance = Vector2.Distance(transform.position, lockedTargetPosition);

            if (distance <= targetReachDistance || Time.time >= dashEndTime)
            {
                StopDash();
                break;
            }

            yield return null;
        }

        if (currentState == EnemyState.Death)
        {
            attackSequenceCoroutine = null;
            yield break;
        }

        isHoldingBite = true;
        StopMovement();
        TryDamagePlayer();

        if (biteHoldTime > 0f)
            yield return new WaitForSeconds(biteHoldTime);

        isHoldingBite = false;

        /*
         * Sau khi cắn, Eye bị choáng tại chỗ.
         * Đây là cửa sổ để Player áp sát và phản công.
         */
        isStunnedAfterBite = true;
        currentState = EnemyState.PatrolIdle;
        StopMovement();

        if (animator != null)
        {
            animator.ResetTrigger(eyeAttackParameter);
            animator.ResetTrigger(attackParameter);
            animator.SetBool(movingParameter, false);
        }

        float stunEndTime =
            Time.time + stunAfterBiteDuration;

        while (Time.time < stunEndTime &&
               currentState != EnemyState.Death)
        {
            StopMovement();
            yield return null;
        }

        isStunnedAfterBite = false;

        if (currentState == EnemyState.Death)
        {
            attackSequenceCoroutine = null;
            yield break;
        }

        while (currentState == EnemyState.Hurt)
        {
            StopMovement();
            yield return null;
        }

        riseTargetPosition = new Vector2(
            transform.position.x,
            transform.position.y + riseHeightAfterBite
        );

        isRising = true;

        while (isRising && currentState != EnemyState.Death)
        {
            if (Vector2.Distance(transform.position, riseTargetPosition) <= returnReachDistance)
            {
                isRising = false;
                StopMovement();
                break;
            }

            yield return null;
        }

        if (currentState == EnemyState.Death)
        {
            attackSequenceCoroutine = null;
            yield break;
        }

        /*
         * Xóa hoàn toàn vận tốc cũ trước khi bắt đầu quay về.
         */
        StopMovement();
        isReturning = true;

        while (isReturning && currentState != EnemyState.Death)
        {
            if (Vector2.Distance(transform.position, dashStartPosition) <= returnReachDistance)
            {
                transform.position = dashStartPosition;
                isReturning = false;
                StopMovement();
                break;
            }

            yield return null;
        }

        if (currentState == EnemyState.Death)
        {
            attackSequenceCoroutine = null;
            yield break;
        }

        /*
         * Eye đã quay về đúng điểm xuất phát.
         * Tắt Trigger Attack để animation không bị giữ ở trạng thái cắn.
         */
        if (animator != null)
        {
            animator.ResetTrigger(eyeAttackParameter);
            animator.ResetTrigger(attackParameter);
            animator.SetBool(movingParameter, false);
        }

        isHoverRecovering = true;
        isWaitingForNextDash = true;

        StopMovement();

        if (hoverRecoveryTime > 0f)
        {
            yield return new WaitForSeconds(
                hoverRecoveryTime
            );
        }

        isHoverRecovering = false;

        /*
         * Ghi thời điểm tuyệt đối được phép lao tiếp.
         * Cách này chắc chắn hơn việc chỉ WaitForSeconds,
         * tránh nhiều coroutine hoặc thay đổi trạng thái làm bỏ qua cooldown.
         */
        nextDashTime =
            Time.time + Mathf.Max(0.5f, dashCooldown);

        while (Time.time < nextDashTime &&
               currentState != EnemyState.Death)
        {
            StopMovement();
            yield return null;
        }

        isWaitingForNextDash = false;

        if (currentState == EnemyState.Death)
        {
            attackSequenceCoroutine = null;
            yield break;
        }

        /*
         * Nếu Player vẫn còn trong vùng:
         * Eye chuẩn bị cho lần lao tiếp theo.
         *
         * Nếu Player đã ra khỏi vùng:
         * Eye quay lại tuần tra.
         */
        /*
         * Kết thúc hoàn toàn coroutine trước.
         * Lần tấn công kế tiếp chỉ được bắt đầu ở Update
         * sau khi đã vượt qua nextDashTime.
         */
        attackSequenceCoroutine = null;

        if (player != null &&
            Vector2.Distance(
                transform.position,
                player.position
            ) <= eyeDetectionRange)
        {
            currentState = EnemyState.PatrolIdle;
        }
        else
        {
            currentState = EnemyState.ReturnToPatrol;
        }
    }

    private void LockCurrentPlayerPosition()
    {
        if (player != null)
        {
            lockedTargetPosition = player.position;

            float direction = Mathf.Sign(player.position.x - transform.position.x);
            if (!Mathf.Approximately(direction, 0f))
                SetFacingDirection(direction);
        }
        else
        {
            lockedTargetPosition = transform.position;
        }
    }

    private void MoveDuringDash()
    {
        if (rb == null)
            return;

        Vector2 currentPosition = rb.position;

        /*
         * Dùng MoveTowards thay vì gán velocity liên tục.
         * Nhờ đó Eye không thể bay vượt qua mục tiêu rồi tiếp tục bay ra xa.
         */
        Vector2 nextPosition = Vector2.MoveTowards(
            currentPosition,
            lockedTargetPosition,
            dashSpeed * Time.fixedDeltaTime
        );

        Vector2 movement = nextPosition - currentPosition;

        rb.linearVelocity = Vector2.zero;
        rb.MovePosition(nextPosition);

        if (!Mathf.Approximately(movement.x, 0f))
            SetFacingDirection(movement.x);

        TryDamagePlayer();

        /*
         * Khi đã chạm vị trí khóa, chốt chính xác vị trí và dừng lao.
         */
        if (Vector2.Distance(nextPosition, lockedTargetPosition)
            <= targetReachDistance)
        {
            rb.position = lockedTargetPosition;
            StopDash();
        }
    }

    private void StopDash()
    {
        isDashing = false;
        StopMovement();
    }

    private void MoveDuringRise()
    {
        if (rb == null)
            return;

        Vector2 currentPosition = rb.position;

        Vector2 nextPosition = Vector2.MoveTowards(
            currentPosition,
            riseTargetPosition,
            riseSpeed * Time.fixedDeltaTime
        );

        rb.linearVelocity = Vector2.zero;
        rb.MovePosition(nextPosition);

        /*
         * MoveTowards không vượt quá mục tiêu,
         * nên Eye sẽ không bay lên vô hạn.
         */
        if (Vector2.Distance(nextPosition, riseTargetPosition)
            <= returnReachDistance)
        {
            rb.position = riseTargetPosition;
            isRising = false;
            StopMovement();
        }
    }

    private void MoveDuringReturn()
    {
        if (rb == null)
            return;

        Vector2 currentPosition = rb.position;

        /*
         * MoveTowards luôn giới hạn bước di chuyển trong một FixedUpdate.
         * Đây là phần sửa chính cho lỗi Eye bay vượt qua điểm trở về.
         */
        Vector2 nextPosition = Vector2.MoveTowards(
            currentPosition,
            dashStartPosition,
            returnSpeed * Time.fixedDeltaTime
        );

        Vector2 movement = nextPosition - currentPosition;

        rb.linearVelocity = Vector2.zero;
        rb.MovePosition(nextPosition);

        if (!Mathf.Approximately(movement.x, 0f))
            SetFacingDirection(movement.x);

        if (Vector2.Distance(nextPosition, dashStartPosition)
            <= returnReachDistance)
        {
            rb.position = dashStartPosition;
            isReturning = false;
            StopMovement();
        }
    }

    private void TryDamagePlayer()
    {
        if (damageAlreadyAppliedThisDash)
            return;

        Vector2 damageCenter = bitePoint != null
            ? bitePoint.position
            : transform.position;

        Collider2D playerCollider = Physics2D.OverlapCircle(
            damageCenter,
            biteDamageRadius,
            playerLayer
        );

        if (playerCollider == null)
            return;

        PlayerHealth playerHealth = playerCollider.GetComponentInParent<PlayerHealth>();

        if (playerHealth == null)
            return;

        damageAlreadyAppliedThisDash = true;
        playerHealth.TakeDamage(attackDamage, transform.position);
    }

    public override void TakeDamage(int damage)
    {
        if (currentState == EnemyState.Death || damage <= 0)
            return;

        bool hasSuperArmor =
            !isStunnedAfterBite &&
            (
                (superArmorWhileDashing &&
                 (isPreparingAttack || isDashing || isHoldingBite)) ||
                (superArmorWhileReturning &&
                 (isRising || isReturning))
            );

        /*
         * Khi bị choáng, Eye vẫn mất máu ở mọi hit.
         * Hurt animation vẫn có cooldown để tránh bị khóa vô hạn.
         */
        if (isStunnedAfterBite && vulnerableWhileStunned)
        {
            if (Time.time < nextAllowedHurtTime)
            {
                ApplyDamageWithoutHurt(damage);
                return;
            }

            nextAllowedHurtTime =
                Time.time + eyeHurtCooldown;

            base.TakeDamage(damage);
            return;
        }

        if (hasSuperArmor || Time.time < nextAllowedHurtTime)
        {
            ApplyDamageWithoutHurt(damage);
            return;
        }

        nextAllowedHurtTime = Time.time + eyeHurtCooldown;
        base.TakeDamage(damage);
    }

    public override void TakeDamage(int damage, Vector3 attackSourcePosition)
    {
        TakeDamage(damage);
    }

    private void ApplyDamageWithoutHurt(int damage)
    {
        currentHealth -= damage;
        currentHealth = Mathf.Max(currentHealth, 0);

        if (currentHealth <= 0)
        {
            PlayDeathSound();
            Die();
        }
    }

    protected override IEnumerator HurtCoroutine()
    {
        /*
         * Bị đánh trong lúc choáng:
         * không hủy chuỗi Eye đang thực hiện.
         * Eye chạy Hurt tại chỗ rồi tiếp tục nằm trong cửa sổ phản công.
         */
        if (isStunnedAfterBite)
        {
            currentState = EnemyState.Hurt;
            StopMovement();

            if (animator != null)
            {
                animator.SetBool(movingParameter, false);
                animator.ResetTrigger(eyeAttackParameter);
                animator.ResetTrigger(attackParameter);
                animator.SetTrigger(hurtParameter);
            }

            yield return new WaitForSeconds(hurtLockTime);

            if (currentState == EnemyState.Death)
            {
                stateCoroutine = null;
                yield break;
            }

            currentState = EnemyState.PatrolIdle;
            StopMovement();

            stateCoroutine = null;
            yield break;
        }

        CancelEyeAttackSequence();

        currentState = EnemyState.Hurt;
        StopMovement();

        if (animator != null)
        {
            animator.SetBool(movingParameter, false);
            animator.ResetTrigger(eyeAttackParameter);
            animator.ResetTrigger(attackParameter);
            animator.SetTrigger(hurtParameter);
        }

        yield return new WaitForSeconds(hurtLockTime);

        if (currentState != EnemyState.Hurt)
        {
            stateCoroutine = null;
            yield break;
        }

        nextDashTime =
            Mathf.Max(
                nextDashTime,
                Time.time + 0.15f
            );

        ResumeEyeAI();
        stateCoroutine = null;
    }

    private void ResumeEyeAI()
    {
        if (currentState == EnemyState.Death)
            return;

        currentState = IsPlayerStillInCombatRange()
            ? EnemyState.Chase
            : EnemyState.ReturnToPatrol;
    }

    private void FacePlayerWhileWaiting()
    {
        if (player == null || isDashing || isReturning || isRising)
            return;

        float direction = Mathf.Sign(player.position.x - transform.position.x);

        if (!Mathf.Approximately(direction, 0f))
            SetFacingDirection(direction);
    }

    private void SetMovingAnimation(bool moving)
    {
        if (animator != null)
            animator.SetBool(movingParameter, moving);
    }

    private void CancelEyeAttackSequence()
    {
        if (attackSequenceCoroutine != null)
        {
            StopCoroutine(
                attackSequenceCoroutine
            );

            attackSequenceCoroutine = null;
        }

        isPreparingAttack = false;
        isDashing = false;
        isHoldingBite = false;
        isStunnedAfterBite = false;
        isRising = false;
        isReturning = false;
        isHoverRecovering = false;
        isWaitingForNextDash = false;

        damageAlreadyAppliedThisDash = false;

        StopMovement();

        if (animator != null)
        {
            animator.ResetTrigger(
                eyeAttackParameter
            );
        }
    }

    private bool IsUsingEyeSpecialAction()
    {
        return isPreparingAttack ||
               isDashing ||
               isHoldingBite ||
               isStunnedAfterBite ||
               isRising ||
               isReturning ||
               isHoverRecovering ||
               isWaitingForNextDash;
    }

    protected override void Die()
    {
        CancelEyeAttackSequence();
        base.Die();
    }

    private void OnDisable()
    {
        CancelEyeAttackSequence();
    }
    private void PlayDetectSound()
    {
        if (audioSource == null ||
            detectPlayerSound == null)
        {
            return;
        }

        audioSource.PlayOneShot(
            detectPlayerSound,
            detectVolume
        );
    }

    private void PlayDashSound()
    {
        if (audioSource == null ||
            dashSound == null)
        {
            return;
        }

        audioSource.PlayOneShot(
            dashSound,
            dashVolume
        );
    }
}