using System.Collections;
using UnityEngine;

/// <summary>
/// Mimic kế thừa EnemyBase.
///
/// Vòng đời:
/// 1. Closed: giả dạng rương đóng.
/// 2. Transforming: biến hình và bất tử.
/// 3. Active: tuần tra, truy đuổi, nhận damage và Attack 1.
/// 4. DefeatedClosed: bị tiêu diệt và trở lại rương đóng.
/// 5. Opening: Player chạm lần nữa để mở rương.
/// 6. Opened: nhận thưởng và Mimic không hoạt động lại.
/// </summary>
public class MimicEnemy : EnemyBase
{
    private enum MimicPhase
    {
        Closed,
        Transforming,
        Active,
        DefeatedClosed,
        Opening,
        Opened
    }
    protected override void Awake()
    {
        base.Awake();

        /*
         * EnemyBase dùng attackParameter,
         * còn Mimic dùng Attack1.
         */
        attackParameter = attack1Parameter;

        /*
         * Lấy component rơi Food trên Mimic.
         */
        enemyFoodDrop =
            GetComponent<EnemyFoodDrop>();
    }
    [Header("===== AUDIO TRANSFORM =====")]

    [Tooltip("Âm thanh phát khi Mimic bắt đầu biến hình.")]
    [SerializeField]
    private AudioClip transformSound;

    [Tooltip("Âm lượng âm thanh Transform.")]
    [SerializeField, Range(0f, 1f)]
    private float transformVolume = 1f;

    // =========================================================
    // ANIMATOR
    // =========================================================

    [Header("===== ANIMATOR MIMIC =====")]

    [Tooltip("Trigger chạy animation biến hình.")]
    [SerializeField]
    private string transformParameter = "Transform";

    [Tooltip("Trigger Attack 1: há miệng, lao tới và cắn.")]
    [SerializeField]
    private string attack1Parameter = "Attack1";

    [Tooltip("Trigger animation Opening sau khi Mimic bị tiêu diệt.")]
    [SerializeField]
    private string openingParameter = "Opening";

    [Tooltip("Tên state rương đóng.")]
    [SerializeField]
    private string idleClosedStateName = "Mimic_IdleClosed";

    [Tooltip("Tên state rương đã mở.")]
    [SerializeField]
    private string idleOpenStateName = "Mimic_IdleOpen";
    // =========================================================
    // AUDIO
    // =========================================================
    private void PlayTransformSound()
    {
        if (audioSource == null ||
            transformSound == null)
        {
            return;
        }

        audioSource.PlayOneShot(
            transformSound,
            transformVolume
        );
    }

    // =========================================================
    // BIẾN HÌNH
    // =========================================================

    [Header("===== BIẾN HÌNH =====")]

    [Tooltip(
        "Thời gian dự phòng chờ animation Transform hoàn thành. " +
        "Nên đặt bằng độ dài clip Transform."
    )]
    [SerializeField, Min(0.1f)]
    private float transformDuration = 1f;

    [Tooltip(
        "Collider dùng để phát hiện Player chạm Mimic. " +
        "Nên là Collider2D của object con và bật Is Trigger."
    )]
    [SerializeField]
    private Collider2D touchTrigger;

    // =========================================================
    // ATTACK 1: LAO TỚI CẮN
    // =========================================================

    [Header("===== ATTACK 1: LAO TỚI CẮN =====")]

    [Tooltip("Khoảng cách tối đa để Mimic bắt đầu tấn công.")]
    [SerializeField, Min(0.1f)]
    private float biteAttackStartDistance = 3.5f;

    [Tooltip("Điểm gây damage ở miệng Mimic.")]
    [SerializeField]
    private Transform biteAttackPoint;

    [Tooltip("Bán kính vùng cắn.")]
    [SerializeField, Min(0.05f)]
    private float biteAttackRadius = 0.9f;

    [Tooltip("Sát thương của cú cắn.")]
    [SerializeField, Min(0)]
    private int biteDamage = 20;

    [Tooltip("Tốc độ Mimic lao về phía Player.")]
    [SerializeField, Min(0f)]
    private float biteDashSpeed = 8f;

