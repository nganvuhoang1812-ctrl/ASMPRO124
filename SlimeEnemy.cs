using System.Collections;
using UnityEngine;

/// <summary>
/// Slime kế thừa toàn bộ chức năng từ EnemyBase.
///
/// Chức năng riêng:
/// - Slime lớn chết sẽ sinh ra các Slime con.
/// - Slime con có HP thấp hơn.
/// - Slime con không tiếp tục phân tách.
/// - Slime con được sinh tách rời, không xếp chồng.
/// - Slime con vẫn nhận damage từ Player và Skill.
/// </summary>
public class SlimeEnemy : EnemyBase
{
    // =========================================================
    // PHÂN TÁCH KHI CHẾT
    // =========================================================

    [Header("===== PHÂN TÁCH KHI CHẾT =====")]

    [Tooltip("Slime này có thể sinh Slime con khi chết.")]
    [SerializeField] private bool canSplitOnDeath = true;

    [Tooltip(
        "Prefab Slime dùng để sinh Slime con. " +
        "Phải kéo prefab từ cửa sổ Project."
    )]
    [SerializeField] private SlimeEnemy slimePrefab;

    [Tooltip("Số lượng Slime con được sinh ra.")]
    [SerializeField, Min(1)] private int childSlimeCount = 3;

    [Tooltip("Máu tối đa của mỗi Slime con.")]
    [SerializeField, Min(1)] private int childSlimeHealth = 15;

    // =========================================================
    // VỊ TRÍ SLIME CON
    // =========================================================

    [Header("===== VỊ TRÍ SLIME CON =====")]

    [Tooltip(
        "Khoảng trống cộng thêm giữa Collider của các Slime con."
    )]
    [SerializeField, Min(0.05f)] private float childExtraGap = 0.25f;

    [Tooltip(
        "Khoảng cách tối thiểu giữa tâm của hai Slime con."
    )]
    [SerializeField, Min(0.1f)] private float minimumChildSpacing = 1.2f;

    [Tooltip(
        "Độ cao cộng thêm để Slime con không mắc xuống nền."
    )]
    [SerializeField, Min(0f)] private float childGroundOffset = 0.03f;

    [Tooltip(
        "Nếu bật, Slime con được đặt cùng độ cao với Slime lớn. " +
        "Phù hợp với nền phẳng."
    )]
    [SerializeField] private bool useParentGroundHeight = true;

    [Tooltip("Khoảng cách Raycast tìm mặt đất nếu không dùng độ cao Slime lớn.")]
    [SerializeField, Min(0.5f)] private float groundCheckDistance = 5f;

    /*
     * enemyGroundLayer được kế thừa từ EnemyBase.
     * Không khai báo lại để tránh lỗi serialize trùng field.
     */

    // =========================================================
    // THỜI GIAN ỔN ĐỊNH
    // =========================================================

    [Header("===== THỜI GIAN ỔN ĐỊNH =====")]

    [Tooltip(
        "Thời gian Slime con đứng yên sau khi xuất hiện " +
        "trước khi bắt đầu AI."
    )]
    [SerializeField, Min(0f)] private float childActivationDelay = 0.35f;

    // =========================================================
    // BIẾN TRẠNG THÁI
    // =========================================================

    private bool childrenSpawned;

    private bool isChildSlime;
    private float childCanMoveTime;

    private bool needsChildReset;
    private int pendingChildHealth;
    private float pendingActivationDelay;

    // =========================================================
    // START
    // =========================================================

    protected override void Start()
    {
        /*
         * EnemyBase thiết lập:
         * - Vị trí tuần tra.
         * - Trạng thái Patrol.
         * - Player.
         * - Điểm trái/phải.
         */
        base.Start();

        /*
         * ConfigureAsChildSlime được gọi ngay sau Instantiate,
         * trước khi Start của Slime con chạy.
         *
         * Khôi phục lần nữa sau base.Start để bảo đảm
         * HP và trạng thái Slime con không bị ghi đè.
         */
        if (needsChildReset)
        {
            ResetChildSlimeState();
        }
    }

    // =========================================================
    // KHÓA SLIME CON TRONG THỜI GIAN VỪA SINH
    // =========================================================

    protected override void FixedUpdate()
    {
        if (isChildSlime &&
            Time.time < childCanMoveTime)
        {
            if (rb != null)
            {
                /*
                 * Khóa vận tốc ngang nhưng vẫn giữ vận tốc dọc
                 * để trọng lực tiếp tục hoạt động.
                 */
                rb.linearVelocity = new Vector2(
                    0f,
                    rb.linearVelocity.y
                );
            }

            return;
        }

        base.FixedUpdate();
    }

    // =========================================================
    // DEATH
    // =========================================================

