using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// UI thanh máu riêng của Undead Boss.
///
/// Gắn script này lên UndeadHPCanvas.
///
/// BossRoomTrigger sẽ truyền chính xác
/// UndeadBossHealth của Boss thật trong Scene
/// khi Player bước vào phòng.
/// </summary>
public class UndeadBossHealthUI : MonoBehaviour
{
    // =========================================================
    // BOSS
    // =========================================================

    [Header("===== BOSS =====")]

    [Tooltip(
        "Không cần gán thủ công. " +
        "BossRoomTrigger sẽ truyền Boss thật vào."
    )]
    [SerializeField]
    private UndeadBossHealth bossHealth;


    // =========================================================
    // UI
    // =========================================================

    [Header("===== UI =====")]

    [Tooltip("Object cha chứa toàn bộ UI Boss.")]
    [SerializeField]
    private GameObject bossUIRoot;

    [Tooltip(
        "Image phần máu. " +
        "Image Type phải là Filled."
    )]
    [SerializeField]
    private Image healthFill;

    [SerializeField]
    private TMP_Text bossNameText;

    [SerializeField]
    private TMP_Text phaseText;

    [SerializeField]
    private TMP_Text healthText;


    // =========================================================
    // SETTINGS
    // =========================================================

    [Header("===== SETTINGS =====")]

    [SerializeField]
    private string bossName =
        "UNDEAD EXECUTIONER";

    [SerializeField]
    private float healthBarSmoothSpeed = 4f;


    // =========================================================
    // PRIVATE
    // =========================================================

    private bool isShowing;

    private float displayedFill = 1f;

    private int lastPhase = -1;


    // =========================================================
    // START
    // =========================================================

    private void Start()
    {
        if (bossNameText != null)
        {
            bossNameText.text =
                bossName;
        }

        /*
         * Ban đầu ẩn UI Boss.
         *
         * Script nằm trên UndeadHPCanvas,
         * nhưng chỉ tắt BossUIRoot con,
         * không tắt chính Canvas.
         */
        if (bossUIRoot != null)
        {
            bossUIRoot.SetActive(false);
        }

        isShowing = false;
    }


    // =========================================================
    // UPDATE
    // =========================================================

    private void Update()
    {
        if (!isShowing)
        {
            return;
        }

        if (bossHealth == null)
        {
            return;
        }


        // =====================================================
        // BOSS CHẾT THẬT
        // =====================================================

        if (bossHealth.IsDead)
        {
            displayedFill = 0f;

            if (healthFill != null)
            {
                healthFill.fillAmount = 0f;
            }

            UpdateHealthText();

            HideBossUI();

            return;
        }


        // =====================================================
        // PHASE CHANGE
        // =====================================================

        if (lastPhase !=
            bossHealth.CurrentPhase)
        {
            lastPhase =
                bossHealth.CurrentPhase;

            /*
             * Sang Phase mới:
             * Boss được refill HP.
             *
             * Thanh máu cũng cập nhật ngay.
             */
            displayedFill =
                GetHealthPercent();

            if (healthFill != null)
            {
                healthFill.fillAmount =
                    displayedFill;
            }

            UpdatePhaseText();
        }


        // =====================================================
        // UPDATE HEALTH
        // =====================================================

        UpdateHealthBar();

        UpdateHealthText();
    }


    // =========================================================
    // SHOW BOSS UI
    // =========================================================

    /// <summary>
    /// BossRoomTrigger gọi hàm này và truyền
    /// chính xác Boss thật trong Scene vào.
    /// </summary>
    public void ShowBossUI(
        UndeadBossHealth realBossHealth)
    {
        if (realBossHealth == null)
        {
            Debug.LogError(
                "[UNDEAD UI] BossRoomTrigger truyền BossHealth = NULL!"
            );

            return;
        }

        if (bossUIRoot == null)
        {
            Debug.LogError(
                "[UNDEAD UI] Chưa gán Boss UI Root!"
            );

            return;
        }


        // =====================================================
        // NHẬN CHÍNH XÁC BOSS THẬT
        // =====================================================

        bossHealth =
            realBossHealth;


        // =====================================================
        // SHOW
        // =====================================================

        bossUIRoot.SetActive(true);

        isShowing = true;


        // =====================================================
        // INITIAL VALUE
        // =====================================================

        displayedFill =
            GetHealthPercent();

        lastPhase =
            bossHealth.CurrentPhase;


        UpdateAllImmediate();


        Debug.Log(
            $"[UNDEAD UI] SHOW Boss = {bossHealth.gameObject.name}, " +
            $"HP = {bossHealth.CurrentHealth}/" +
            $"{bossHealth.MaxHealth}, " +
            $"Phase = {bossHealth.CurrentPhase}, " +
            $"Fill = {displayedFill}"
        );
    }


    // =========================================================
    // HIDE
    // =========================================================

    public void HideBossUI()
    {
        isShowing = false;

        if (bossUIRoot != null)
        {
            bossUIRoot.SetActive(false);
        }
    }


    // =========================================================
    // HEALTH BAR
    // =========================================================

    private void UpdateHealthBar()
    {
        if (healthFill == null)
        {
            return;
        }

        float targetFill =
            GetHealthPercent();

        displayedFill =
            Mathf.MoveTowards(
                displayedFill,
                targetFill,
                healthBarSmoothSpeed *
                Time.deltaTime
            );

        healthFill.fillAmount =
            displayedFill;
    }


    private float GetHealthPercent()
    {
        if (bossHealth == null)
        {
            return 0f;
        }

        if (bossHealth.MaxHealth <= 0)
        {
            return 0f;
        }

        return Mathf.Clamp01(
            (float)bossHealth.CurrentHealth /
            bossHealth.MaxHealth
        );
    }


    // =========================================================
    // PHASE TEXT
    // =========================================================

    private void UpdatePhaseText()
    {
        if (phaseText == null ||
            bossHealth == null)
        {
            return;
        }

        phaseText.text =
            "PHASE " +
            bossHealth.CurrentPhase;
    }


    // =========================================================
    // HEALTH TEXT
    // =========================================================

    private void UpdateHealthText()
    {
        if (healthText == null ||
            bossHealth == null)
        {
            return;
        }

        healthText.text =
            bossHealth.CurrentHealth +
            " / " +
            bossHealth.MaxHealth;
    }


    // =========================================================
    // UPDATE IMMEDIATE
    // =========================================================

    private void UpdateAllImmediate()
    {
        if (bossHealth == null)
        {
            return;
        }

        displayedFill =
            GetHealthPercent();

        if (healthFill != null)
        {
            healthFill.fillAmount =
                displayedFill;
        }

        UpdatePhaseText();

        UpdateHealthText();

        if (bossNameText != null)
        {
            bossNameText.text =
                bossName;
        }
    }
}