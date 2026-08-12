using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Quản lý hai loại hiệu ứng Food hoàn toàn riêng biệt.
///
/// FOOD RƠI TỪ ENEMY:
/// - Dùng hàm ApplyFood() hoặc ApplyEnemyDropFood().
/// - Apple: hồi 15 HP.
/// - AppleWorm: mất 5 HP/giây trong 5 giây.
/// - Cherry: hồi 25 HP.
/// - ChickenLeg: hồi 50 HP.
/// - Steak: hồi 75 HP.
/// - Wine: hồi 15 HP/giây trong 10 giây.
/// - Không nhận buff Shop.
///
/// FOOD MUA TỪ NPC SHOP:
/// - Bắt buộc dùng hàm ApplyShopFood().
/// - Apple: hồi 5 HP và tăng 5% Max HP, tối đa 5 stack.
/// - Cherry: hồi 15 HP và tăng 2% tốc độ, tối đa 5 stack.
/// - ChickenLeg: hồi 25 HP và giảm 25% damage trong 90 giây.
/// - Steak: hồi 40 HP và tăng 1% damage, cộng dồn vô hạn.
/// - Wine: hồi 55 HP và kích hoạt nội tại Wine.
/// </summary>
[RequireComponent(typeof(PlayerHealth))]
[RequireComponent(typeof(PlayerMovement))]
[RequireComponent(typeof(PlayerAttackDamage))]
public class PlayerFoodEffects : MonoBehaviour
{
    // =========================================================
    // FOOD RƠI TỪ ENEMY
    // =========================================================

    [Header("===== FOOD RƠI TỪ ENEMY =====")]

    [Tooltip("Apple rơi từ Enemy chỉ hồi HP, không tăng Max HP.")]
    [SerializeField, Min(0)]
    private int enemyAppleHealAmount = 15;

    [Tooltip("Cherry rơi từ Enemy chỉ hồi HP, không tăng tốc độ.")]
    [SerializeField, Min(0)]
    private int enemyCherryHealAmount = 25;

    [Tooltip("Chicken Leg rơi từ Enemy chỉ hồi HP, không giảm damage.")]
    [SerializeField, Min(0)]
    private int enemyChickenLegHealAmount = 50;

    [Tooltip("Steak rơi từ Enemy chỉ hồi HP, không tăng damage.")]
    [SerializeField, Min(0)]
    private int enemySteakHealAmount = 75;

    [Tooltip("Wine rơi từ Enemy hồi HP mỗi giây.")]
    [SerializeField, Min(0)]
    private int enemyWineHealPerSecond = 15;

    [Tooltip("Thời gian Wine rơi từ Enemy hồi máu.")]
    [SerializeField, Min(0.1f)]
    private float enemyWineDuration = 10f;

    // =========================================================
    // FOOD MUA TỪ SHOP - APPLE
    // =========================================================

    [Header("===== APPLE =====")]

    [Tooltip("Lượng HP Apple hồi ngay.")]
    [SerializeField, Min(0)]
    private int appleHealAmount = 5;

    [Tooltip("Phần trăm Max HP tăng cho mỗi Apple.")]
    [SerializeField, Range(0f, 1f)]
    private float appleMaxHealthBonusPerStack = 0.05f;

    [Tooltip("Số lần Apple được cộng dồn tối đa.")]
    [SerializeField, Min(1)]
    private int appleMaxStacks = 5;

    // =========================================================
    // FOOD MUA TỪ SHOP - CHERRY
    // =========================================================

    [Header("===== CHERRY =====")]

    [Tooltip("Lượng HP Cherry hồi ngay.")]
    [SerializeField, Min(0)]
    private int cherryHealAmount = 15;

    [Tooltip("Phần trăm tốc độ tăng cho mỗi Cherry.")]
    [SerializeField, Range(0f, 1f)]
    private float cherryMoveSpeedBonusPerStack = 0.02f;

