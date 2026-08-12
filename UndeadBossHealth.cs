using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HP riêng cho Undead Boss.
///
/// Phase 1 = HP x1.
/// Phase 2 = HP x2.
/// Phase 3 = HP x3.
///
/// Khi P1/P2 hết máu:
/// - Không chết thật.
/// - Chạy animation chuyển Phase.
/// - Nạp một thanh HP mới.
///
/// Chỉ chết thật khi Phase 3 hết HP.
/// </summary>
public class UndeadBossHealth : MonoBehaviour
{
    [Header("===== BASE HP =====")]
    [SerializeField] private int baseMaxHealth = 300;

    [Header("===== PHASE HP =====")]
    [SerializeField] private float phase1HealthMultiplier = 1f;
    [SerializeField] private float phase2HealthMultiplier = 2f;
    [SerializeField] private float phase3HealthMultiplier = 3f;

    [Header("===== PHASE TRANSITION =====")]

    [Tooltip(
        "Thời gian animation Death đảo ngược dùng để chuyển Phase. " +
        "Đặt gần bằng độ dài clip Undead_PhaseRevive."
    )]
    [SerializeField] private float phaseTransitionTime = 1f;

    [Header("===== HEALTH UI =====")]
    [SerializeField] private Slider healthSlider;
    [SerializeField] private Image healthFillImage;

    private UndeadBossController controller;

    private int currentHealth;
    private int maxHealth;

    private int currentPhase = 1;

    private bool isDead;
    private bool isChangingPhase;

    public int CurrentHealth => currentHealth;
    public int MaxHealth => maxHealth;
    public int CurrentPhase => currentPhase;
    public bool IsDead => isDead;
    public bool IsChangingPhase => isChangingPhase;

    private void Awake()
    {
        controller =
            GetComponent<UndeadBossController>();

        baseMaxHealth =
            Mathf.Max(
                1,
                baseMaxHealth
            );

        SetPhaseHealth(1);
    }

    private void Start()
    {
        if (controller != null)
        {
            controller.OnPhaseChanged(1);
        }
    }

    // =========================================================
    // DAMAGE THƯỜNG
    // =========================================================

    public void TakeDamage(int damage)
    {
        TakeDamageInternal(damage);
    }

    public void TakeDamage(
        int damage,
        Vector3 sourcePosition)
    {
        TakeDamageInternal(damage);
    }

    // =========================================================
    // DAMAGE SKILL
    // =========================================================

    /*
     * Giữ hàm này để ReturningSkill và DarkBolt
     * không cần sửa lại.
     *
     * Phase 3 KHÔNG còn cơ chế né.
     */
    public void TakeSkillDamage(int damage)
    {
        TakeDamageInternal(damage);
    }

    public void TakeSkillDamage(
        int damage,
        Vector3 sourcePosition)
    {
        TakeDamageInternal(damage);
    }

    // =========================================================
    // DAMAGE CORE
    // =========================================================

    private void TakeDamageInternal(int damage)
    {
        if (damage <= 0)
            return;

        if (isDead ||
            isChangingPhase)
        {
            return;
        }

        currentHealth -= damage;

        currentHealth =
            Mathf.Clamp(
                currentHealth,
                0,
                maxHealth
            );

        UpdateUI();

        Debug.Log(
            $"[UNDEAD] Phase {currentPhase} " +
            $"HP: {currentHealth}/{maxHealth}"
        );

        if (currentHealth <= 0)
        {
            HandleZeroHealth();
        }
    }

    // =========================================================
    // HP = 0
    // =========================================================

    private void HandleZeroHealth()
    {
        if (currentPhase < 3)
        {
            StartCoroutine(
                ChangePhaseRoutine()
            );

            return;
        }

        FinalDeath();
    }

    private IEnumerator ChangePhaseRoutine()
    {
        isChangingPhase = true;

        /*
         * Controller sẽ:
         * - dừng AI
         * - dừng Skill
         * - xóa Clone
         * - chạy Undead_PhaseRevive
         */
        if (controller != null)
        {
            controller.OnPhaseTransitionStart();
        }

        yield return new WaitForSeconds(
            phaseTransitionTime
        );

        currentPhase++;

        SetPhaseHealth(
            currentPhase
        );

        isChangingPhase = false;

        if (controller != null)
        {
            controller.OnPhaseChanged(
                currentPhase
            );
        }
    }

    // =========================================================
    // PHASE HP
    // =========================================================

    private void SetPhaseHealth(int phase)
    {
        float multiplier;

        switch (phase)
        {
            case 1:
                multiplier =
                    phase1HealthMultiplier;
                break;

            case 2:
                multiplier =
                    phase2HealthMultiplier;
                break;

            default:
                multiplier =
                    phase3HealthMultiplier;
                break;
        }

        maxHealth =
            Mathf.Max(
                1,
                Mathf.RoundToInt(
                    baseMaxHealth *
                    multiplier
                )
            );

        currentHealth =
            maxHealth;

        UpdateUI();
    }

    // =========================================================
    // FINAL DEATH
    // =========================================================

    private void FinalDeath()
    {
        if (isDead)
            return;

        isDead = true;

        currentHealth = 0;

        UpdateUI();

        if (controller != null)
        {
            controller.FinalDeath();
        }
    }

    // =========================================================
    // UI
    // =========================================================

    private void UpdateUI()
    {
        if (healthSlider != null)
        {
            healthSlider.maxValue =
                maxHealth;

            healthSlider.value =
                currentHealth;
        }

        if (healthFillImage != null)
        {
            healthFillImage.fillAmount =
                maxHealth > 0
                    ? (float)currentHealth /
                      maxHealth
                    : 0f;
        }
    }
}