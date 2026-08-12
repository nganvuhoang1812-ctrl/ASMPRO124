using System.Collections;
using UnityEngine;

// Unity tự động yêu cầu các Component cần thiết trên Player.
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(BoxCollider2D))]
[RequireComponent(typeof(Animator))]
[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(PlayerAudio))]
[RequireComponent(typeof(PlayerAttackDamage))]
public class PlayerMovement : MonoBehaviour
{
    // ==================== CÀI ĐẶT TRONG INSPECTOR ====================

    [Header("Di chuyển")]
    [SerializeField] private float moveSpeed = 7f;
    [SerializeField] private float jumpForce = 12f;

    [Header("Buff Food")]
    [Tooltip(
        "Hệ số tốc độ do Food cung cấp. " +
        "1 = tốc độ gốc, 1.02 = tăng 2%, 1.10 = tăng 10%."
    )]
    [SerializeField, Min(0f)]
    private float foodMoveSpeedMultiplier = 1f;

    [Header("Kiểm tra mặt đất")]
    [SerializeField] private LayerMask groundLayer;
    [SerializeField, Range(0.1f, 1f)] private float groundCheckWidth = 0.8f;
    [SerializeField] private float groundCheckHeight = 0.12f;

    [Header("Đánh thường")]
    [SerializeField] private KeyCode attackKey = KeyCode.J;
    [SerializeField] private float attackCooldown = 0.35f;

    [Tooltip(
        "Thời gian Player bị khóa di chuyển ngang sau khi bắt đầu đánh thường. " +
        "Nên đặt khoảng 0.15 đến 0.30 giây."
    )]
    [SerializeField, Min(0f)]
    private float normalAttackMovementLockTime = 0.25f;

    [Header("Tấn công xuống sau Double Jump")]
    [SerializeField] private float slamSpeed = 25f;
    [SerializeField] private float slamGravityScale = 8f;
    [SerializeField] private bool lockHorizontalWhileSlamming = true;

    [Tooltip("Thời gian hồi chiêu Attack Air.")]
    [SerializeField] private float slamCooldown = 3f;

    [Header("Lướt")]
    [SerializeField] private KeyCode dashKey = KeyCode.LeftShift;
    [SerializeField] private float dashSpeed = 16f;
    [SerializeField] private float dashDuration = 0.2f;
    [SerializeField] private float dashCooldown = 2f;
    [SerializeField] private float dashManaCost = 10f;
    [SerializeField] private Transform attackPoint;

    // ==================== COMPONENT ====================

    private Rigidbody2D rb;
    private BoxCollider2D boxCollider;
    private Animator animator;
    private SpriteRenderer spriteRenderer;
    private PlayerAudio playerAudio;
    private PlayerMana playerMana;
    private PlayerAttackDamage playerAttackDamage;
    private PlayerComboSkill playerComboSkill;

    private float nextSlamTime;
    private float attackPointOriginalX;

    // ==================== TRẠNG THÁI PLAYER ====================

    private float horizontalInput;
    private float normalGravityScale;

    private bool isGrounded;
    private bool wasGrounded;
    private bool isDashing;
    private bool isSlamming;

    private int jumpCount;
    private const int MaxJumpCount = 2;

    private int playerLayerIndex;
    private int enemyLayerIndex;

    // Trạng thái IgnoreLayerCollision thực tế đang áp dụng.
    private bool ignoringEnemyCollision;

    /*
     * Mỗi hệ thống giữ một cờ riêng.
     * Nhờ vậy J+K kết thúc sẽ không vô tình bật lại collision
     * nếu K+L hoặc Slam vẫn đang cần xuyên Enemy.
     */
    private bool slamIgnoringEnemyCollision;
    private bool dashSkillKLIgnoringEnemyCollision;
    private bool comboSkillIgnoringEnemyCollision;

    // Thời gian đánh.
    private float nextAttackTime;
    private Coroutine normalAttackLockCoroutine;
    private Coroutine pendingAttackInputCoroutine;

    // Thông tin lướt.
    private float dashDirection;
    private float dashEndTime;
    private float nextDashTime;