    [Tooltip("Thời gian tối đa Mimic được phép lao.")]
    [SerializeField, Min(0.01f)]
    private float biteDashDuration = 0.35f;

    [Tooltip("Khoảng cách Mimic dừng lại trước Player.")]
    [SerializeField, Min(0.05f)]
    private float biteStopDistance = 0.7f;

    [Tooltip(
        "Bật để Mimic tiếp tục cập nhật vị trí Player trong lúc lao."
    )]
    [SerializeField]
    private bool trackPlayerWhileDashing = true;

    [Header("===== KHỰNG SAU KHI CẮN =====")]

    [Tooltip(
        "Thời gian Mimic đứng khựng sau khi kết thúc cú cắn. " +
        "Player có thể tận dụng để phản công."
    )]
    [SerializeField, Min(0f)]
    private float biteRecoveryTime = 0.65f;

    // =========================================================
    // DEATH VÀ PHẦN THƯỞNG
    // =========================================================

    [Header("===== DEATH VÀ PHẦN THƯỞNG =====")]

    [Tooltip(
        "Thời gian chờ animation Death trước khi Mimic trở lại rương đóng."
    )]
    [SerializeField, Min(0f)]
    private float returnToClosedDelay = 1f;

    [Tooltip("Thời gian animation Opening.")]
    [SerializeField, Min(0f)]
    private float openingDuration = 1f;

    [Tooltip("Số coins Player nhận khi mở Mimic đã bị tiêu diệt.")]
    [SerializeField, Min(0)]
    private int coinReward = 40;

    [Tooltip(
        "Prefab xu xuất hiện khi Mimic mở. " +
        "Kéo prefab Coins từ cửa sổ Project vào đây."
    )]
    [SerializeField]
    private GameObject fakeCoinPrefab;

    [Tooltip("Vị trí tạo xu. Có thể tạo object con tên CoinSpawnPoint.")]
    [SerializeField]
    private Transform coinSpawnPoint;

    [Tooltip(
        "Thời gian chờ để animation xu hiện ra hoàn toàn. " +
        "Hết thời gian này Player mới nhận được coins."
    )]
    [SerializeField, Min(0f)]
    private float coinAppearDuration = 0.8f;

    [Tooltip(
        "Thời gian giữ xu trên màn hình sau khi Player đã nhận thưởng."
    )]
    [SerializeField, Min(0f)]
    private float coinStayAfterReward = 1f;
    [Tooltip("Tên chính xác của state animation Opening.")]
    [SerializeField]
    private string openingStateName = "Mimic_Opening";

    // =========================================================
    // TRẠNG THÁI
    // =========================================================

    [SerializeField]
    private MimicPhase currentMimicPhase =
        MimicPhase.Closed;

    private bool isBiteDashing;

    private float biteDashEndTime;
    private float lockedDashDirection = 1f;

    private float biteAttackPointOriginalX;
    private bool isRecoveringAfterBite;
    private Coroutine biteRecoveryCoroutine;

    private bool rewardGiven;
    private bool transformRoutineRunning;

    private Coroutine mimicRoutine;
    private GameObject spawnedFakeCoin;
    private EnemyFoodDrop enemyFoodDrop;

    // =========================================================
    // KHỞI TẠO
    // =========================================================

    protected override void Start()
    {
        base.Start();

        if (biteAttackPoint != null)
        {
            biteAttackPointOriginalX =
                Mathf.Abs(
                    biteAttackPoint.localPosition.x
                );
        }

        currentMimicPhase =
            MimicPhase.Closed;

        currentState =
            EnemyState.PatrolIdle;
        StopMovement();

        if (animator != null &&
            !string.IsNullOrEmpty(
                idleClosedStateName
            ))
        {
            animator.Play(
                idleClosedStateName,
                0,
                0f
            );
        }
    }

    // =========================================================
    // UPDATE
    // =========================================================

    protected override void Update()
    {
        /*
         * Mimic chỉ sử dụng AI EnemyBase
         * sau khi biến hình hoàn tất.
         */
        if (currentMimicPhase !=
            MimicPhase.Active)
        {
            return;
        }

        base.Update();
    }