    [Tooltip("Số lần Cherry được cộng dồn tối đa.")]
    [SerializeField, Min(1)]
    private int cherryMaxStacks = 5;

    // =========================================================
    // FOOD MUA TỪ SHOP - CHICKEN LEG
    // =========================================================

    [Header("===== CHICKEN LEG =====")]

    [Tooltip("Lượng HP Chicken Leg hồi ngay.")]
    [SerializeField, Min(0)]
    private int chickenLegHealAmount = 25;

    [Tooltip("Tỉ lệ giảm sát thương. 0.25 nghĩa là giảm 25%.")]
    [SerializeField, Range(0f, 0.95f)]
    private float chickenLegDamageReduction = 0.25f;

    [Tooltip("Thời gian giảm sát thương.")]
    [SerializeField, Min(0.1f)]
    private float chickenLegDuration = 90f;

    // =========================================================
    // FOOD MUA TỪ SHOP - STEAK
    // =========================================================

    [Header("===== STEAK =====")]

    [Tooltip("Lượng HP Steak hồi ngay.")]
    [SerializeField, Min(0)]
    private int steakHealAmount = 40;

    [Tooltip("Phần trăm damage tăng cho mỗi Steak.")]
    [SerializeField, Range(0f, 1f)]
    private float steakDamageBonusPerStack = 0.01f;

    // =========================================================
    // FOOD MUA TỪ SHOP - WINE
    // =========================================================

    [Header("===== WINE =====")]

    [Tooltip("Lượng HP Wine hồi ngay.")]
    [SerializeField, Min(0)]
    private int wineHealAmount = 55;

    [Tooltip(
        "Mỗi 1% HP đã mất chuyển thành bao nhiêu % damage. " +
        "0.5 nghĩa là 1% HP đã mất cho 0.5% damage."
    )]
    [SerializeField, Min(0f)]
    private float wineDamagePerMissingHealthPercent = 0.5f;

    [Tooltip("Mốc HP kích hoạt cứu nguy. 0.05 nghĩa là 5% HP.")]
    [SerializeField, Range(0.01f, 0.5f)]
    private float wineEmergencyHealthThreshold = 0.05f;

    [Tooltip("Lượng HP hồi mỗi giây theo Max HP. 0.02 nghĩa là 2%.")]
    [SerializeField, Range(0.001f, 1f)]
    private float wineHealPercentPerSecond = 0.02f;

    [Tooltip("Wine hồi đến mốc này rồi dừng. 0.5 nghĩa là 50% HP.")]
    [SerializeField, Range(0.01f, 1f)]
    private float wineEmergencyHealTarget = 0.5f;

    // =========================================================
    // WINE RƠI TỪ ENEMY
    // =========================================================

    private void StartEnemyWineEffect()
    {
        /*
         * Nhặt thêm Wine từ Enemy sẽ reset hiệu ứng hồi máu cũ.
         * Hiệu ứng này không kích hoạt nội tại Wine của Shop.
         */
        if (enemyWineCoroutine != null)
        {
            StopCoroutine(enemyWineCoroutine);
        }

        enemyWineCoroutine =
            StartCoroutine(
                EnemyWineCoroutine()
            );

        Debug.Log(
            $"Wine rơi từ Enemy: hồi {enemyWineHealPerSecond} HP/giây " +
            $"trong {enemyWineDuration:F0} giây, không nhận buff Shop."
        );
    }

    private IEnumerator EnemyWineCoroutine()
    {
        int totalTicks =
            Mathf.CeilToInt(
                enemyWineDuration
            );

        for (int i = 0;
             i < totalTicks;
             i++)
        {
            if (!CanApplyFood())
            {
                break;
            }

            playerHealth.Heal(
                enemyWineHealPerSecond
            );

            yield return new WaitForSeconds(1f);
        }

        enemyWineCoroutine = null;
    }

    // =========================================================
    // APPLE WORM RƠI TỪ ENEMY
    // =========================================================