    // =========================================================
    // KHÓA ĐIỀU KHIỂN THEO TỪNG NGUỒN
    // =========================================================

    [System.Flags]
    private enum ControlLockReason
    {
        None = 0,
        NormalAttack = 1 << 0,
        SkillK = 1 << 1,
        ComboSkill = 1 << 2,
        Health = 1 << 3,

        // Skill tổ hợp K+L tự điều khiển vận tốc Rigidbody.
        DashSkillKL = 1 << 4
    }

    private ControlLockReason controlLocks =
        ControlLockReason.None;

    private const ControlLockReason ActionMovementLocks =
        ControlLockReason.NormalAttack |
        ControlLockReason.SkillK |
        ControlLockReason.ComboSkill;

    public float BaseMoveSpeed => moveSpeed;

    public float CurrentMoveSpeed =>
        moveSpeed * foodMoveSpeedMultiplier;

    public float FoodMoveSpeedMultiplier =>
        foodMoveSpeedMultiplier;

    public bool IsControlLocked =>
        controlLocks != ControlLockReason.None;

    public bool IsDashing => isDashing;
    public bool IsSlamming => isSlamming;
    public bool IsGrounded => isGrounded;

    // ==================== TÊN PARAMETER ANIMATOR ====================

    private static readonly int SpeedHash =
        Animator.StringToHash("Speed");

    private static readonly int IsGroundedHash =
        Animator.StringToHash("IsGrounded");

    private static readonly int JumpHash =
        Animator.StringToHash("Jump");

    private static readonly int DoubleJumpHash =
        Animator.StringToHash("DoubleJump");

    private static readonly int AttackHash =
        Animator.StringToHash("Attack");

    private static readonly int SlamHash =
        Animator.StringToHash("Slam");

    private static readonly int IsSlammingHash =
        Animator.StringToHash("IsSlamming");

    private static readonly int DashHash =
        Animator.StringToHash("Dash");

    private static readonly int IsDashingHash =
        Animator.StringToHash("IsDashing");

    // ==================== HÀM UNITY ====================

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        boxCollider = GetComponent<BoxCollider2D>();
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        playerAudio = GetComponent<PlayerAudio>();
        playerMana = GetComponent<PlayerMana>();
        playerAttackDamage = GetComponent<PlayerAttackDamage>();
        playerComboSkill = GetComponent<PlayerComboSkill>();

        normalGravityScale = rb.gravityScale;

        playerLayerIndex = LayerMask.NameToLayer("Player");
        enemyLayerIndex = LayerMask.NameToLayer("Enemy");

        // Kiểm tra xem Layer Player và Enemy đã được tạo trong Unity chưa.
        if (playerLayerIndex == -1 || enemyLayerIndex == -1)
        {
            Debug.LogError(
                "Chưa tạo Layer Player hoặc Enemy trong Unity.",
                gameObject
            );
        }

        // Nếu chưa gán trong Inspector thì tự tìm object con tên AttackPoint.
        if (attackPoint == null)
        {
            attackPoint = transform.Find("AttackPoint");
        }