    protected override IEnumerator DeathCoroutine()
    {
        // Chờ animation Death hoàn thành.
        yield return new WaitForSeconds(deathDestroyDelay);

        SpawnChildSlimes();

        Destroy(gameObject);
    }

    // =========================================================
    // SINH SLIME CON
    // =========================================================

    private void SpawnChildSlimes()
    {
        if (childrenSpawned)
        {
            return;
        }

        childrenSpawned = true;

        // Slime con hoặc Slime bị tắt phân tách sẽ không sinh thêm.
        if (!canSplitOnDeath)
        {
            return;
        }

        if (slimePrefab == null)
        {
            Debug.LogWarning(
                "SlimeEnemy: Chưa gán Slime Prefab.",
                gameObject
            );

            return;
        }

        float childWidth = GetChildColliderWidth();

        /*
         * Khoảng cách giữa tâm Slime:
         * chiều rộng Collider + khoảng trống.
         */
        float spacing = Mathf.Max(
            childWidth + childExtraGap,
            minimumChildSpacing
        );

        float centerIndex =
            (childSlimeCount - 1) * 0.5f;

        /*
         * Lưu độ cao nền tại nơi Slime lớn chết.
         * Cả ba Slime con sẽ dùng cùng độ cao này.
         */
        float sharedGroundY = GetSpawnGroundY();

        for (int i = 0; i < childSlimeCount; i++)
        {
            float horizontalOffset =
                (i - centerIndex) * spacing;

            Vector3 spawnPosition = new Vector3(
                transform.position.x + horizontalOffset,
                sharedGroundY,
                transform.position.z
            );

            SlimeEnemy childSlime = Instantiate(
                slimePrefab,
                spawnPosition,
                Quaternion.identity
            );

            childSlime.ConfigureAsChildSlime(
                childSlimeHealth,
                childActivationDelay
            );

            PlaceChildAtSpawnPosition(
                childSlime,
                spawnPosition
            );
        }
    }

    // =========================================================
    // TÍNH ĐỘ CAO SINH SLIME
    // =========================================================

    private float GetSpawnGroundY()
    {
        /*
         * Cách ổn định nhất với nền phẳng:
         * dùng đúng vị trí Y của Slime lớn khi chết.
         */
        if (useParentGroundHeight)
        {
            return transform.position.y;
        }

        Vector2 rayOrigin = new Vector2(
            transform.position.x,
            transform.position.y + 2f
        );

        RaycastHit2D[] hits = Physics2D.RaycastAll(
            rayOrigin,
            Vector2.down,
            groundCheckDistance,
            enemyGroundLayer
        );

        foreach (RaycastHit2D hit in hits)
        {
            if (hit.collider == null)
            {
                continue;
            }

            // Không lấy enemy làm Ground.
            EnemyBase enemy =
                hit.collider.GetComponentInParent<EnemyBase>();

            if (enemy != null)
            {
                continue;
            }

            // Không lấy Player làm Ground.
            if (hit.collider.CompareTag("Player"))
            {
                continue;
            }

            Collider2D currentCollider =
                GetComponent<Collider2D>();

            float halfHeight = currentCollider != null
                ? currentCollider.bounds.extents.y
                : 0f;

            return hit.point.y +
                   halfHeight +
                   childGroundOffset;
        }

        Debug.LogWarning(
            "SlimeEnemy: Không tìm thấy Ground, " +
            "sử dụng độ cao của Slime lớn.",
            gameObject
        );

        return transform.position.y;
    }

    // =========================================================
    // ĐẶT SLIME CON
    // =========================================================

    private void PlaceChildAtSpawnPosition(
        SlimeEnemy childSlime,
        Vector3 spawnPosition)
    {
        if (childSlime == null)
        {
            return;
        }

        childSlime.transform.position = spawnPosition;

        Physics2D.SyncTransforms();

        ResetChildVelocity(childSlime);
    }

    // =========================================================
    // TÍNH CHIỀU RỘNG COLLIDER
    // =========================================================

    private float GetChildColliderWidth()
    {
        /*
         * Ưu tiên Collider của Slime đang chạy trong Scene
         * vì bounds đã được tính chính xác.
         */
        Collider2D currentCollider =
            GetComponent<Collider2D>();

        if (currentCollider != null)
        {
            float currentWidth =
                currentCollider.bounds.size.x;

            if (currentWidth > 0.01f)
            {
                return currentWidth;
            }
        }

        if (slimePrefab != null)
        {
            Collider2D prefabCollider =
                slimePrefab.GetComponent<Collider2D>();

            if (prefabCollider is BoxCollider2D boxCollider)
            {
                float scaledWidth =
                    boxCollider.size.x *
                    Mathf.Abs(
                        slimePrefab.transform.localScale.x
                    );

                if (scaledWidth > 0.01f)
                {
                    return scaledWidth;
                }
            }

            if (prefabCollider != null &&
                prefabCollider.bounds.size.x > 0.01f)
            {
                return prefabCollider.bounds.size.x;
            }
        }

        return 1f;
    }