    protected override void FixedUpdate()
    {
        if (currentMimicPhase !=
            MimicPhase.Active)
        {
            StopMovement();
            return;
        }

        /*
         * Khi Animation Event bật lao cắn,
         * ưu tiên di chuyển lao thay cho AI thông thường.
         */
        if (isBiteDashing)
        {
            MoveBiteDash();
            return;
        }

        if (isRecoveringAfterBite)
        {
            StopMovement();
            return;
        }

        base.FixedUpdate();
    }

    // =========================================================
    // PLAYER CHẠM MIMIC
    // =========================================================

    private void OnTriggerEnter2D(
        Collider2D other)
    {
        TryInteractWithPlayer(other);
    }

    private void OnCollisionEnter2D(
        Collision2D collision)
    {
        if (collision.collider != null)
        {
            TryInteractWithPlayer(
                collision.collider
            );
        }
    }

    private void TryInteractWithPlayer(
        Collider2D other)
    {
        if (other == null)
        {
            return;
        }

        GameObject playerObject =
            ResolvePlayerObject(other);

        if (playerObject == null)
        {
            return;
        }

        /*
         * Player chạm lần đầu:
         * Mimic biến hình thành quái.
         */
        if (currentMimicPhase ==
            MimicPhase.Closed)
        {
            StartTransform();
            return;
        }

        /*
         * Player chạm sau khi Mimic bị tiêu diệt:
         * mở rương và nhận thưởng.
         */
        if (currentMimicPhase ==
            MimicPhase.DefeatedClosed)
        {
            StartOpening(playerObject);
        }
    }

    private GameObject ResolvePlayerObject(
        Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            return other.gameObject;
        }

        if (other.attachedRigidbody != null &&
            other.attachedRigidbody.CompareTag(
                "Player"
            ))
        {
            return other
                .attachedRigidbody
                .gameObject;
        }

        Transform currentTransform =
            other.transform;

        while (currentTransform != null)
        {
            if (currentTransform.CompareTag(
                    "Player"))
            {
                return currentTransform.gameObject;
            }

            currentTransform =
                currentTransform.parent;
        }