        // Lưu khoảng cách X gốc để đổi AttackPoint sang trái/phải.
        if (attackPoint != null)
        {
            attackPointOriginalX =
                Mathf.Abs(attackPoint.localPosition.x);

            if (attackPointOriginalX <= 0.001f)
            {
                Debug.LogWarning(
                    "AttackPoint đang có Local Position X = 0. " +
                    "Hãy đặt AttackPoint lệch sang bên phải Player, ví dụ X = 0.8.",
                    attackPoint
                );
            }
        }
        else
        {
            Debug.LogError(
                "Chưa gán AttackPoint trong PlayerMovement và " +
                "không tìm thấy object con tên AttackPoint.",
                gameObject
            );
        }
    }

    private void Update()
    {
        CheckGround();

        /*
         * Khi bị khóa bởi Attack, Skill, Hurt hoặc Death:
         * - Không đọc phím di chuyển, nhảy, dash hoặc attack.
         * - PlayerMovement vẫn được bật để giữ kiểm tra Ground,
         *   Animator và các trạng thái vật lý hoạt động ổn định.
         */
        if (IsControlLocked)
        {
            horizontalInput = 0f;
            UpdateAnimation();
            return;
        }

        // Nhận phím A/D hoặc mũi tên trái/phải.
        horizontalInput = Input.GetAxisRaw("Horizontal");

        // Khi đang lướt hoặc đánh xuống thì không được nhảy và đổi hướng.
        if (!isDashing && !isSlamming)
        {
            HandleJump();
            FlipPlayer();
        }

        HandleDash();

        // Không cho đánh thường khi đang lướt.
        if (!isDashing)
        {
            HandleAttack();
        }

        UpdateAnimation();
    }

    private void FixedUpdate()
    {
        /*
         * Health lock không tự ghi đè vận tốc.
         * Nhờ vậy knockback từ Enemy vẫn hoạt động trong lúc Hurt.
         */
        if (HasControlLock(ControlLockReason.Health))
        {
            return;
        }

        /*
         * Skill K+L tự điều khiển Rigidbody trong lúc lao nhanh.
         * PlayerMovement không được ghi đè vận tốc của Skill.
         */
        if (HasControlLock(ControlLockReason.DashSkillKL))
        {
            return;
        }

        /*
         * Attack và Skill chỉ khóa chuyển động ngang.
         * Vận tốc Y vẫn được giữ để trọng lực tiếp tục hoạt động.
         */
        if (HasAnyControlLock(ActionMovementLocks))
        {
            StopHorizontalMovement();
            return;
        }

        // Lướt được ưu tiên cao nhất.
        if (isDashing)
        {
            MoveWhileDashing();
            return;
        }

        // Sau đó là tấn công xuống.
        if (isSlamming)
        {
            MoveWhileSlamming();
            return;
        }

        MovePlayer();
    }

    // ==================== DI CHUYỂN ====================

    private void MovePlayer()
    {
        rb.linearVelocity = new Vector2(
            horizontalInput * CurrentMoveSpeed,
            rb.linearVelocity.y
        );
    }

    private void StopHorizontalMovement()
    {
        if (rb == null || !rb.simulated)
        {
            return;
        }

        rb.linearVelocity = new Vector2(
            0f,
            rb.linearVelocity.y
        );
    }

    private void FlipPlayer()
    {
        // Lật Player theo vận tốc di chuyển thực tế.
        if (rb.linearVelocity.x > 0.01f)
        {
            SetFacingDirection(true);
        }
        else if (rb.linearVelocity.x < -0.01f)
        {
            SetFacingDirection(false);
        }
    }

    // Lật hướng Player và AttackPoint.
    private void SetFacingDirection(bool faceRight)
    {
        spriteRenderer.flipX = !faceRight;

        if (attackPoint != null)
        {
            Vector3 localPosition =
                attackPoint.localPosition;

            localPosition.x =
                faceRight
                    ? attackPointOriginalX
                    : -attackPointOriginalX;

            attackPoint.localPosition =
                localPosition;
        }
    }

    // ==================== KIỂM TRA MẶT ĐẤT ====================

    private void CheckGround()
    {
        Bounds bounds = boxCollider.bounds;

        Vector2 checkPosition = new Vector2(
            bounds.center.x,
            bounds.min.y - groundCheckHeight * 0.5f
        );

        Vector2 checkSize = new Vector2(
            bounds.size.x * groundCheckWidth,
            groundCheckHeight
        );

        Collider2D groundHit = Physics2D.OverlapBox(
            checkPosition,
            checkSize,
            0f,
            groundLayer
        );

        isGrounded = groundHit != null;

        // Chỉ chạy một lần vào thời điểm Player vừa chạm đất.
        if (isGrounded && !wasGrounded)
        {
            OnLanded();
        }

        wasGrounded = isGrounded;
    }

    private void OnLanded()
    {
        jumpCount = 0;

        if (isSlamming)
        {
            StopSlam();
        }

        animator.ResetTrigger(JumpHash);
        animator.ResetTrigger(DoubleJumpHash);
        animator.ResetTrigger(SlamHash);
    }

    // ==================== NHẢY VÀ DOUBLE JUMP ====================

    private void HandleJump()
    {
        if (!Input.GetKeyDown(KeyCode.Space))
        {
            return;
        }

        // Nhảy lần đầu khi đang đứng trên mặt đất.
        if (isGrounded)
        {
            Jump();
            jumpCount = 1;

            playerAudio.PlayJump();

            animator.ResetTrigger(DoubleJumpHash);
            animator.SetTrigger(JumpHash);
            return;
        }

        // Nhảy lần hai khi đang ở trên không.
        if (jumpCount == 1 && jumpCount < MaxJumpCount)
        {
            Jump();
            jumpCount = 2;

            playerAudio.PlayJump();

            animator.ResetTrigger(JumpHash);
            animator.SetTrigger(DoubleJumpHash);
        }
    }

    private void Jump()
    {
        rb.gravityScale = normalGravityScale;
        rb.linearVelocity = new Vector2(
            rb.linearVelocity.x,
            jumpForce
        );

        isGrounded = false;
        animator.SetBool(IsGroundedHash, false);
    }

    // ==================== ĐÁNH THƯỜNG VÀ ĐÁNH XUỐNG ====================

    private void HandleAttack()
    {
        if (!Input.GetKeyDown(attackKey))
        {
            return;
        }

        /*
         * Nếu PlayerComboSkill đã tiêu thụ J trong chính frame này
         * thì không tạo Attack thường.
         */
        if (playerComboSkill != null &&
            playerComboSkill.WasComboConsumedThisFrame)
        {
            return;
        }

        /*
         * Chờ một khoảng rất ngắn để xem người chơi có nhấn K
         * tạo thành tổ hợp J+K hay không.
         *
         * Nếu có combo: hủy Attack thường.
         * Nếu không có combo: xử lý J như cũ.
         */
        if (pendingAttackInputCoroutine != null)
        {
            StopCoroutine(
                pendingAttackInputCoroutine
            );
        }

        int comboVersionAtPress =
            playerComboSkill != null
                ? playerComboSkill.ComboConsumeVersion
                : 0;

        float inputWindow =
            playerComboSkill != null
                ? playerComboSkill.ComboInputWindow
                : 0f;

        pendingAttackInputCoroutine =
            StartCoroutine(
                ResolveAttackInputAfterComboWindow(
                    comboVersionAtPress,
                    inputWindow
                )
            );
    }

    private IEnumerator ResolveAttackInputAfterComboWindow(
        int comboVersionAtPress,
        float inputWindow
    )
    {
        float elapsedTime = 0f;

        while (elapsedTime < inputWindow)
        {
            if (playerComboSkill != null &&
                playerComboSkill.ComboConsumeVersion !=
                comboVersionAtPress)
            {
                pendingAttackInputCoroutine = null;
                yield break;
            }

            elapsedTime +=
                Time.unscaledDeltaTime;

            yield return null;
        }

        pendingAttackInputCoroutine = null;

        if (playerComboSkill != null &&
            playerComboSkill.ComboConsumeVersion !=
            comboVersionAtPress)
        {
            yield break;
        }

        /*
         * Trong thời gian chờ mà Player bị Hurt, Death,
         * Dash hoặc một Skill khác khóa điều khiển thì không đánh.
         */
        if (IsControlLocked ||
            isDashing)
        {
            yield break;
        }

        ResolveSingleAttackInput();
    }

    private void ResolveSingleAttackInput()
    {
        /*
         * Sau Double Jump, nhấn J để Attack Air.
         * Chỉ thực hiện khi kỹ năng đã hồi chiêu.
         */
        if (!isGrounded &&
            jumpCount == 2 &&
            !isSlamming)
        {
            if (Time.time < nextSlamTime)
            {
                float remainingCooldown =
                    nextSlamTime - Time.time;

                Debug.Log(
                    "Attack Air còn hồi chiêu: " +
                    remainingCooldown.ToString("F1") +
                    " giây"
                );

                return;
            }

            StartSlam();
            return;
        }

        // Đánh thường vẫn giữ cooldown riêng.
        if (isSlamming ||
            Time.time < nextAttackTime)
        {
            return;
        }

        StartNormalAttack();
    }

    private void StartNormalAttack()
    {
        nextAttackTime = Time.time + attackCooldown;

        /*
         * Bắt đầu một lượt đánh mới.
         * Xóa danh sách enemy đã trúng ở đòn trước,
         * giúp đòn thứ hai, thứ ba... tiếp tục gây damage.
         */
        if (playerAttackDamage != null)
        {
            playerAttackDamage.BeginAttack();
        }

        // Khóa chuyển động ngang trong thời gian vung đòn.
        BeginNormalAttackMovementLock();

        playerAudio.PlayAttack();

        animator.ResetTrigger(AttackHash);
        animator.SetTrigger(AttackHash);
    }

    private void BeginNormalAttackMovementLock()
    {
        SetControlLock(
            ControlLockReason.NormalAttack,
            true
        );

        StopHorizontalMovement();

        if (normalAttackLockCoroutine != null)
        {
            StopCoroutine(normalAttackLockCoroutine);
        }

        normalAttackLockCoroutine = StartCoroutine(
            NormalAttackMovementLockCoroutine()
        );
    }

    private IEnumerator NormalAttackMovementLockCoroutine()
    {
        if (normalAttackMovementLockTime > 0f)
        {
            yield return new WaitForSeconds(
                normalAttackMovementLockTime
            );
        }

        EndNormalAttackMovementLock();
    }

    private void EndNormalAttackMovementLock()
    {
        SetControlLock(
            ControlLockReason.NormalAttack,
            false
        );

        normalAttackLockCoroutine = null;
    }

    /// <summary>
    /// Có thể gắn thêm Animation Event này vào cuối animation Attack
    /// để mở khóa đúng frame. Không bắt buộc vì đã có timer dự phòng.
    /// </summary>
    public void AnimationEvent_EndNormalAttackMovementLock()
    {
        if (normalAttackLockCoroutine != null)
        {
            StopCoroutine(normalAttackLockCoroutine);
            normalAttackLockCoroutine = null;
        }

        EndNormalAttackMovementLock();
    }

    private void StartSlam()
    {
        isSlamming = true;

        // Chỉ xuyên qua Enemy trong lúc Attack Air.
        SetSlamEnemyCollisionIgnored(true);

        nextSlamTime = Time.time + slamCooldown;

        if (playerAttackDamage != null)
        {
            playerAttackDamage.BeginSlamAttack();
        }

        rb.gravityScale = slamGravityScale;

        float xVelocity = lockHorizontalWhileSlamming
            ? 0f
            : rb.linearVelocity.x;

        rb.linearVelocity = new Vector2(
            xVelocity,
            -slamSpeed
        );

        playerAudio.PlayDownwardAttack();

        animator.ResetTrigger(AttackHash);
        animator.ResetTrigger(JumpHash);
        animator.ResetTrigger(DoubleJumpHash);
        animator.SetBool(IsSlammingHash, true);
        animator.SetTrigger(SlamHash);
    }

    private void MoveWhileSlamming()
    {
        float xVelocity = lockHorizontalWhileSlamming
            ? 0f
            : horizontalInput * CurrentMoveSpeed;

        rb.linearVelocity = new Vector2(
            xVelocity,
            -slamSpeed
        );
    }

    private void StopSlam()
    {
        if (playerAttackDamage != null)
        {
            playerAttackDamage.DealSlamAOEDamage();
        }

        isSlamming = false;

        // Attack Air kết thúc, bỏ yêu cầu xuyên Enemy của Slam.
        SetSlamEnemyCollisionIgnored(false);

        rb.gravityScale = normalGravityScale;

        rb.linearVelocity = new Vector2(
            rb.linearVelocity.x,
            0f
        );

        animator.SetBool(IsSlammingHash, false);
    }

    // ==================== LƯỚT ====================

    private void HandleDash()
    {
        if (isDashing)
        {
            if (Time.time >= dashEndTime)
            {
                StopDash();
            }

            return;
        }

        if (!Input.GetKeyDown(dashKey))
        {
            return;
        }

        if (Time.time < nextDashTime)
        {
            return;
        }

        if (isSlamming)
        {
            return;
        }

        // Dash tốn mana.
        if (playerMana != null &&
            !playerMana.TryUseMana(dashManaCost))
        {
            return;
        }

        StartDash();
    }

    private void StartDash()
    {
        isDashing = true;

        // Mặc định lướt theo hướng Player đang nhìn.
        dashDirection = spriteRenderer.flipX ? -1f : 1f;

        // Nếu đang giữ phím di chuyển thì lướt theo hướng phím đó.
        if (horizontalInput != 0f)
        {
            dashDirection = Mathf.Sign(horizontalInput);
        }

        // Cập nhật ngay hướng Player và AttackPoint khi bắt đầu Dash.
        SetFacingDirection(dashDirection > 0f);

        dashEndTime = Time.time + dashDuration;
        nextDashTime = Time.time + dashCooldown;

        rb.gravityScale = 0f;
        rb.linearVelocity = new Vector2(
            dashDirection * dashSpeed,
            0f
        );

        playerAudio.PlayDash();

        animator.ResetTrigger(AttackHash);
        animator.ResetTrigger(JumpHash);
        animator.ResetTrigger(DoubleJumpHash);
        animator.ResetTrigger(SlamHash);
        animator.SetBool(IsDashingHash, true);
        animator.SetTrigger(DashHash);
    }

    private void MoveWhileDashing()
    {
        rb.linearVelocity = new Vector2(
            dashDirection * dashSpeed,
            0f
        );
    }

    private void StopDash()
    {
        isDashing = false;
        rb.gravityScale = normalGravityScale;

        rb.linearVelocity = new Vector2(
            dashDirection * CurrentMoveSpeed,
            rb.linearVelocity.y
        );

        animator.SetBool(IsDashingHash, false);
    }

    // ==================== KHÓA ĐIỀU KHIỂN CÔNG KHAI ====================

    /// <summary>
    /// Skill K chỉ được bắt đầu khi Player không bị khóa,
    /// không Dash và không Attack Air.
    /// </summary>
    public bool CanStartSkillAction()
    {
        return enabled &&
               gameObject.activeInHierarchy &&
               !IsControlLocked &&
               !isDashing &&
               !isSlamming;
    }

    /// <summary>
    /// PlayerSkill gọi khi bắt đầu/kết thúc thời gian niệm Skill K.
    /// </summary>
    public void SetSkillKMovementLocked(bool locked)
    {
        SetControlLock(
            ControlLockReason.SkillK,
            locked
        );

        if (locked)
        {
            horizontalInput = 0f;
            StopHorizontalMovement();
        }
    }

    /// <summary>
    /// PlayerComboSkill gọi trong toàn bộ quá trình Skill J+K.
    /// </summary>
    public void SetComboSkillMovementLocked(bool locked)
    {
        SetControlLock(
            ControlLockReason.ComboSkill,
            locked
        );

        if (locked)
        {
            horizontalInput = 0f;
            StopHorizontalMovement();
        }
    }

    /// <summary>
    /// PlayerDashComboSkillKL gọi trong toàn bộ thời gian Skill K+L.
    /// Khóa input của PlayerMovement nhưng KHÔNG ghi đè vận tốc,
    /// vì chính Skill K+L sẽ điều khiển Rigidbody.
    /// </summary>
    public void SetDashSkillKLMovementLocked(bool locked)
    {
        SetControlLock(
            ControlLockReason.DashSkillKL,
            locked
        );

        if (locked)
        {
            horizontalInput = 0f;
        }
    }

    /// <summary>
    /// Skill K+L dùng hàm này nếu muốn xuyên qua Enemy trong lúc lướt.
    /// Không ảnh hưởng va chạm Ground/Wall.
    /// </summary>
    public void SetDashSkillKLEnemyCollisionIgnored(bool ignore)
    {
        dashSkillKLIgnoringEnemyCollision = ignore;
        RefreshEnemyCollisionIgnored();
    }

    /// <summary>
    /// Skill J+K dùng hàm này để tránh Player bị physics đẩy/hất
    /// khi xuất hiện đúng vị trí đang chồng lên Enemy.
    ///
    /// Mỗi Skill có cờ riêng nên J+K không làm hỏng trạng thái
    /// xuyên Enemy của K+L hoặc Attack Air.
    /// </summary>
    public void SetComboSkillEnemyCollisionIgnored(bool ignore)
    {
        comboSkillIgnoringEnemyCollision = ignore;
        RefreshEnemyCollisionIgnored();
    }

    /// <summary>
    /// PlayerHealth gọi trong Hurt/Death.
    /// Health lock có ưu tiên riêng để không xóa knockback.
    /// </summary>
    public void SetHealthMovementLocked(bool locked)
    {
        if (locked)
        {
            CancelSpecialMovementForHealthLock();
            horizontalInput = 0f;
        }

        SetControlLock(
            ControlLockReason.Health,
            locked
        );
    }

    /// <summary>
    /// Xóa toàn bộ khóa điều khiển khi Retry/Respawn.
    /// Không thay đổi các chỉ số Food, cooldown hoặc mana.
    /// </summary>
    public void ResetAllControlLocks()
    {
        if (pendingAttackInputCoroutine != null)
        {
            StopCoroutine(
                pendingAttackInputCoroutine
            );

            pendingAttackInputCoroutine = null;
        }

        if (normalAttackLockCoroutine != null)
        {
            StopCoroutine(normalAttackLockCoroutine);
            normalAttackLockCoroutine = null;
        }

        controlLocks = ControlLockReason.None;
        horizontalInput = 0f;

        isDashing = false;
        isSlamming = false;

        ResetEnemyCollisionIgnoreRequests();

        if (animator != null)
        {
            animator.SetBool(IsDashingHash, false);
            animator.SetBool(IsSlammingHash, false);
        }

        if (rb != null)
        {
            rb.gravityScale = normalGravityScale;

            if (rb.simulated)
            {
                rb.linearVelocity = Vector2.zero;
            }
        }
    }

    private void SetControlLock(
        ControlLockReason reason,
        bool locked
    )
    {
        if (locked)
        {
            controlLocks |= reason;
        }
        else
        {
            controlLocks &= ~reason;
        }
    }

    private bool HasControlLock(
        ControlLockReason reason
    )
    {
        return (controlLocks & reason) != 0;
    }

    private bool HasAnyControlLock(
        ControlLockReason reasons
    )
    {
        return (controlLocks & reasons) != 0;
    }

    /// <summary>
    /// Khi Player bị Hurt/Death trong lúc Dash hoặc Slam,
    /// dừng trạng thái đặc biệt nhưng không gây AOE Slam ngoài ý muốn.
    /// </summary>
    private void CancelSpecialMovementForHealthLock()
    {
        if (isDashing)
        {
            isDashing = false;
            animator.SetBool(IsDashingHash, false);
        }

        if (isSlamming)
        {
            isSlamming = false;
            SetSlamEnemyCollisionIgnored(false);
            animator.SetBool(IsSlammingHash, false);
            animator.ResetTrigger(SlamHash);
        }

        if (rb != null)
        {
            rb.gravityScale = normalGravityScale;
        }
    }

    // ==================== ANIMATION VÀ ÂM THANH ====================

    private void UpdateAnimation()
    {
        animator.SetFloat(
            SpeedHash,
            Mathf.Abs(horizontalInput)
        );

        animator.SetBool(IsGroundedHash, isGrounded);
        animator.SetBool(IsSlammingHash, isSlamming);
        animator.SetBool(IsDashingHash, isDashing);
    }

    // Giữ nguyên tên hàm này vì Animation Event đang gọi nó.
    public void AnimationEvent_Footstep()
    {
        bool isActuallyRunning =
            !IsControlLocked &&
            isGrounded &&
            Mathf.Abs(horizontalInput) > 0.1f &&
            Mathf.Abs(rb.linearVelocity.x) > 0.1f &&
            !isDashing &&
            !isSlamming;

        if (isActuallyRunning)
        {
            playerAudio.PlayFootstep();
        }
    }

    // ==================== BUFF TỐC ĐỘ TỪ FOOD ====================

    /// <summary>
    /// Đặt hệ số tốc độ từ Food.
    /// 1f = tốc độ gốc, 1.02f = tăng 2%, 1.10f = tăng 10%.
    /// PlayerFoodBuffs sẽ gọi hàm này khi Player mua Cherry.
    /// </summary>
    public void SetFoodMoveSpeedMultiplier(float multiplier)
    {
        foodMoveSpeedMultiplier = Mathf.Max(
            0f,
            multiplier
        );
    }

    /// <summary>
    /// Xóa buff tốc độ Food khi chuyển sang Scene khác.
    /// </summary>
    public void ResetFoodMoveSpeedBuff()
    {
        foodMoveSpeedMultiplier = 1f;
    }

    // ==================== DỌN TRẠNG THÁI ====================

    private void OnDisable()
    {
        if (pendingAttackInputCoroutine != null)
        {
            StopCoroutine(
                pendingAttackInputCoroutine
            );

            pendingAttackInputCoroutine = null;
        }

        if (normalAttackLockCoroutine != null)
        {
            StopCoroutine(normalAttackLockCoroutine);
            normalAttackLockCoroutine = null;
        }

        controlLocks = ControlLockReason.None;

        if (rb != null)
        {
            rb.gravityScale = normalGravityScale;
        }

        // Bảo đảm không để Player xuyên Enemy vĩnh viễn.
        ResetEnemyCollisionIgnoreRequests();

        isDashing = false;
        isSlamming = false;
    }

    // Vẽ vùng kiểm tra mặt đất khi chọn Player trong Scene.
    private void OnDrawGizmosSelected()
    {
        BoxCollider2D playerCollider =
            GetComponent<BoxCollider2D>();

        if (playerCollider == null)
        {
            return;
        }

        Bounds bounds = playerCollider.bounds;

        Vector3 checkPosition = new Vector3(
            bounds.center.x,
            bounds.min.y - groundCheckHeight * 0.5f,
            0f
        );

        Vector3 checkSize = new Vector3(
            bounds.size.x * groundCheckWidth,
            groundCheckHeight,
            0f
        );

        Gizmos.DrawWireCube(
            checkPosition,
            checkSize
        );
    }

    // ==================== VA CHẠM VỚI ENEMY ====================

    private void SetSlamEnemyCollisionIgnored(bool ignore)
    {
        slamIgnoringEnemyCollision = ignore;
        RefreshEnemyCollisionIgnored();
    }

    /// <summary>
    /// Tính trạng thái xuyên Enemy cuối cùng từ tất cả hệ thống.
    /// Chỉ khi KHÔNG còn hệ thống nào yêu cầu ignore thì collision
    /// Player/Enemy mới được bật lại.
    /// </summary>
    private void RefreshEnemyCollisionIgnored()
    {
        bool shouldIgnore =
            slamIgnoringEnemyCollision ||
            dashSkillKLIgnoringEnemyCollision ||
            comboSkillIgnoringEnemyCollision;

        ApplyEnemyCollisionIgnored(shouldIgnore);
    }

    private void ResetEnemyCollisionIgnoreRequests()
    {
        slamIgnoringEnemyCollision = false;
        dashSkillKLIgnoringEnemyCollision = false;
        comboSkillIgnoringEnemyCollision = false;

        ApplyEnemyCollisionIgnored(false);
    }

    private void ApplyEnemyCollisionIgnored(bool ignore)
    {
        if (playerLayerIndex < 0 || enemyLayerIndex < 0)
        {
            return;
        }

        if (ignoringEnemyCollision == ignore)
        {
            return;
        }

        Physics2D.IgnoreLayerCollision(
            playerLayerIndex,
            enemyLayerIndex,
            ignore
        );

        ignoringEnemyCollision = ignore;
    }
}