using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Quản lý máu, Hurt và Death của Player.
///
/// Trap cũ sử dụng:
///     playerHealth.TakeDamage(damage);
///
/// Enemy sử dụng:
///     playerHealth.TakeDamage(damage, enemyPosition);
/// </summary>
public class PlayerHealth : MonoBehaviour
{
    [Header("===== MÁU PLAYER =====")]

    [Tooltip("Máu tối đa của Player.")]
    [SerializeField] private int maxHealth = 100;

    [Tooltip("Máu hiện tại của Player.")]
    [SerializeField] private int currentHealth;

    [Header("===== HP UI =====")]

    [Tooltip("Thanh Slider hiển thị HP. Có thể để trống nếu chưa dùng Slider.")]
    [SerializeField] private Slider healthSlider;

    [Tooltip("Image dùng kiểu Filled để hiển thị HP. Có thể để trống nếu dùng Slider.")]
    [SerializeField] private Image healthFillImage;

    [Header("===== COMPONENTS =====")]

    [SerializeField] private Animator animator;
    [SerializeField] private Rigidbody2D rb;
    [SerializeField] private PlayerAudio playerAudio;

    [Tooltip(
        "Tự tìm PlayerFoodEffects để áp dụng Apple và Chicken Leg."
    )]
    [SerializeField] private PlayerFoodEffects playerFoodEffects;

    [Tooltip("Script điều khiển Player. Kéo script Player của bạn vào đây.")]
    [SerializeField] private MonoBehaviour playerMovementScript;

    [Header("===== HURT =====")]

    [Tooltip("Thời gian Player không thể nhận thêm sát thương sau khi bị đánh.")]
    [SerializeField] private float invincibleTime = 0.6f;

    [Tooltip("Thời gian Player bị khóa điều khiển khi Hurt.")]
    [SerializeField] private float hurtLockTime = 0.35f;

    [Tooltip("Có đẩy Player khi bị Enemy đánh hay không.")]
    [SerializeField] private bool useKnockback = true;

    [Tooltip("Lực đẩy Player theo chiều ngang.")]
    [SerializeField] private float knockbackForceX = 4f;

    [Tooltip("Lực đẩy Player lên trên.")]
    [SerializeField] private float knockbackForceY = 2f;

    [Header("===== DEATH =====")]

    [Tooltip("Thời gian chờ trước khi xử lý Player sau animation Death.")]
    [SerializeField] private float deathDelay = 1f;

    [Tooltip("Xóa Player sau khi Death.")]
    [SerializeField] private bool pauseGameAfterDeath = true;

    [Tooltip("Tắt Collider khi Player chết.")]
    [SerializeField] private bool disableColliderOnDeath = false;

    [Header("===== ANIMATOR PARAMETERS =====")]

    [SerializeField] private string hurtTriggerName = "Hurt";
    [SerializeField] private string deathTriggerName = "Death";

    private bool isHurt;
    private bool isInvincible;
    private bool isDead;

    // Max HP gốc dùng để tính buff Apple trong Scene.
    private int baseMaxHealth;

    private Coroutine hurtCoroutine;
    private Coroutine deathCoroutine;

    public int CurrentHealth => currentHealth;
    public int MaxHealth => maxHealth;
    public int BaseMaxHealth => baseMaxHealth;
    public bool IsFullHealth => currentHealth >= maxHealth;
    public bool IsHurt => isHurt;
    public bool IsDead => isDead;
    public bool IsInvincible => isInvincible;

    private void Reset()
    {
        animator = GetComponent<Animator>();
        rb = GetComponent<Rigidbody2D>();
    }

    private void Awake()
    {
        GetComponents();

        maxHealth = Mathf.Max(1, maxHealth);
        baseMaxHealth = maxHealth;
        currentHealth = maxHealth;

        UpdateHealthUI();
    }