    // =========================================================
    // XÓA VẬN TỐC SLIME CON
    // =========================================================

    private void ResetChildVelocity(
        SlimeEnemy childSlime)
    {
        if (childSlime == null)
        {
            return;
        }

        Rigidbody2D childRb =
            childSlime.GetComponent<Rigidbody2D>();

        if (childRb == null)
        {
            return;
        }

        childRb.linearVelocity = Vector2.zero;
        childRb.angularVelocity = 0f;
    }

    // =========================================================
    // CẤU HÌNH SLIME CON
    // =========================================================

    public void ConfigureAsChildSlime(
        int newHealth,
        float activationDelay)
    {
        pendingChildHealth =
            Mathf.Max(1, newHealth);

        pendingActivationDelay =
            Mathf.Max(0f, activationDelay);

        needsChildReset = true;

        /*
         * Khôi phục ngay lập tức để Slime con có thể
         * nhận damage ngay sau khi được sinh.
         */
        ResetChildSlimeState();
    }

    // =========================================================
    // KHÔI PHỤC SLIME CON
    // =========================================================

    private void ResetChildSlimeState()
    {
        // -----------------------------------------------------
        // MÁU
        // -----------------------------------------------------

        maxHealth =
            Mathf.Max(1, pendingChildHealth);

        currentHealth = maxHealth;

        // -----------------------------------------------------
        // PHÂN TÁCH
        // -----------------------------------------------------

        canSplitOnDeath = false;
        childrenSpawned = false;

        // -----------------------------------------------------
        // TRẠNG THÁI
        // -----------------------------------------------------

        isChildSlime = true;

        childCanMoveTime =
            Time.time + pendingActivationDelay;

        currentState = EnemyState.Patrol;
        damageAlreadyDealt = false;

        // -----------------------------------------------------
        // SCRIPT VÀ OBJECT
        // -----------------------------------------------------

        gameObject.SetActive(true);
        enabled = true;

        // -----------------------------------------------------
        // LAYER ENEMY
        // -----------------------------------------------------

        int enemyLayer =
            LayerMask.NameToLayer("Enemy");

        if (enemyLayer >= 0)
        {
            SetLayerForAllChildren(
                transform,
                enemyLayer
            );
        }
        else
        {
            Debug.LogWarning(
                "SlimeEnemy: Chưa tạo Layer Enemy.",
                gameObject
            );
        }

        // -----------------------------------------------------
        // COLLIDER
        // -----------------------------------------------------

        Collider2D[] childColliders =
            GetComponentsInChildren<Collider2D>(true);

        foreach (Collider2D childCollider in childColliders)
        {
            childCollider.enabled = true;
        }

        // -----------------------------------------------------
        // RIGIDBODY
        // -----------------------------------------------------

        if (rb == null)
        {
            rb = GetComponent<Rigidbody2D>();
        }

        if (rb != null)
        {
            rb.simulated = true;
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.gravityScale = originalGravityScale;
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
        }

        // -----------------------------------------------------
        // SPRITE RENDERER
        // -----------------------------------------------------

        if (spriteRenderer == null)
        {
            spriteRenderer =
                GetComponent<SpriteRenderer>();
        }

        if (spriteRenderer != null)
        {
            spriteRenderer.enabled = true;
        }

        // -----------------------------------------------------
        // ANIMATOR
        // -----------------------------------------------------

        if (animator == null)
        {
            animator = GetComponent<Animator>();
        }

        if (animator != null)
        {
            animator.enabled = true;

            animator.ResetTrigger(
                attackParameter
            );

            animator.ResetTrigger(
                hurtParameter
            );

            animator.ResetTrigger(
                deathParameter
            );

            animator.SetBool(
                movingParameter,
                false
            );

            /*
             * Đưa Animator về Entry State.
             * Entry State nên dẫn đến Slime_Idle.
             */
            animator.Rebind();
            animator.Update(0f);
        }

        Physics2D.SyncTransforms();

        needsChildReset = false;
    }

    // =========================================================
    // ĐỔI LAYER CHO SLIME VÀ OBJECT CON
    // =========================================================

    private void SetLayerForAllChildren(
        Transform target,
        int layer)
    {
        if (target == null)
        {
            return;
        }

        target.gameObject.layer = layer;

        foreach (Transform child in target)
        {
            SetLayerForAllChildren(
                child,
                layer
            );
        }
    }
}