    [Header("===== APPLE WORM CŨ =====")]

    [Tooltip("Damage mỗi giây.")]
    [SerializeField, Min(1)]
    private int appleWormDamagePerSecond = 5;

    [Tooltip("Thời gian bị độc.")]
    [SerializeField, Min(0.1f)]
    private float appleWormDuration = 5f;

    // =========================================================
    // COMPONENTS
    // =========================================================

    private PlayerHealth playerHealth;
    private PlayerMovement playerMovement;
    private PlayerAttackDamage playerAttackDamage;

    // =========================================================
    // TRẠNG THÁI BUFF TRONG SCENE
    // =========================================================

    private int appleStacks;
    private int cherryStacks;
    private int steakStacks;

    private float chickenLegTimeRemaining;

    private bool wineActive;
    private bool wineEmergencyChargeAvailable;
    private bool wineEmergencyHealing;
    private float wineHealAccumulator;
    private float currentWineDamageBonus;

    private Coroutine appleWormCoroutine;
    private Coroutine enemyWineCoroutine;

    // =========================================================
    // THÔNG TIN CHO UI VÀ SCRIPT KHÁC
    // =========================================================

    public int AppleStacks => appleStacks;
    public int CherryStacks => cherryStacks;
    public int SteakStacks => steakStacks;

    public int AppleMaxStacks => appleMaxStacks;
    public int CherryMaxStacks => cherryMaxStacks;

    public bool IsChickenLegActive =>
        chickenLegTimeRemaining > 0f;

    public float ChickenLegTimeRemaining =>
        Mathf.Max(0f, chickenLegTimeRemaining);

    public bool IsWineActive => wineActive;
    public bool IsWineEmergencyHealing => wineEmergencyHealing;
    public bool HasWineEmergencyCharge =>
        wineEmergencyChargeAvailable;

    public float CurrentWineDamageBonus =>
        currentWineDamageBonus;

    public float CurrentTotalDamageMultiplier =>
        playerAttackDamage != null
            ? playerAttackDamage.FoodDamageMultiplier
            : 1f;

    // =========================================================
    // LƯU / KHÔI PHỤC BUFF KHI RETRY
    // =========================================================

    /// <summary>
    /// Tạo bản lưu chỉ gồm các Buff mua từ Shop.
    /// Food rơi từ Enemy và AppleWorm không được lưu.
    /// </summary>
    public GameSession.FoodBuffState CreateSessionState()
    {
        return new GameSession.FoodBuffState
        {
            appleStacks = appleStacks,
            cherryStacks = cherryStacks,
            steakStacks = steakStacks,

            chickenLegTimeRemaining =
                Mathf.Max(0f, chickenLegTimeRemaining),

            wineActive = wineActive,
            wineEmergencyChargeAvailable =
                wineEmergencyChargeAvailable,
            wineEmergencyHealing =
                wineEmergencyHealing,
            wineHealAccumulator =
                Mathf.Max(0f, wineHealAccumulator)
        };
    }

