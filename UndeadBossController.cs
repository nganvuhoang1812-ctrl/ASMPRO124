using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Undead Boss.
///
/// PHASE 1:
/// - HP/Damage x1.
/// - Teleport chậm.
/// - Summon 5 Soul.
///
/// PHASE 2:
/// - HP/Damage x2.
/// - Teleport nhanh hơn.
/// - Summon Rain Soul trực tiếp phía trên Player.
///
/// PHASE 3:
/// - HP/Damage x3.
/// - Teleport nhanh.
/// - Random Summon P1 / P2 / P3.
/// - P3 SoulCharge = Boss thật hóa Giant Soul.
/// - Clone tồn tại 10s, cooldown 20s.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Animator))]
public class UndeadBossController : MonoBehaviour
{
    public enum UndeadAction
    {
        None,

        NormalAttack,

        TeleportSlash,

        SummonPhase1,

        SummonPhase2,

        SoulCharge,

        CloneSkill
    }

    // =========================================================
    // PLAYER
    // =========================================================

    [Header("===== PLAYER =====")]
    [SerializeField]
    private Transform player;

    [Header("===== ACTIVATION =====")]
    [SerializeField]
    private bool bossActivated;

    // =========================================================
    // MOVEMENT
    // =========================================================

    [Header("===== MOVEMENT =====")]

    [SerializeField]
    private float moveSpeed = 4f;

    [SerializeField]
    private float attackRange = 2.5f;

    [SerializeField]
    private float flipDeadZone = 0.1f;

    // =========================================================
    // NORMAL ATTACK
    // =========================================================

    [Header("===== NORMAL ATTACK =====")]

    [SerializeField]
    private float normalAttackCooldown = 1.1f;

    // =========================================================
    // RANDOM SKILL
    // =========================================================

    [Header("===== RANDOM SKILL =====")]

    [SerializeField]
    private float skillDecisionInterval = 1.2f;

    // =========================================================
    // TELEPORT
    // =========================================================

    [Header("===== TELEPORT =====")]

    [SerializeField]
    private float teleportBehindDistance = 1.6f;

    [Tooltip(
        "Boss xuất hiện sau lưng Player rồi chờ " +
        "một chút mới thực hiện Attack."
    )]
    [SerializeField]
    private float teleportAttackDelay = 0.4f;

    [Header("===== PHASE 1 TELEPORT =====")]

    [SerializeField]
    private float phase1TeleportCooldown = 6f;

    [SerializeField]
    private float phase1TeleportAnimationSpeed = 0.75f;

    [Header("===== PHASE 2 TELEPORT =====")]

    [SerializeField]
    private float phase2TeleportCooldown = 4f;

    [SerializeField]
    private float phase2TeleportAnimationSpeed = 1.1f;

    [Header("===== PHASE 3 TELEPORT =====")]

    [SerializeField]
    private float phase3TeleportCooldown = 3f;

    [SerializeField]
    private float phase3TeleportAnimationSpeed = 1.4f;

    // =========================================================
    // PHASE 1 SOUL
    // =========================================================

    [Header("===== PHASE 1 SOUL =====")]

    [SerializeField]
    private GameObject soulPrefab;

    [SerializeField]
    private Transform summonPoint;

    [SerializeField]
    private int baseSoulDamage = 10;

    [SerializeField]
    private int phase1SoulCount = 5;

    [Tooltip("0.2 = khoảng 5 Soul/giây.")]
    [SerializeField]
    private float phase1SoulInterval = 0.2f;

    [SerializeField]
    private float phase1SoulSpeed = 6f;

    [SerializeField]
    private float phase1SoulLifetime = 6f;

    [SerializeField]
    private float phase1SoulArrivalRadius = 0.6f;

    [SerializeField]
    private float phase1SummonCooldown = 8f;

    // =========================================================
    // PHASE 2 RAIN SOUL
    // =========================================================

    [Header("===== PHASE 2 RAIN SOUL =====")]

    [SerializeField]
    private GameObject rainSoulPrefab;

    [Tooltip("Số Soul rơi trong một lần Summon.")]
    [SerializeField]
    private int rainSoulCount = 10;

    [Tooltip(
        "Soul xuất hiện cao hơn vị trí Player bao nhiêu."
    )]
    [SerializeField]
    private float rainSpawnHeight = 7f;

    [Tooltip(
        "Khoảng thời gian giữa từng Soul. " +
        "Mỗi Soul sẽ đọc lại vị trí Player khi spawn."
    )]
    [SerializeField]
    private float rainSpawnInterval = 0.15f;