    private void Start()
    {
        // Đảm bảo game không còn bị pause khi Scene được mở lại.
        if (Time.timeScale == 0f)
        {
            Time.timeScale = 1f;
        }

        UpdateHealthUI();
    }

    private void GetComponents()
    {
        if (animator == null)
        {
            animator = GetComponent<Animator>();
        }

        if (rb == null)
        {
            rb = GetComponent<Rigidbody2D>();
        }

        if (playerAudio == null)
        {
            playerAudio = GetComponent<PlayerAudio>();
        }

        if (playerFoodEffects == null)
        {
            playerFoodEffects =
                GetComponent<PlayerFoodEffects>();
        }
    }

    // =========================================================
    // TRAP CŨ GỌI HÀM NÀY
    // =========================================================

    /// <summary>
    /// Nhận sát thương không có knockback theo vị trí.
    /// Dùng cho gai, răng cưa, mũi tên và các trap cũ.
    /// </summary>
    public void TakeDamage(int damage)
    {
        TakeDamageInternal(
            damage,
            Vector3.zero,
            false
        );
    }

    // =========================================================
    // ENEMY GỌI HÀM NÀY
    // =========================================================

    /// <summary>
    /// Nhận sát thương từ Enemy và đẩy Player ra xa Enemy.
    /// </summary>
    public void TakeDamage(int damage, Vector3 damageSourcePosition)
    {
        TakeDamageInternal(
            damage,
            damageSourcePosition,
            true
        );
    }

    // =========================================================
    // HÀM XỬ LÝ SÁT THƯƠNG CHUNG
    // =========================================================

    private void TakeDamageInternal(
        int damage,
        Vector3 damageSourcePosition,
        bool applyKnockback)
    {
        if (damage <= 0)
        {
            return;
        }

        if (isDead || isInvincible)
        {
            return;
        }

        /*
         * Chicken Leg giảm damage tại đây.
         * Nếu Player chưa có PlayerFoodEffects thì damage giữ nguyên.
         */
        if (playerFoodEffects != null)
        {
            damage =
                playerFoodEffects.CalculateIncomingDamage(
                    damage
                );
        }

        if (damage <= 0)
        {
            return;
        }

        currentHealth -= damage;
        currentHealth = Mathf.Clamp(currentHealth, 0, maxHealth);

        UpdateHealthUI();

        if (currentHealth <= 0)
        {
            Die();
            return;
        }

        /*
         * Chỉ phát Hurt khi đòn đánh thực sự trừ máu
         * và Player chưa chết.
         */
        if (playerAudio != null)
        {
            playerAudio.PlayHurt();
        }

        if (hurtCoroutine != null)
        {
            StopCoroutine(hurtCoroutine);
        }

        hurtCoroutine = StartCoroutine(
            HurtCoroutine(
                damageSourcePosition,
                applyKnockback
            )
        );
    }

    // =========================================================
    // HURT
    // =========================================================

    private IEnumerator HurtCoroutine(
        Vector3 damageSourcePosition,
        bool applyKnockback)
    {
        isHurt = true;
        isInvincible = true;

        StopPlayerMovement();

        if (animator != null)
        {
            animator.ResetTrigger(deathTriggerName);
            animator.SetTrigger(hurtTriggerName);
        }

        if (applyKnockback && useKnockback)
        {
            ApplyKnockback(damageSourcePosition);
        }

        yield return new WaitForSeconds(hurtLockTime);

        isHurt = false;

        /*
         * Xóa vận tốc ngang còn sót lại từ Knockback trước khi
         * bật lại PlayerMovement. Nếu không, FlipPlayer() có thể
         * đọc vận tốc Knockback và lật Player sai hướng sau Hurt.
         */
        if (rb != null)
        {
            rb.linearVelocity = new Vector2(
                0f,
                rb.linearVelocity.y
            );
        }

        EnablePlayerMovement();

        float remainingInvincibleTime =
            invincibleTime - hurtLockTime;

        if (remainingInvincibleTime > 0f)
        {
            yield return new WaitForSeconds(
                remainingInvincibleTime
            );
        }

        isInvincible = false;
        hurtCoroutine = null;
    }