    /// <summary>
    /// Khôi phục Buff đã mua sau khi Scene được tải lại bằng Retry.
    /// </summary>
    public void RestoreSessionState(
        GameSession.FoodBuffState state)
    {
        appleStacks =
            Mathf.Clamp(
                state.appleStacks,
                0,
                appleMaxStacks
            );

        cherryStacks =
            Mathf.Clamp(
                state.cherryStacks,
                0,
                cherryMaxStacks
            );

        steakStacks =
            Mathf.Max(0, state.steakStacks);

        chickenLegTimeRemaining =
            Mathf.Max(
                0f,
                state.chickenLegTimeRemaining
            );

        wineActive =
            state.wineActive;

        wineEmergencyChargeAvailable =
            state.wineEmergencyChargeAvailable;

        wineEmergencyHealing =
            state.wineEmergencyHealing;

        wineHealAccumulator =
            Mathf.Max(
                0f,
                state.wineHealAccumulator
            );

        currentWineDamageBonus = 0f;

        if (playerHealth != null)
        {
            float maxHealthMultiplier =
                1f +
                appleStacks *
                appleMaxHealthBonusPerStack;

            playerHealth.SetFoodMaxHealthMultiplier(
                maxHealthMultiplier
            );
        }

        if (playerMovement != null)
        {
            float moveSpeedMultiplier =
                1f +
                cherryStacks *
                cherryMoveSpeedBonusPerStack;

            playerMovement.SetFoodMoveSpeedMultiplier(
                moveSpeedMultiplier
            );
        }

        UpdateWineEffect();
        UpdateDamageMultiplier();

        Debug.Log(
            $"[FOOD][RETRY RESTORE] " +
            $"Apple={appleStacks}/{appleMaxStacks} | " +
            $"Cherry={cherryStacks}/{cherryMaxStacks} | " +
            $"Steak={steakStacks} | " +
            $"ChickenLeg={chickenLegTimeRemaining:F1}s | " +
            $"Wine={(wineActive ? "ON" : "OFF")}"
        );
    }

    // =========================================================
    // UNITY
    // =========================================================

    private void Awake()
    {
        playerHealth =
            GetComponent<PlayerHealth>();

        playerMovement =
            GetComponent<PlayerMovement>();

        playerAttackDamage =
            GetComponent<PlayerAttackDamage>();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded +=
            OnSceneLoaded;
    }

    private void Start()
    {
        /*
         * Bảo đảm các hệ số bắt đầu đúng,
         * kể cả khi Inspector từng lưu giá trị cũ.
         */
        ResetSceneBuffs();
    }

    private void Update()
    {
        UpdateChickenLegTimer();
        UpdateWineEffect();
        UpdateDamageMultiplier();
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -=
            OnSceneLoaded;

        if (appleWormCoroutine != null)
        {
            StopCoroutine(appleWormCoroutine);
            appleWormCoroutine = null;
        }

        if (enemyWineCoroutine != null)
        {
            StopCoroutine(enemyWineCoroutine);
            enemyWineCoroutine = null;
        }
    }

    private void OnSceneLoaded(
        Scene scene,
        LoadSceneMode loadSceneMode)
    {
        /*
         * Các buff được yêu cầu chỉ tồn tại trong Scene hiện tại.
         * Nếu Player dùng DontDestroyOnLoad, chúng vẫn được reset ở đây.
         */
        ResetSceneBuffs();
    }

    // =========================================================
    // FOOD RƠI TỪ ENEMY
    // =========================================================

    /// <summary>
    /// Hàm cũ được giữ nguyên để FoodPickup hiện tại không cần sửa.
    /// ApplyFood luôn được xem là Food rơi từ Enemy.
    /// </summary>
    public void ApplyFood(FoodType foodType)
    {
        ApplyEnemyDropFood(foodType);
    }

    /// <summary>
    /// Áp dụng Food rơi từ Enemy.
    /// Chỉ dùng các hiệu ứng hồi máu cũ, không nhận buff Shop.
    /// </summary>
    public void ApplyEnemyDropFood(FoodType foodType)
    {
        if (!CanApplyFood())
        {
            return;
        }

        switch (foodType)
        {
            case FoodType.Apple:
                HealEnemyDropFood(
                    enemyAppleHealAmount,
                    "Apple"
                );
                break;

            case FoodType.AppleWorm:
                StartAppleWormEffect();
                break;

            case FoodType.Cherry:
                HealEnemyDropFood(
                    enemyCherryHealAmount,
                    "Cherry"
                );
                break;

            case FoodType.ChickenLeg:
                HealEnemyDropFood(
                    enemyChickenLegHealAmount,
                    "Chicken Leg"
                );
                break;

            case FoodType.Steak:
                HealEnemyDropFood(
                    enemySteakHealAmount,
                    "Steak"
                );
                break;

            case FoodType.Wine:
                StartEnemyWineEffect();
                break;

            default:
                Debug.LogWarning(
                    $"Chưa xử lý Food rơi từ Enemy: {foodType}.",
                    gameObject
                );
                break;
        }
    }