        return null;
    }

    // =========================================================
    // TRANSFORM
    // =========================================================

    private void StartTransform()
    {
        if (currentMimicPhase !=
                MimicPhase.Closed ||
            transformRoutineRunning)
        {
            return;
        }

        currentMimicPhase =
            MimicPhase.Transforming;

        currentState =
            EnemyState.PatrolIdle;

        transformRoutineRunning = true;

        StopMovement();

        // Phát âm thanh biến hình một lần.
        PlayTransformSound();

        if (animator != null)
        {
            animator.ResetTrigger(
                transformParameter
            );

            animator.SetTrigger(
                transformParameter
            );
        }

        StopMimicRoutine();

        mimicRoutine =
            StartCoroutine(
                TransformCoroutine()
            );
    }

    private IEnumerator TransformCoroutine()
    {
        /*
         * Trong thời gian Transform,
         * TakeDamage sẽ không cho Mimic mất máu.
         */
        yield return new WaitForSeconds(
            transformDuration
        );

        mimicRoutine = null;

        FinishTransform();
    }

    /// <summary>
    /// Có thể đặt Animation Event này ở frame cuối clip Transform.
    /// </summary>
    public void AnimationEvent_FinishTransform()
    {
        FinishTransform();
    }

    private void FinishTransform()
    {
        if (currentMimicPhase != MimicPhase.Transforming)
        {
            return;
        }

        if (mimicRoutine != null)
        {
            StopCoroutine(mimicRoutine);
            mimicRoutine = null;
        }

        transformRoutineRunning = false;

        currentMimicPhase = MimicPhase.Active;
        currentState = EnemyState.Patrol;

        currentHealth = maxHealth;
        damageAlreadyDealt = false;

        /*
         * Cho phép Mimic tấn công ngay sau khi Transform.
         * Không phải chờ cooldown cũ.
         */
        nextAttackTime = Time.time;

        StopMovement();

        /*
         * Nếu Player đang đứng gần thì quay mặt về Player ngay.
         */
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

            float horizontalDistance =
                Mathf.Abs(
                    player.position.x -
                    transform.position.x
                );

            /*
             * Player vẫn đứng gần sau khi Transform:
             * Mimic cắn ngay.
             */
            if (horizontalDistance <= biteAttackStartDistance)
            {
                StartAttack();
            }
        }
    }

    // =========================================================
    // KIỂM TRA ATTACK
    // =========================================================

    protected override bool CanAttackPlayer()
    {
        if (currentMimicPhase != MimicPhase.Active ||
            player == null ||
            isRecoveringAfterBite ||
            Time.time < nextAttackTime)
        {
            return false;
        }

        /*
         * Chỉ xét khoảng cách ngang vì đây là game platformer.
         */
        float horizontalDistance =
            Mathf.Abs(
                player.position.x -
                transform.position.x
            );

        /*
         * Không cho Mimic cắn Player ở tầng quá cao hoặc quá thấp.
         */
        float verticalDistance =
            Mathf.Abs(
                player.position.y -
                transform.position.y
            );

        return horizontalDistance <= biteAttackStartDistance &&
               verticalDistance <= 1.5f;
    }

    // =========================================================
    // ATTACK 1 DUY NHẤT
    // =========================================================

    protected override void StartAttack()
    {
        if (currentMimicPhase !=
                MimicPhase.Active ||
            isRecoveringAfterBite ||
            currentState ==
                EnemyState.Attack ||
            currentState ==
                EnemyState.Hurt ||
            currentState ==
                EnemyState.Death)
        {
            return;
        }

        currentState =
            EnemyState.Attack;

        damageAlreadyDealt = false;

        nextAttackTime =
            Time.time + attackCooldown;

        StopMovement();
        PlayAttackSound();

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
                lockedDashDirection =
                    direction;

                SetFacingDirection(
                    direction
                );
            }
        }

        if (animator != null)
        {
            animator.ResetTrigger(
                hurtParameter
            );

            animator.ResetTrigger(
                attack1Parameter
            );

            animator.SetTrigger(
                attack1Parameter
            );
        }
    }

    // =========================================================
    // LAO TỚI PLAYER
    // =========================================================

    /// <summary>
    /// Đặt Animation Event tại frame Mimic bắt đầu lao.
    /// </summary>
    public void AnimationEvent_StartBiteDash()
    {
        if (currentMimicPhase !=
                MimicPhase.Active ||
            currentState !=
                EnemyState.Attack)
        {
            return;
        }

        isBiteDashing = true;

        biteDashEndTime =
            Time.time +
            biteDashDuration;
    }

    private void MoveBiteDash()
    {
        if (rb == null)
        {
            StopBiteDash();
            return;
        }

        if (player == null ||
            Time.time >= biteDashEndTime)
        {
            StopBiteDash();
            return;
        }

        float differenceX =
            player.position.x -
            transform.position.x;

        float distanceX =
            Mathf.Abs(differenceX);

        /*
         * Đến gần Player thì dừng,
         * tránh lao vượt qua phía sau Player.
         */
        if (distanceX <=
            biteStopDistance)
        {
            StopBiteDash();
            return;
        }

        float dashDirection =
            lockedDashDirection;

        if (trackPlayerWhileDashing)
        {
            float newDirection =
                Mathf.Sign(differenceX);

            if (!Mathf.Approximately(
                    newDirection,
                    0f))
            {
                dashDirection =
                    newDirection;

                lockedDashDirection =
                    newDirection;

                SetFacingDirection(
                    newDirection
                );
            }
        }

        /*
         * Giới hạn tốc độ ở frame cuối,
         * tránh Mimic vượt qua điểm dừng trước Player.
         */
        float maximumSpeedBeforePlayer =
            Mathf.Max(
                0f,
                (distanceX -
                 biteStopDistance) /
                Time.fixedDeltaTime
            );

        float actualSpeed =
            Mathf.Min(
                biteDashSpeed,
                maximumSpeedBeforePlayer
            );

        rb.linearVelocity =
            new Vector2(
                dashDirection *
                actualSpeed,
                rb.linearVelocity.y
            );
    }

    private void StopBiteDash()
    {
        isBiteDashing = false;

        if (rb != null)
        {
            rb.linearVelocity =
                new Vector2(
                    0f,
                    rb.linearVelocity.y
                );
        }
    }

    /// <summary>
    /// Đặt Animation Event tại frame Mimic kết thúc phần lao.
    /// </summary>
    public void AnimationEvent_StopBiteDash()
    {
        StopBiteDash();
    }

    // =========================================================
    // GÂY DAMAGE
    // =========================================================

    /// <summary>
    /// Đặt Animation Event tại frame miệng Mimic cắn trúng.
    /// </summary>
    public override void AnimationEvent_DealDamage()
    {
        if (currentMimicPhase !=
                MimicPhase.Active ||
            currentState !=
                EnemyState.Attack ||
            damageAlreadyDealt)
        {
            return;
        }

        Vector2 damageCenter =
            biteAttackPoint != null
                ? biteAttackPoint.position
                : attackPoint != null
                    ? attackPoint.position
                    : transform.position;

        Collider2D playerCollider =
            Physics2D.OverlapCircle(
                damageCenter,
                biteAttackRadius,
                playerLayer
            );

        if (playerCollider == null)
        {
            Debug.Log(
                "Mimic cắn hụt."
            );

            return;
        }

        PlayerHealth playerHealth =
            playerCollider
                .GetComponentInParent<PlayerHealth>();

        if (playerHealth == null)
        {
            Debug.LogWarning(
                "Mimic tìm thấy Collider Player " +
                "nhưng không tìm thấy PlayerHealth.",
                playerCollider.gameObject
            );

            return;
        }

        /*
         * Chỉ khóa damage sau khi đã thực sự
         * tìm thấy PlayerHealth.
         */
        damageAlreadyDealt = true;

        playerHealth.TakeDamage(
            biteDamage,
            transform.position
        );

        Debug.Log(
            $"Mimic cắn gây {biteDamage} damage."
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

        StopBiteDash();
        damageAlreadyDealt = false;

        if (animator != null)
        {
            animator.ResetTrigger(attack1Parameter);
        }

        if (biteRecoveryCoroutine != null)
        {
            StopCoroutine(biteRecoveryCoroutine);
        }

        biteRecoveryCoroutine =
            StartCoroutine(BiteRecoveryCoroutine());
    }

    private IEnumerator BiteRecoveryCoroutine()
    {
        isRecoveringAfterBite = true;
        currentState = EnemyState.PatrolIdle;
        StopMovement();

        if (biteRecoveryTime > 0f)
        {
            yield return new WaitForSeconds(biteRecoveryTime);
        }

        isRecoveringAfterBite = false;
        biteRecoveryCoroutine = null;

        if (currentMimicPhase != MimicPhase.Active ||
            currentState == EnemyState.Death)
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
            StopChasingAndReturn();
        }
    }

    // =========================================================
    // NHẬN DAMAGE
    // =========================================================

    public override void TakeDamage(
        int damage,
        Vector3 attackSourcePosition)
    {
        /*
         * Mimic chỉ nhận damage khi đã Transform xong.
         * Các giai đoạn còn lại đều bất tử.
         */
        if (currentMimicPhase !=
            MimicPhase.Active)
        {
            return;
        }

        StopBiteDash();
        StopBiteRecovery();

        base.TakeDamage(
            damage,
            attackSourcePosition
        );
    }

    public override void TakeDamage(
        int damage)
    {
        if (currentMimicPhase !=
            MimicPhase.Active)
        {
            return;
        }

        StopBiteDash();
        StopBiteRecovery();

        base.TakeDamage(damage);
    }

    // =========================================================
    // HURT
    // =========================================================

    protected override IEnumerator HurtCoroutine()
    {
        StopBiteDash();

        yield return base.HurtCoroutine();
    }

    // =========================================================
    // DEATH RIÊNG
    // =========================================================