    private void ApplyKnockback(Vector3 damageSourcePosition)
    {
        if (rb == null)
        {
            return;
        }

        float direction;

        if (transform.position.x >= damageSourcePosition.x)
        {
            direction = 1f;
        }
        else
        {
            direction = -1f;
        }

        rb.linearVelocity = Vector2.zero;

        rb.linearVelocity = new Vector2(
            direction * knockbackForceX,
            knockbackForceY
        );
    }

    private void StopPlayerMovement()
    {
        if (playerMovementScript != null)
        {
            playerMovementScript.enabled = false;
        }

        if (rb != null)
        {
            rb.linearVelocity = new Vector2(
                0f,
                rb.linearVelocity.y
            );
        }
    }

    private void EnablePlayerMovement()
    {
        if (isDead)
        {
            return;
        }

        if (playerMovementScript != null)
        {
            playerMovementScript.enabled = true;
        }
    }

    // =========================================================
    // DEATH
    // =========================================================

    private void Die()
    {
        if (isDead)
        {
            return;
        }

        isDead = true;
        isHurt = false;
        isInvincible = true;

        if (playerAudio != null)
        {
            playerAudio.PlayDeath();
        }

        if (hurtCoroutine != null)
        {
            StopCoroutine(hurtCoroutine);
            hurtCoroutine = null;
        }

        StopPlayerMovement();

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;

            // Giữ Player không bị xoay khi chết.
            rb.constraints |= RigidbodyConstraints2D.FreezeRotation;
        }

        if (disableColliderOnDeath)
        {
            Collider2D[] colliders =
                GetComponentsInChildren<Collider2D>();

            foreach (Collider2D playerCollider in colliders)
            {
                playerCollider.enabled = false;
            }
        }

        if (animator != null)
        {
            animator.ResetTrigger(hurtTriggerName);
            animator.SetTrigger(deathTriggerName);
        }

        if (deathCoroutine != null)
        {
            StopCoroutine(deathCoroutine);
        }