    /// <summary>
    /// Shop NPC phải gọi đúng hàm này.
    /// Food mua từ Shop mới nhận các buff đặc biệt.
    /// </summary>
    public void ApplyShopFood(FoodType foodType)
    {
        if (!CanApplyFood())
        {
            return;
        }

        switch (foodType)
        {
            case FoodType.Apple:
                ApplyShopApple();
                break;

            case FoodType.Cherry:
                ApplyShopCherry();
                break;

            case FoodType.ChickenLeg:
                ApplyShopChickenLeg();
                break;

            case FoodType.Steak:
                ApplyShopSteak();
                break;

            case FoodType.Wine:
                ApplyShopWine();
                break;

            case FoodType.AppleWorm:
                Debug.LogWarning(
                    "AppleWorm không được bán trong NPC Shop.",
                    gameObject
                );
                break;

            default:
                Debug.LogWarning(
                    $"Chưa xử lý Food mua từ Shop: {foodType}.",
                    gameObject
                );
                break;
        }
    }

    private bool CanApplyFood()
    {
        return playerHealth != null &&
               !playerHealth.IsDead;
    }

    private void HealEnemyDropFood(
        int healAmount,
        string foodName)
    {
        int actualHeal =
            playerHealth.Heal(healAmount);

        Debug.Log(
            $"{foodName} rơi từ Enemy: " +
            $"hồi {actualHeal} HP, không nhận buff Shop."
        );
    }

    // =========================================================
    // FOOD MUA TỪ SHOP - APPLE
    // =========================================================

    private void ApplyShopApple()
    {
        /*
         * Tăng Max HP trước rồi mới hồi 5 HP.
         * Nếu Player đang đầy 100/100, Apple đầu tiên sẽ thành 105/105.
         */
        if (appleStacks < appleMaxStacks)
        {
            appleStacks++;

            float maxHealthMultiplier =
                1f +
                appleStacks *
                appleMaxHealthBonusPerStack;

            playerHealth.SetFoodMaxHealthMultiplier(
                maxHealthMultiplier
            );
        }

        int actualHeal =
            playerHealth.Heal(appleHealAmount);

        Debug.Log(
            $"[FOOD][SHOP][APPLE] Hồi {actualHeal} HP, " +
            $"Max HP stack {appleStacks}/{appleMaxStacks}. " +
            $"Max HP hiện tại: {playerHealth.MaxHealth}."
        );
    }

    // =========================================================
    // CHERRY
    // =========================================================

    private void ApplyShopCherry()
    {
        int actualHeal =
            playerHealth.Heal(cherryHealAmount);

        if (cherryStacks < cherryMaxStacks)
        {
            cherryStacks++;

            float moveSpeedMultiplier =
                1f +
                cherryStacks *
                cherryMoveSpeedBonusPerStack;

            playerMovement.SetFoodMoveSpeedMultiplier(
                moveSpeedMultiplier
            );
        }

        Debug.Log(
            $"[FOOD][SHOP][CHERRY] Hồi {actualHeal} HP, " +
            $"Speed stack {cherryStacks}/{cherryMaxStacks}. " +
            $"Hệ số tốc độ: {playerMovement.FoodMoveSpeedMultiplier:F2}."
        );
    }

    // =========================================================
    // CHICKEN LEG
    // =========================================================

    private void ApplyShopChickenLeg()
    {
        int actualHeal =
            playerHealth.Heal(chickenLegHealAmount);

        /*
         * Không cộng dồn giảm sát thương.
         * Mua lại chỉ đặt thời gian về lại 90 giây.
         */
        chickenLegTimeRemaining =
            chickenLegDuration;

        Debug.Log(
            $"[FOOD][SHOP][CHICKEN LEG] Hồi {actualHeal} HP, " +
            $"giảm {chickenLegDamageReduction * 100f:F0}% damage " +
            $"trong {chickenLegDuration:F0} giây."
        );
    }