protected override void Die()
{
    if (currentMimicPhase !=
            MimicPhase.Active ||
        currentState ==
            EnemyState.Death)
    {
        return;
    }

    currentState =
        EnemyState.Death;

    /*
     * Mimic không sử dụng base.Die(),
     * vì vậy phải gọi DropFood riêng.
     */
    if (enemyFoodDrop != null)
    {
        enemyFoodDrop.DropFood();
    }
    else
    {
        Debug.LogWarning(
            "MimicEnemy: Chưa gắn EnemyFoodDrop.",
            gameObject
        );
    }

    /*
     * Khóa Mimic khỏi nhận thêm damage
     * trong thời gian chạy Death.
     */
    currentMimicPhase =
        MimicPhase.Transforming;

    StopBiteDash();
    StopBiteRecovery();

    damageAlreadyDealt = false;

    StopMovement();

    if (stateCoroutine != null)
    {
        StopCoroutine(
            stateCoroutine
        );

        stateCoroutine = null;
    }

    StopMimicRoutine();

    if (animator != null)
    {
        animator.ResetTrigger(
            attack1Parameter
        );

        animator.ResetTrigger(
            hurtParameter
        );

        animator.SetBool(
            movingParameter,
            false
        );

        animator.SetTrigger(
            deathParameter
        );
    }

    mimicRoutine =
        StartCoroutine(
            ReturnToClosedCoroutine()
        );
}

    private IEnumerator ReturnToClosedCoroutine()
    {
        yield return new WaitForSeconds(
            returnToClosedDelay
        );

        currentMimicPhase =
            MimicPhase.DefeatedClosed;

        currentState =
            EnemyState.PatrolIdle;

        StopMovement();

        if (animator != null &&
            !string.IsNullOrEmpty(
                idleClosedStateName
            ))
        {
            animator.Play(
                idleClosedStateName,
                0,
                0f
            );
        }

        mimicRoutine = null;
    }

    // =========================================================
    // OPENING VÀ NHẬN COINS
    // =========================================================
    private void StartOpening(GameObject playerObject)
    {
        if (currentMimicPhase != MimicPhase.DefeatedClosed ||
            rewardGiven)
        {
            return;
        }

        rewardGiven = true;

        currentMimicPhase = MimicPhase.Opening;
        currentState = EnemyState.PatrolIdle;

        StopBiteDash();
        StopBiteRecovery();
        StopMovement();

        /*
         * Không cho Player kích hoạt rương thêm lần nữa
         * trong lúc Opening đang chạy.
         */
        if (touchTrigger != null)
        {
            touchTrigger.enabled = false;
        }

        StopMimicRoutine();

        if (animator != null)
        {
            /*
             * Xóa các Trigger cũ để Attack, Hurt hoặc Death
             * không giành quyền chuyển animation.
             */
            animator.ResetTrigger(attack1Parameter);
            animator.ResetTrigger(hurtParameter);
            animator.ResetTrigger(deathParameter);
            animator.ResetTrigger(transformParameter);
            animator.ResetTrigger(openingParameter);

            animator.SetBool(movingParameter, false);

            /*
             * Phát trực tiếp state Opening.
             * Không còn phụ thuộc transition Any State.
             */
            if (!string.IsNullOrEmpty(openingStateName))
            {
                animator.Play(
                    openingStateName,
                    0,
                    0f
                );

                animator.Update(0f);
            }
            else
            {
                // Phương án dự phòng.
                animator.SetTrigger(openingParameter);
            }
        }

        mimicRoutine = StartCoroutine(
            OpeningCoroutine(playerObject)
        );
    }
    private IEnumerator OpeningCoroutine(GameObject playerObject)
    {
        /*
         * Chờ animation mở rương hoàn thành.
         */
        yield return new WaitForSeconds(openingDuration);

        /*
         * Animation Opening đã chạy hoàn chỉnh,
         * lúc này mới tạo xu.
         */
        SpawnFakeCoin();

        /*
         * Chờ xu hiện ra hoàn toàn.
         * Player chưa nhận coins trong thời gian này.
         */
        yield return new WaitForSeconds(coinAppearDuration);

        GiveCoinReward(playerObject);

        currentMimicPhase = MimicPhase.Opened;

        if (animator != null &&
            !string.IsNullOrEmpty(idleOpenStateName))
        {
            animator.Play(
                idleOpenStateName,
                0,
                0f
            );

            animator.Update(0f);
        }

        /*
         * Giữ xu thêm một lúc sau khi cộng coins.
         */
        yield return new WaitForSeconds(coinStayAfterReward);

        if (spawnedFakeCoin != null)
        {
            Destroy(spawnedFakeCoin);
            spawnedFakeCoin = null;
        }

        mimicRoutine = null;

        Destroy(gameObject);
    }

    private void GiveCoinReward(GameObject playerObject)
    {
        GameObject rewardTarget =
            player != null
                ? player.gameObject
                : playerObject;

        if (rewardTarget == null)
        {
            Debug.LogWarning(
                "MimicEnemy: Không tìm thấy Player để cộng coins.",
                gameObject
            );

            return;
        }

        rewardTarget.SendMessage(
            "AddCoins",
            coinReward,
            SendMessageOptions.DontRequireReceiver
        );

        Debug.Log(
            $"Xu đã hiện hoàn toàn. Player nhận {coinReward} coins."
        );
    }
    private void SpawnFakeCoin()
    {
        if (fakeCoinPrefab == null)
        {
            Debug.LogWarning(
                "MimicEnemy: Chưa gán Fake Coin Prefab.",
                gameObject
            );

            return;
        }

        Vector3 spawnPosition =
            coinSpawnPoint != null
                ? coinSpawnPoint.position
                : transform.position +
                  Vector3.up;

        spawnedFakeCoin =
            Instantiate(
                fakeCoinPrefab,
                spawnPosition,
                Quaternion.identity
            );

        /*
         * Không Destroy theo timer ở đây.
         * OpeningCoroutine sẽ xóa xu sau khi:
         * - Xu hiện hoàn toàn.
         * - Player nhận coins.
         * - Xu được giữ thêm một lúc.
         */
    }
    // =========================================================
    // HÀM HỖ TRỢ
    // =========================================================

    private void StopBiteRecovery()
    {
        isRecoveringAfterBite = false;

        if (biteRecoveryCoroutine != null)
        {
            StopCoroutine(biteRecoveryCoroutine);
            biteRecoveryCoroutine = null;
        }
    }

    private void StopMimicRoutine()
    {
        if (mimicRoutine == null)
        {
            return;
        }

        StopCoroutine(mimicRoutine);

        mimicRoutine = null;
    }

    // =========================================================
    // LẬT HƯỚNG BITE ATTACK POINT
    // =========================================================

    protected override void SetFacingDirection(float direction)
    {
        base.SetFacingDirection(direction);

        if (biteAttackPoint == null ||
            Mathf.Approximately(direction, 0f))
        {
            return;
        }

        Vector3 localPosition =
            biteAttackPoint.localPosition;

        localPosition.x =
            facingRight
                ? biteAttackPointOriginalX
                : -biteAttackPointOriginalX;

        biteAttackPoint.localPosition =
            localPosition;
    }

    // =========================================================
    // GIZMOS
    // =========================================================

    protected override void OnDrawGizmosSelected()
    {
        base.OnDrawGizmosSelected();

        Vector3 biteCenter =
            biteAttackPoint != null
                ? biteAttackPoint.position
                : attackPoint != null
                    ? attackPoint.position
                    : transform.position;

        Gizmos.DrawWireSphere(
            biteCenter,
            biteAttackRadius
        );
    }

    // =========================================================
    // DISABLE
    // =========================================================
    private void OnDisable()
    {
        isBiteDashing = false;
        isRecoveringAfterBite = false;

        if (biteRecoveryCoroutine != null)
        {
            StopCoroutine(biteRecoveryCoroutine);
            biteRecoveryCoroutine = null;
        }

        if (mimicRoutine != null)
        {
            StopCoroutine(mimicRoutine);
            mimicRoutine = null;
        }

        if (spawnedFakeCoin != null)
        {
            Destroy(spawnedFakeCoin);
            spawnedFakeCoin = null;
        }
    }
}