        deathCoroutine = StartCoroutine(
            DeathCoroutine()
        );
    }

    private IEnumerator DeathCoroutine()
    {
        yield return new WaitForSecondsRealtime(deathDelay);
        FinishDeath();
    }

    /// <summary>
    /// Có thể gọi hàm này bằng Animation Event
    /// tại frame cuối animation Death.
    /// </summary>
    public void AnimationEvent_FinishDeath()
    {
        if (!isDead)
        {
            return;
        }

        if (deathCoroutine != null)
        {
            StopCoroutine(deathCoroutine);
            deathCoroutine = null;
        }

        FinishDeath();
    }

    private void FinishDeath()
    {
        // Không được Destroy Player vì Retry cần Player để hồi sinh.

        if (UIManager.Instance != null)
        {
            UIManager.Instance.ShowDefeat();
        }
        else
        {
            Debug.LogWarning("Không tìm thấy UIManager.Instance.");
        }

        if (pauseGameAfterDeath)
        {
            Time.timeScale = 0f;
        }
    }

    // =========================================================
    // HP UI
    // =========================================================

    private void UpdateHealthUI()
    {
        if (healthSlider != null)
        {
            healthSlider.maxValue = maxHealth;
            healthSlider.value = currentHealth;
        }

        if (healthFillImage != null)
        {
            healthFillImage.fillAmount =
                (float)currentHealth / maxHealth;
        }
    }

    // =========================================================
    // HỒI MÁU
    // =========================================================

    /// <summary>
    /// Hồi máu cho Player và trả về lượng HP thực tế đã hồi.
    /// Trả về 0 nếu Player đã chết, đầy máu hoặc healAmount không hợp lệ.
    ///
    /// Các script cũ vẫn có thể gọi:
    ///     playerHealth.Heal(20);
    ///
    /// Shop có thể nhận kết quả:
    ///     int actualHeal = playerHealth.Heal(20);
    /// </summary>
    public int Heal(int healAmount)
    {
        if (healAmount <= 0 || isDead)
        {
            return 0;
        }

        int healthBeforeHeal = currentHealth;

        currentHealth = Mathf.Clamp(
            currentHealth + healAmount,
            0,
            maxHealth
        );

        int actualHealAmount =
            currentHealth - healthBeforeHeal;

        if (actualHealAmount <= 0)
        {
            return 0;
        }

        UpdateHealthUI();

        Debug.Log(
            $"Player hồi {actualHealAmount} HP. " +
            $"Máu hiện tại: {currentHealth}/{maxHealth}"
        );

        return actualHealAmount;
    }

    // =========================================================
    // MAX HP BUFF TỪ APPLE
    // =========================================================

    /// <summary>
    /// Đặt hệ số Max HP dựa trên Max HP gốc.
    ///
    /// 1f    = Max HP gốc.
    /// 1.05f = tăng 5%.
    /// 1.25f = tăng 25%.
    ///
    /// Việc tăng Max HP không tự hồi phần HP được tăng thêm.
    /// PlayerFoodEffects sẽ gọi Heal riêng sau đó.
    /// </summary>
    public void SetFoodMaxHealthMultiplier(float multiplier)
    {
        multiplier = Mathf.Max(0.01f, multiplier);

        maxHealth =
            Mathf.Max(
                1,
                Mathf.RoundToInt(
                    baseMaxHealth * multiplier
                )
            );

        currentHealth =
            Mathf.Clamp(
                currentHealth,
                0,
                maxHealth
            );

        UpdateHealthUI();
    }

    /// <summary>
    /// Xóa Max HP buff của Apple khi chuyển Scene.
    /// </summary>
    public void ResetFoodMaxHealthBuff()
    {
        maxHealth =
            Mathf.Max(1, baseMaxHealth);

        currentHealth =
            Mathf.Clamp(
                currentHealth,
                0,
                maxHealth
            );

        UpdateHealthUI();
    }

    // =========================================================
    // ĐẶT LẠI MÁU
    // =========================================================

    public void ResetHealth()
    {
        if (hurtCoroutine != null)
        {
            StopCoroutine(hurtCoroutine);
            hurtCoroutine = null;
        }

        if (deathCoroutine != null)
        {
            StopCoroutine(deathCoroutine);
            deathCoroutine = null;
        }

        isDead = false;
        isHurt = false;
        isInvincible = false;

        currentHealth = maxHealth;

        Time.timeScale = 1f;

        EnablePlayerMovement();
        UpdateHealthUI();
    }

    // =========================================================
    // HÀM DÀNH CHO CÁC SCRIPT KHÁC
    // =========================================================
    public void RespawnAtCheckpoint()
    {
        StopAllCoroutines();

        hurtCoroutine = null;
        deathCoroutine = null;

        isDead = false;
        isHurt = false;
        isInvincible = false;

        currentHealth = maxHealth;

        Time.timeScale = 1f;

        if (animator != null)
        {
            animator.Rebind();
            animator.Update(0f);
        }

        if (rb == null)
        {
            rb = GetComponent<Rigidbody2D>();
        }

        if (rb != null)
        {
            rb.simulated = true;
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
        }

        Collider2D[] colliders =
            GetComponentsInChildren<Collider2D>(true);

        foreach (Collider2D playerCollider in colliders)
        {
            playerCollider.enabled = true;
        }

        EnablePlayerMovement();
        UpdateHealthUI();

        gameObject.SetActive(true);
    }

    public int GetCurrentHealth()
    {
        return currentHealth;
    }

    public int GetMaxHealth()
    {
        return maxHealth;
    }

    public bool GetIsDead()
    {
        return isDead;
    }
}