    [SerializeField]
    private float rainSoulFallSpeed = 12f;

    [SerializeField]
    private int rainSoulBaseDamage = 10;

    [SerializeField]
    private float rainSoulLifetime = 6f;

    [SerializeField]
    private LayerMask groundLayer;

    [SerializeField]
    private float phase2SummonCooldown = 8f;

    // =========================================================
    // PHASE 3 SOUL CHARGE
    // =========================================================

    [Header("===== PHASE 3 SOUL CHARGE =====")]

    [SerializeField]
    private GameObject soulChargePrefab;

    [SerializeField]
    private float soulChargeScale = 4f;

    [SerializeField]
    private float soulChargeSpeed = 15f;

    [SerializeField]
    private int soulChargeBaseDamage = 20;

    [SerializeField]
    private float soulChargeHitRadius = 1f;

    [SerializeField]
    private float soulChargeLifetime = 5f;

    [SerializeField]
    private float soulChargeCooldown = 7f;

    [Header("===== SOUL CHARGE GROUND SNAP =====")]

    [SerializeField]
    private float soulChargeGroundRayStartHeight = 2f;

    [SerializeField]
    private float soulChargeGroundRayDistance = 30f;

    [SerializeField]
    private float soulChargeGroundOffset = 0.03f;

    // =========================================================
    // PHASE 3 CLONE
    // =========================================================

    [Header("===== PHASE 3 CLONE =====")]

    [SerializeField]
    private GameObject clonePrefab;

    [SerializeField]
    private int cloneCount = 2;

    [SerializeField]
    private float cloneSpacing = 2.5f;

    [SerializeField]
    private float cloneLifetime = 10f;

    [SerializeField]
    private float cloneCooldown = 20f;

    // =========================================================
    // ANIMATOR
    // =========================================================

    [Header("===== ANIMATOR =====")]

    [SerializeField]
    private string idleStateName =
        "Undead_Idle";

    [SerializeField]
    private string attackStateName =
        "Undead_Attack";

    [SerializeField]
    private string phaseReviveStateName =
        "Undead_PhaseRevive";

    [SerializeField]
    private string movingParameter =
        "IsMoving";

    [SerializeField]
    private string attackTrigger =
        "Attack";

    [SerializeField]
    private string teleportTrigger =
        "Teleport";

    [SerializeField]
    private string summonTrigger =
        "Summon";

    [SerializeField]
    private string deathTrigger =
        "Death";

    // =========================================================
    // SPRITE
    // =========================================================

    [Header("===== SPRITE =====")]

    [SerializeField]
    private bool spriteFacesRight = true;

    // =========================================================
    // FAILSAFE
    // =========================================================

    [Header("===== FAILSAFE =====")]

    [SerializeField]
    private float normalActionFailsafe = 3f;

    [SerializeField]
    private float teleportActionFailsafe = 5f;

    [SerializeField]
    private float summonActionFailsafe = 7f;

    [SerializeField]
    private float soulChargeFailsafe = 7f;

    // =========================================================
    // COMPONENTS
    // =========================================================

    private Rigidbody2D rb;

    private Animator animator;

    private UndeadBossCombat combat;

    private Vector3 originalScale;

    // =========================================================
    // STATES
    // =========================================================

    private bool isBusy;

    private bool isDead;

    private bool isChangingPhase;

    private int currentPhase = 1;

    private UndeadAction currentAction =
        UndeadAction.None;

    // =========================================================
    // COOLDOWNS
    // =========================================================

    private float nextNormalAttackTime;

    private float nextSkillDecisionTime;

    private float nextTeleportTime;

    private float nextSummonTime;

    private float nextSoulChargeTime;

    private float nextCloneTime;

    // =========================================================
    // COROUTINES
    // =========================================================

    private Coroutine teleportAttackCoroutine;

    private Coroutine summonCoroutine;

    private Coroutine failsafeCoroutine;

    // =========================================================
    // SOUL CHARGE
    // =========================================================

    private GameObject activeSoulCharge;

    private SpriteRenderer[] bossRenderers;

    private Collider2D[] bossColliders;

    private bool[] rendererStates;

    private bool[] colliderStates;

    private bool previousRigidbodySimulated;

    // =========================================================
    // CLONES
    // =========================================================

    private readonly List<UndeadBossClone> clones =
        new List<UndeadBossClone>();