    private void UpdateChickenLegTimer()
    {
        if (chickenLegTimeRemaining <= 0f)
        {
            chickenLegTimeRemaining = 0f;
            return;
        }

        chickenLegTimeRemaining -=
            Time.deltaTime;

        if (chickenLegTimeRemaining < 0f)
        {
            chickenLegTimeRemaining = 0f;
        }
    }

    /// <summary>
    /// PlayerHealth gọi hàm này trước khi trừ HP.
    /// </summary>
    public int CalculateIncomingDamage(int originalDamage)
    {
        if (originalDamage <= 0)
        {
            return 0;
        }

        if (!IsChickenLegActive)
        {
            return originalDamage;
        }

        float remainingDamage =
            originalDamage *
            (1f - chickenLegDamageReduction);

        return Mathf.Max(
            1,
            Mathf.CeilToInt(remainingDamage)
        );
    }

    // =========================================================
    // STEAK
    // =========================================================

    private void ApplyShopSteak()
    {
        int actualHeal =
            playerHealth.Heal(steakHealAmount);

        if (steakStacks < int.MaxValue)
        {
            steakStacks++;
        }

        UpdateDamageMultiplier();

        Debug.Log(
            $"[FOOD][SHOP][STEAK] Hồi {actualHeal} HP, " +
            $"Damage stack hiện tại: {steakStacks}, " +
            $"bonus Steak: {steakStacks * steakDamageBonusPerStack * 100f:F0}%."
        );
    }

    // =========================================================
    // WINE
    // =========================================================

    private void ApplyShopWine()
    {
        int actualHeal =
            playerHealth.Heal(wineHealAmount);

        /*
         * Nội tại không cộng dồn.
         * Mỗi lần mua sẽ kích hoạt Wine và nạp lại 1 lượt cứu nguy.
         */
        wineActive = true;
        wineEmergencyChargeAvailable = true;

        UpdateWineEffect();
        UpdateDamageMultiplier();

        Debug.Log(
            $"[FOOD][SHOP][WINE] Hồi {actualHeal} HP, " +
            "kích hoạt nội tại damage theo HP đã mất " +
            "và nạp 1 lượt hồi phục cứu nguy."
        );
    }

    private void UpdateWineEffect()
    {
        currentWineDamageBonus = 0f;

        if (!wineActive ||
            playerHealth == null ||
            playerHealth.IsDead ||
            playerHealth.MaxHealth <= 0)
        {
            wineEmergencyHealing = false;
            wineHealAccumulator = 0f;
            return;
        }

        float healthPercent =
            (float)playerHealth.CurrentHealth /
            playerHealth.MaxHealth;

        if (wineEmergencyHealing)
        {
            HealWineEmergency();
            currentWineDamageBonus = 0f;
            return;
        }

        if (healthPercent <=
            wineEmergencyHealthThreshold)
        {
            currentWineDamageBonus = 0f;

            if (wineEmergencyChargeAvailable)
            {
                wineEmergencyChargeAvailable = false;
                wineEmergencyHealing = true;
                wineHealAccumulator = 0f;

                Debug.Log(
                    "Wine kích hoạt hồi phục cứu nguy: " +
                    "damage Wine về 0 và bắt đầu hồi đến 50% HP."
                );
            }

            return;
        }

        float missingHealthFraction =
            1f - healthPercent;

        /*
         * Ví dụ:
         * Mất 20% HP -> 0.20 × 0.5 = 0.10
         * nghĩa là tăng 10% damage.
         */
        currentWineDamageBonus =
            missingHealthFraction *
            wineDamagePerMissingHealthPercent;
    }