    // =========================================================
    // PUBLIC
    // =========================================================

    public Transform Player => player;

    public int CurrentPhase => currentPhase;

    public bool IsDead => isDead;

    public bool IsBusy => isBusy;

    public bool BossActivated => bossActivated;

    public UndeadAction CurrentAction =>
        currentAction;

    // =========================================================
    // UNITY
    // =========================================================

    private void Awake()
    {
        rb =
            GetComponent<Rigidbody2D>();

        animator =
            GetComponent<Animator>();

        combat =
            GetComponent<UndeadBossCombat>();

        originalScale =
            transform.localScale;

        bossRenderers =
            GetComponentsInChildren<SpriteRenderer>(
                true
            );

        bossColliders =
            GetComponentsInChildren<Collider2D>(
                true
            );
    }

    private void Start()
    {
        player = null;

        bossActivated = false;

        currentPhase = 1;

        if (combat != null)
        {
            combat.SetDamageMultiplier(
                1f
            );
        }

        StopMoving();
    }

    private void Update()
    {
        if (isDead ||
            isChangingPhase)
        {
            return;
        }

        if (!bossActivated ||
            player == null)
        {
            StopMoving();

            return;
        }

        PlayerHealth playerHealth =
            player.GetComponentInParent<PlayerHealth>();

        if (playerHealth != null &&
            playerHealth.IsDead)
        {
            StopMoving();

            return;
        }

        if (isBusy)
        {
            StopMoving();

            return;
        }

        FacePlayer();

        // =====================================================
        // RANDOM SKILL
        // =====================================================

        if (Time.time >=
            nextSkillDecisionTime)
        {
            nextSkillDecisionTime =
                Time.time +
                skillDecisionInterval;

            if (TryUseRandomSkill())
            {
                return;
            }
        }

        float distanceX =
            Mathf.Abs(
                player.position.x -
                transform.position.x
            );

        // =====================================================
        // NORMAL ATTACK
        // =====================================================

        if (distanceX <=
            attackRange)
        {
            StopMoving();

            if (Time.time >=
                nextNormalAttackTime)
            {
                StartNormalAttack();
            }

            return;
        }

        ChasePlayer();
    }

    // =========================================================
    // ACTIVATE BOSS
    // =========================================================

    public void ActivateBoss(
        Transform targetPlayer)
    {
        if (isDead ||
            bossActivated ||
            targetPlayer == null)
        {
            return;
        }

        player =
            targetPlayer;

        bossActivated = true;

        nextNormalAttackTime =
            Time.time + 0.5f;

        nextSkillDecisionTime =
            Time.time + 2f;

        ResetSkillCooldowns();

        FacePlayer();

        Debug.Log(
            "[UNDEAD] Boss Activated."
        );
    }

    // =========================================================
    // MOVEMENT
    // =========================================================

    private void ChasePlayer()
    {
        animator.SetBool(
            movingParameter,
            true
        );

        float direction =
            Mathf.Sign(
                player.position.x -
                transform.position.x
            );

        rb.linearVelocity =
            new Vector2(
                direction *
                moveSpeed,

                rb.linearVelocity.y
            );
    }

    private void StopMoving()
    {
        if (rb != null &&
            rb.simulated)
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
        }
    }

    // =========================================================
    // FLIP
    // =========================================================

    private void FacePlayer()
    {
        if (player == null)
        {
            return;
        }

        float difference =
            player.position.x -
            transform.position.x;

        if (Mathf.Abs(difference)
            < flipDeadZone)
        {
            return;
        }

        bool faceRight =
            difference > 0f;

        float originalX =
            Mathf.Abs(
                originalScale.x
            );

        bool positiveScale =
            faceRight ==
            spriteFacesRight;

        Vector3 scale =
            transform.localScale;

        scale.x =
            positiveScale
                ? originalX
                : -originalX;

        transform.localScale =
            scale;
    }

    // =========================================================
    // NORMAL ATTACK
    // =========================================================

    private void StartNormalAttack()
    {
        if (isBusy)
        {
            return;
        }

        isBusy = true;

        currentAction =
            UndeadAction.NormalAttack;

        StopMoving();

        FacePlayer();

        animator.speed = 1f;

        animator.SetTrigger(
            attackTrigger
        );

        NotifyClones();

        StartFailsafe(
            normalActionFailsafe
        );
    }

    // =========================================================
    // RANDOM SKILL
    // =========================================================

    private bool TryUseRandomSkill()
    {
        List<UndeadAction> available =
            new List<UndeadAction>();

        // Teleport dùng được cả 3 Phase.
        if (Time.time >=
            nextTeleportTime)
        {
            available.Add(
                UndeadAction.TeleportSlash
            );
        }

        // =====================================================
        // PHASE 1
        // =====================================================

        if (currentPhase == 1)
        {
            if (Time.time >=
                nextSummonTime)
            {
                available.Add(
                    UndeadAction.SummonPhase1
                );
            }
        }

        // =====================================================
        // PHASE 2
        // =====================================================

        else if (currentPhase == 2)
        {
            if (Time.time >=
                nextSummonTime)
            {
                available.Add(
                    UndeadAction.SummonPhase2
                );
            }
        }

        // =====================================================
        // PHASE 3
        // =====================================================

        else
        {
            if (Time.time >=
                nextSummonTime)
            {
                // Random Soul P1.
                available.Add(
                    UndeadAction.SummonPhase1
                );

                // Random Rain Soul P2.
                available.Add(
                    UndeadAction.SummonPhase2
                );
            }

            // Boss hóa SoulCharge.
            if (Time.time >=
                nextSoulChargeTime)
            {
                available.Add(
                    UndeadAction.SoulCharge
                );
            }

            // Tạo Clone.
            if (Time.time >=
                nextCloneTime)
            {
                available.Add(
                    UndeadAction.CloneSkill
                );
            }
        }

        if (available.Count == 0)
        {
            return false;
        }

        UndeadAction selected =
            available[
                Random.Range(
                    0,
                    available.Count
                )
            ];

        StartSpecialAction(
            selected
        );

        return true;
    }

    private void StartSpecialAction(
        UndeadAction action)
    {
        if (isBusy)
        {
            return;
        }

        isBusy = true;

        currentAction =
            action;

        StopMoving();

        FacePlayer();

        ScheduleCooldown(
            action
        );

        switch (action)
        {
            // =================================================
            // TELEPORT
            // =================================================

            case UndeadAction.TeleportSlash:

                animator.speed =
                    GetTeleportAnimationSpeed();

                animator.SetTrigger(
                    teleportTrigger
                );

                StartFailsafe(
                    teleportActionFailsafe
                );

                break;

            // =================================================
            // SUMMON P1/P2
            // =================================================

            case UndeadAction.SummonPhase1:

            case UndeadAction.SummonPhase2:

                animator.speed = 1f;

                animator.SetTrigger(
                    summonTrigger
                );

                StartFailsafe(
                    summonActionFailsafe
                );

                break;

            // =================================================
            // SOUL CHARGE
            // =================================================

            case UndeadAction.SoulCharge:

                animator.speed = 1f;

                animator.SetTrigger(
                    summonTrigger
                );

                StartFailsafe(
                    soulChargeFailsafe
                );

                break;

            // =================================================
            // CLONE
            // =================================================

            case UndeadAction.CloneSkill:

                animator.speed = 1f;

                animator.SetTrigger(
                    summonTrigger
                );

                StartFailsafe(
                    summonActionFailsafe
                );

                break;
        }

        NotifyClones();
    }

    // =========================================================
    // COOLDOWN
    // =========================================================

    private void ScheduleCooldown(
        UndeadAction action)
    {
        switch (action)
        {
            case UndeadAction.TeleportSlash:

                nextTeleportTime =
                    Time.time +
                    GetTeleportCooldown();

                break;

            case UndeadAction.SummonPhase1:

            case UndeadAction.SummonPhase2:

                nextSummonTime =
                    Time.time +
                    GetSummonCooldown();

                break;

            case UndeadAction.SoulCharge:

                nextSoulChargeTime =
                    Time.time +
                    soulChargeCooldown;

                break;

            case UndeadAction.CloneSkill:

                nextCloneTime =
                    Time.time +
                    cloneCooldown;

                break;
        }
    }

    private float GetTeleportCooldown()
    {
        if (currentPhase == 1)
        {
            return phase1TeleportCooldown;
        }

        if (currentPhase == 2)
        {
            return phase2TeleportCooldown;
        }

        return phase3TeleportCooldown;
    }

    private float GetTeleportAnimationSpeed()
    {
        if (currentPhase == 1)
        {
            return phase1TeleportAnimationSpeed;
        }

        if (currentPhase == 2)
        {
            return phase2TeleportAnimationSpeed;
        }

        return phase3TeleportAnimationSpeed;
    }

    private float GetSummonCooldown()
    {
        if (currentPhase == 1)
        {
            return phase1SummonCooldown;
        }

        return phase2SummonCooldown;
    }

    private void ResetSkillCooldowns()
    {
        nextTeleportTime =
            Time.time + 2f;

        nextSummonTime =
            Time.time + 3f;

        nextSoulChargeTime =
            Time.time + 5f;

        nextCloneTime =
            Time.time + 6f;
    }

    // =========================================================
    // ATTACK ANIMATION EVENT
    // =========================================================

    public void HandleAttackHit()
    {
        if (combat == null ||
            isDead)
        {
            return;
        }

        if (currentAction ==
            UndeadAction.NormalAttack)
        {
            combat.NormalAttackDamage();

            return;
        }

        if (currentAction ==
            UndeadAction.TeleportSlash)
        {
            combat.TeleportSlashDamage();
        }
    }

    // =========================================================
    // TELEPORT EVENT
    // =========================================================

    public void HandleTeleportNow()
    {
        if (player == null ||
            currentAction !=
            UndeadAction.TeleportSlash)
        {
            return;
        }

        float currentSide =
            Mathf.Sign(
                transform.position.x -
                player.position.x
            );

        if (Mathf.Approximately(
                currentSide,
                0f))
        {
            currentSide = 1f;
        }

        Vector3 newPosition =
            transform.position;

        newPosition.x =
            player.position.x -
            currentSide *
            teleportBehindDistance;

        // Giữ nguyên Y của Boss.
        newPosition.y =
            transform.position.y;

        rb.position =
            newPosition;

        transform.position =
            newPosition;

        FacePlayer();

        // Giữ frame Teleport.
        animator.speed = 0f;

        if (teleportAttackCoroutine != null)
        {
            StopCoroutine(
                teleportAttackCoroutine
            );
        }

        teleportAttackCoroutine =
            StartCoroutine(
                DelayedTeleportAttack()
            );
    }

    private IEnumerator DelayedTeleportAttack()
    {
        yield return
            new WaitForSeconds(
                teleportAttackDelay
            );

        teleportAttackCoroutine =
            null;

        if (currentAction !=
            UndeadAction.TeleportSlash)
        {
            yield break;
        }

        animator.speed = 1f;

        animator.CrossFade(
            attackStateName,
            0f,
            0,
            0f
        );
    }

    // =========================================================
    // SUMMON EVENT
    // =========================================================

    public void HandleSummonCast()
    {
        if (summonCoroutine != null)
        {
            return;
        }

        // =====================================================
        // PHASE 1 SOUL
        // =====================================================

        if (currentAction ==
            UndeadAction.SummonPhase1)
        {
            animator.speed = 0f;

            summonCoroutine =
                StartCoroutine(
                    Phase1SummonRoutine()
                );

            return;
        }

        // =====================================================
        // PHASE 2 RAIN SOUL
        // =====================================================

        if (currentAction ==
            UndeadAction.SummonPhase2)
        {
            animator.speed = 0f;

            summonCoroutine =
                StartCoroutine(
                    Phase2RainSoulRoutine()
                );

            return;
        }

        // =====================================================
        // PHASE 3 SOUL CHARGE
        // =====================================================

        if (currentAction ==
            UndeadAction.SoulCharge)
        {
            StartSoulCharge();

            return;
        }

        // =====================================================
        // CLONE
        // =====================================================

        if (currentAction ==
            UndeadAction.CloneSkill)
        {
            SpawnClones();

            animator.speed = 1f;

            PlayIdle();

            FinishAction();
        }
    }

    // =========================================================
    // PHASE 1
    // =========================================================

    private IEnumerator Phase1SummonRoutine()
    {
        for (int i = 0;
             i < phase1SoulCount;
             i++)
        {
            if (player == null ||
                isDead)
            {
                break;
            }

            SpawnPhase1Soul();

            if (i <
                phase1SoulCount - 1)
            {
                yield return
                    new WaitForSeconds(
                        phase1SoulInterval
                    );
            }
        }

        summonCoroutine = null;

        animator.speed = 1f;

        PlayIdle();

        FinishAction();
    }

    private void SpawnPhase1Soul()
    {
        if (soulPrefab == null ||
            player == null)
        {
            return;
        }

        Vector3 spawn =
            summonPoint != null
                ? summonPoint.position
                : transform.position;

        GameObject obj =
            Instantiate(
                soulPrefab,
                spawn,
                Quaternion.identity
            );

        UndeadSoul soul =
            obj.GetComponent<UndeadSoul>();

        if (soul == null)
        {
            Destroy(obj);

            return;
        }

        int damage =
            Mathf.RoundToInt(
                baseSoulDamage *
                GetDamageMultiplier()
            );

        soul.Initialize(
            player.position,
            phase1SoulSpeed,
            damage,
            1f,
            phase1SoulLifetime,
            phase1SoulArrivalRadius
        );
    }

    // =========================================================
    // PHASE 2 - RAIN SOUL DIRECTLY
    // =========================================================

    private IEnumerator Phase2RainSoulRoutine()
    {
        /*
         * Không còn GiantSoul.
         *
         * Từng Soul được tạo trực tiếp
         * phía trên vị trí Player đang đứng.
         */
        for (int i = 0;
             i < rainSoulCount;
             i++)
        {
            if (player == null ||
                isDead)
            {
                break;
            }

            SpawnRainSoulAtPlayer();

            if (i <
                rainSoulCount - 1)
            {
                yield return
                    new WaitForSeconds(
                        rainSpawnInterval
                    );
            }
        }

        summonCoroutine = null;

        animator.speed = 1f;

        PlayIdle();

        FinishAction();
    }

    private void SpawnRainSoulAtPlayer()
    {
        if (rainSoulPrefab == null ||
            player == null)
        {
            return;
        }

        /*
         * Đọc vị trí Player NGAY LÚC
         * Rain Soul này được tạo.
         *
         * X = Player hiện tại.
         * Y = Player + độ cao Rain.
         */
        Vector3 spawnPosition =
            new Vector3(
                player.position.x,

                player.position.y +
                rainSpawnHeight,

                transform.position.z
            );

        GameObject obj =
            Instantiate(
                rainSoulPrefab,
                spawnPosition,
                Quaternion.identity
            );

        UndeadRainSoul rain =
            obj.GetComponent<UndeadRainSoul>();

        if (rain == null)
        {
            Destroy(obj);

            return;
        }

        int damage =
            Mathf.RoundToInt(
                rainSoulBaseDamage *
                GetDamageMultiplier()
            );

        rain.Initialize(
            rainSoulFallSpeed,
            damage,
            groundLayer,
            rainSoulLifetime
        );
    }

    // =========================================================
    // PHASE 3 SOUL CHARGE
    // =========================================================

    private void StartSoulCharge()
    {
        if (soulChargePrefab == null ||
            player == null)
        {
            FinishAction();

            return;
        }

        Vector3 target =
            player.position;

        Vector3 spawn =
            transform.position;

        animator.speed = 0f;

        HideBossForm();

        activeSoulCharge =
            Instantiate(
                soulChargePrefab,
                spawn,
                Quaternion.identity
            );

        UndeadBossSoulCharge charge =
            activeSoulCharge.GetComponent<
                UndeadBossSoulCharge
            >();

        if (charge == null)
        {
            Destroy(
                activeSoulCharge
            );

            activeSoulCharge = null;

            RestoreBossForm();

            FinishAction();

            return;
        }

        int damage =
            Mathf.RoundToInt(
                soulChargeBaseDamage *
                GetDamageMultiplier()
            );

        charge.Initialize(
            target,
            soulChargeSpeed,
            damage,
            soulChargeScale,
            soulChargeLifetime,
            soulChargeHitRadius,
            OnSoulChargeFinished
        );
    }

    private void OnSoulChargeFinished(
        Vector3 endPosition)
    {
        activeSoulCharge = null;

        transform.position =
            endPosition;

        if (rb != null)
        {
            rb.position =
                endPosition;
        }

        RestoreBossForm();

        Physics2D.SyncTransforms();

        /*
         * Nếu Player đang trên không,
         * Boss vẫn trở lại Ground.
         */
        SnapBossToGround();

        Physics2D.SyncTransforms();

        animator.speed = 1f;

        FacePlayer();

        PlayIdle();

        FinishAction();
    }

    private void SnapBossToGround()
    {
        Vector2 rayOrigin =
            new Vector2(
                transform.position.x,
                transform.position.y +
                soulChargeGroundRayStartHeight
            );

        float rayDistance =
            soulChargeGroundRayDistance +
            soulChargeGroundRayStartHeight;

        RaycastHit2D hit =
            Physics2D.Raycast(
                rayOrigin,
                Vector2.down,
                rayDistance,
                groundLayer
            );

        if (hit.collider == null)
        {
            Debug.LogWarning(
                "[UNDEAD] SoulCharge không tìm thấy Ground."
            );

            return;
        }

        Collider2D bodyCollider =
            GetComponent<Collider2D>();

        float bottomDistance = 0f;

        if (bodyCollider != null)
        {
            Physics2D.SyncTransforms();

            bottomDistance =
                transform.position.y -
                bodyCollider.bounds.min.y;

            bottomDistance =
                Mathf.Max(
                    0f,
                    bottomDistance
                );
        }

        Vector3 groundedPosition =
            transform.position;

        groundedPosition.y =
            hit.point.y +
            bottomDistance +
            soulChargeGroundOffset;

        transform.position =
            groundedPosition;

        if (rb != null)
        {
            rb.position =
                groundedPosition;

            rb.linearVelocity =
                Vector2.zero;
        }
    }

    // =========================================================
    // HIDE BOSS
    // =========================================================

    private void HideBossForm()
    {
        rendererStates =
            new bool[
                bossRenderers.Length
            ];

        for (int i = 0;
             i < bossRenderers.Length;
             i++)
        {
            if (bossRenderers[i] == null)
            {
                continue;
            }

            rendererStates[i] =
                bossRenderers[i].enabled;

            bossRenderers[i].enabled =
                false;
        }

        colliderStates =
            new bool[
                bossColliders.Length
            ];

        for (int i = 0;
             i < bossColliders.Length;
             i++)
        {
            if (bossColliders[i] == null)
            {
                continue;
            }

            colliderStates[i] =
                bossColliders[i].enabled;

            bossColliders[i].enabled =
                false;
        }

        if (rb != null)
        {
            previousRigidbodySimulated =
                rb.simulated;

            rb.linearVelocity =
                Vector2.zero;

            rb.simulated =
                false;
        }
    }

    private void RestoreBossForm()
    {
        if (rendererStates != null)
        {
            for (int i = 0;
                 i < bossRenderers.Length &&
                 i < rendererStates.Length;
                 i++)
            {
                if (bossRenderers[i] != null)
                {
                    bossRenderers[i].enabled =
                        rendererStates[i];
                }
            }
        }

        if (colliderStates != null)
        {
            for (int i = 0;
                 i < bossColliders.Length &&
                 i < colliderStates.Length;
                 i++)
            {
                if (bossColliders[i] != null)
                {
                    bossColliders[i].enabled =
                        colliderStates[i];
                }
            }
        }

        if (rb != null)
        {
            rb.simulated =
                previousRigidbodySimulated;

            rb.linearVelocity =
                Vector2.zero;
        }
    }

    private void CancelSoulCharge()
    {
        if (activeSoulCharge == null)
        {
            return;
        }

        UndeadBossSoulCharge charge =
            activeSoulCharge.GetComponent<
                UndeadBossSoulCharge
            >();

        if (charge != null)
        {
            charge.CancelWithoutCallback();
        }
        else
        {
            Destroy(
                activeSoulCharge
            );
        }

        activeSoulCharge = null;

        RestoreBossForm();
    }

    // =========================================================
    // CLONE
    // =========================================================

    private void SpawnClones()
    {
        if (currentPhase != 3 ||
            clonePrefab == null)
        {
            return;
        }

        ClearClones();

        for (int i = 0;
             i < cloneCount;
             i++)
        {
            int rank =
                i / 2 + 1;

            float direction =
                i % 2 == 0
                    ? -1f
                    : 1f;

            float offset =
                direction *
                cloneSpacing *
                rank;

            Vector3 spawn =
                transform.position;

            spawn.x +=
                offset;

            GameObject obj =
                Instantiate(
                    clonePrefab,
                    spawn,
                    transform.rotation
                );

            UndeadBossClone clone =
                obj.GetComponent<
                    UndeadBossClone
                >();

            if (clone == null)
            {
                Destroy(obj);

                continue;
            }

            clone.Setup(
                this,
                player,
                offset,
                currentPhase,
                cloneLifetime
            );

            clones.Add(
                clone
            );
        }
    }

    private void NotifyClones()
    {
        if (currentPhase != 3)
        {
            return;
        }

        for (int i =
                 clones.Count - 1;
             i >= 0;
             i--)
        {
            if (clones[i] == null)
            {
                clones.RemoveAt(i);

                continue;
            }

            clones[i].MirrorAction(
                currentAction,
                currentPhase,
                player
            );
        }
    }

    private void ClearClones()
    {
        foreach (
            UndeadBossClone clone
            in clones)
        {
            if (clone != null)
            {
                Destroy(
                    clone.gameObject
                );
            }
        }

        clones.Clear();
    }

    // =========================================================
    // ACTION END
    // =========================================================

    public void HandleActionEnd()
    {
        if (currentAction ==
                UndeadAction.SummonPhase1 ||
            currentAction ==
                UndeadAction.SummonPhase2 ||
            currentAction ==
                UndeadAction.SoulCharge ||
            currentAction ==
                UndeadAction.CloneSkill)
        {
            return;
        }

        if (currentAction ==
                UndeadAction.NormalAttack ||
            currentAction ==
                UndeadAction.TeleportSlash)
        {
            FinishAction();
        }
    }

    private void FinishAction()
    {
        StopFailsafe();

        if (teleportAttackCoroutine != null)
        {
            StopCoroutine(
                teleportAttackCoroutine
            );

            teleportAttackCoroutine = null;
        }

        animator.speed = 1f;

        currentAction =
            UndeadAction.None;

        isBusy = false;

        nextNormalAttackTime =
            Time.time +
            normalAttackCooldown;
    }

    // =========================================================
    // DAMAGE MULTIPLIER
    // =========================================================

    private float GetDamageMultiplier()
    {
        if (currentPhase == 1)
        {
            return 1f;
        }

        if (currentPhase == 2)
        {
            return 2f;
        }

        return 3f;
    }

    // =========================================================
    // FAILSAFE
    // =========================================================

    private void StartFailsafe(
        float duration)
    {
        StopFailsafe();

        failsafeCoroutine =
            StartCoroutine(
                FailsafeRoutine(
                    currentAction,
                    duration
                )
            );
    }

    private IEnumerator FailsafeRoutine(
        UndeadAction expectedAction,
        float duration)
    {
        yield return
            new WaitForSeconds(
                duration
            );

        if (currentAction !=
            expectedAction)
        {
            yield break;
        }

        failsafeCoroutine = null;

        if (expectedAction ==
            UndeadAction.SoulCharge)
        {
            CancelSoulCharge();
        }

        animator.speed = 1f;

        PlayIdle();

        currentAction =
            UndeadAction.None;

        isBusy = false;

        Debug.LogWarning(
            $"[UNDEAD] Action {expectedAction} timeout."
        );
    }

    private void StopFailsafe()
    {
        if (failsafeCoroutine == null)
        {
            return;
        }

        StopCoroutine(
            failsafeCoroutine
        );

        failsafeCoroutine = null;
    }

    // =========================================================
    // PHASE
    // =========================================================

    public void OnPhaseTransitionStart()
    {
        isChangingPhase = true;

        isBusy = true;

        StopAllCoroutines();

        failsafeCoroutine = null;

        summonCoroutine = null;

        teleportAttackCoroutine = null;

        CancelSoulCharge();

        ClearClones();

        StopMoving();

        animator.speed = 1f;

        animator.Play(
            phaseReviveStateName,
            0,
            0f
        );
    }

    public void OnPhaseChanged(
        int newPhase)
    {
        currentPhase =
            Mathf.Clamp(
                newPhase,
                1,
                3
            );

        if (combat != null)
        {
            combat.SetDamageMultiplier(
                GetDamageMultiplier()
            );
        }

        animator.speed = 1f;

        PlayIdle();

        isChangingPhase = false;

        isBusy = false;

        currentAction =
            UndeadAction.None;

        ResetSkillCooldowns();

        nextNormalAttackTime =
            Time.time + 1f;

        nextSkillDecisionTime =
            Time.time + 2f;

        Debug.Log(
            $"[UNDEAD] PHASE {currentPhase}"
        );
    }

    // =========================================================
    // IDLE
    // =========================================================

    private void PlayIdle()
    {
        if (animator == null)
        {
            return;
        }

        animator.Play(
            idleStateName,
            0,
            0f
        );
    }

    // =========================================================
    // DEATH
    // =========================================================

    public void FinalDeath()
    {
        if (isDead)
        {
            return;
        }

        isDead = true;

        isBusy = true;

        bossActivated = false;

        StopAllCoroutines();

        CancelSoulCharge();

        ClearClones();

        StopMoving();

        animator.speed = 1f;

        animator.SetTrigger(
            deathTrigger
        );
    }
}