    private void HealWineEmergency()
    {
        int targetHealth =
            Mathf.CeilToInt(
                playerHealth.MaxHealth *
                wineEmergencyHealTarget
            );

        if (playerHealth.CurrentHealth >= targetHealth)
        {
            FinishWineEmergencyHealing();
            return;
        }

        /*
         * Tích lũy float để giữ đúng trung bình 2% Max HP/giây,
         * kể cả khi Max HP không chia hết.
         */
        wineHealAccumulator +=
            playerHealth.MaxHealth *
            wineHealPercentPerSecond *
            Time.deltaTime;

        int healWholeNumber =
            Mathf.FloorToInt(wineHealAccumulator);

        if (healWholeNumber <= 0)
        {
            return;
        }

        wineHealAccumulator -=
            healWholeNumber;

        playerHealth.Heal(healWholeNumber);

        if (playerHealth.CurrentHealth >= targetHealth)
        {
            FinishWineEmergencyHealing();
        }
    }

    private void FinishWineEmergencyHealing()
    {
        wineEmergencyHealing = false;
        wineHealAccumulator = 0f;

        Debug.Log(
            "Wine đã hồi Player đến 50% HP. " +
            "Hiệu ứng damage theo HP đã mất hoạt động trở lại."
        );
    }

    // =========================================================
    // DAMAGE MULTIPLIER CHUNG
    // =========================================================

    private void UpdateDamageMultiplier()
    {
        if (playerAttackDamage == null)
        {
            return;
        }

        float steakBonus =
            steakStacks *
            steakDamageBonusPerStack;

        float finalMultiplier =
            1f +
            steakBonus +
            currentWineDamageBonus;

        playerAttackDamage.SetFoodDamageMultiplier(
            finalMultiplier
        );
    }

    // =========================================================
    // APPLE WORM CŨ
    // =========================================================

    private void StartAppleWormEffect()
    {
        if (appleWormCoroutine != null)
        {
            StopCoroutine(
                appleWormCoroutine
            );
        }

        appleWormCoroutine =
            StartCoroutine(
                AppleWormCoroutine()
            );

        Debug.Log(
            $"AppleWorm: nhận {appleWormDamagePerSecond} damage/giây " +
            $"trong {appleWormDuration:F0} giây."
        );
    }

    private IEnumerator AppleWormCoroutine()
    {
        int totalTicks =
            Mathf.CeilToInt(
                appleWormDuration
            );

        for (int i = 0;
             i < totalTicks;
             i++)
        {
            if (playerHealth == null ||
                playerHealth.IsDead)
            {
                break;
            }

            playerHealth.TakeDamage(
                appleWormDamagePerSecond,
                transform.position
            );

            yield return new WaitForSeconds(1f);
        }

        appleWormCoroutine = null;
    }

    // =========================================================
    // RESET KHI CHUYỂN SCENE
    // =========================================================

    public void ResetSceneBuffs()
    {
        appleStacks = 0;
        cherryStacks = 0;
        steakStacks = 0;

        chickenLegTimeRemaining = 0f;

        wineActive = false;
        wineEmergencyChargeAvailable = false;
        wineEmergencyHealing = false;
        wineHealAccumulator = 0f;
        currentWineDamageBonus = 0f;

        if (appleWormCoroutine != null)
        {
            StopCoroutine(appleWormCoroutine);
            appleWormCoroutine = null;
        }

        if (enemyWineCoroutine != null)
        {
            StopCoroutine(enemyWineCoroutine);
            enemyWineCoroutine = null;
        }

        if (playerHealth != null)
        {
            playerHealth.ResetFoodMaxHealthBuff();
        }

        if (playerMovement != null)
        {
            playerMovement.ResetFoodMoveSpeedBuff();
        }

        if (playerAttackDamage != null)
        {
            playerAttackDamage.ResetFoodDamageBuff();
        }

        Debug.Log(
            "[FOOD][RESET] Đã reset Food Buff trước khi khôi phục hoặc bắt đầu Scene mới."
        );
    }
}