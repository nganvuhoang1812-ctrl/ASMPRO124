using System.Collections;
using UnityEngine;

/// <summary>
/// Clone của Undead Phase 3.
///
/// Clone mirror:
/// - Attack.
/// - Teleport.
/// - Soul P1.
/// - Rain Soul P2.
///
/// Clone KHÔNG thực hiện SoulCharge.
/// Clone KHÔNG tạo thêm Clone.
/// </summary>
[RequireComponent(typeof(Animator))]
public class UndeadBossClone : MonoBehaviour
{
    [Header("===== COMPONENT =====")]

    [SerializeField]
    private UndeadBossCombat combat;

    [SerializeField]
    private Transform summonPoint;

    // =========================================================
    // FOLLOW
    // =========================================================

    [Header("===== FOLLOW =====")]

    [SerializeField]
    private float followSpeed = 10f;

    // =========================================================
    // TELEPORT
    // =========================================================

    [Header("===== TELEPORT =====")]

    [SerializeField]
    private float teleportBehindDistance = 1.6f;

    [SerializeField]
    private float teleportAttackDelay = 0.4f;

    // =========================================================
    // PHASE 1 SOUL
    // =========================================================

    [Header("===== PHASE 1 SOUL =====")]

    [SerializeField]
    private GameObject soulPrefab;

    [SerializeField]
    private int baseSoulDamage = 10;

    [SerializeField]
    private int soulCount = 5;

    [SerializeField]
    private float soulInterval = 0.2f;

    [SerializeField]
    private float soulSpeed = 6f;

    [SerializeField]
    private float soulLifetime = 6f;

    [SerializeField]
    private float soulArrivalRadius = 0.6f;

    // =========================================================
    // PHASE 2 RAIN
    // =========================================================

    [Header("===== PHASE 2 RAIN SOUL =====")]

    [SerializeField]
    private GameObject rainSoulPrefab;

    [SerializeField]
    private int rainCount = 10;

    [SerializeField]
    private float rainSpawnHeight = 7f;

    [SerializeField]
    private float rainInterval = 0.15f;

    [SerializeField]
    private float rainFallSpeed = 12f;

    [SerializeField]
    private int rainBaseDamage = 10;

    [SerializeField]
    private float rainLifetime = 6f;

    [SerializeField]
    private LayerMask groundLayer;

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
    private string attackTrigger =
        "Attack";

    [SerializeField]
    private string teleportTrigger =
        "Teleport";

    [SerializeField]
    private string summonTrigger =
        "Summon";

    // =========================================================
    // SPRITE
    // =========================================================

    [Header("===== SPRITE =====")]

    [SerializeField]
    private bool spriteFacesRight = true;

    // =========================================================
    // PRIVATE
    // =========================================================

    private Animator animator;

    private Rigidbody2D rb;

    private UndeadBossController leader;

    private Transform player;

    private float formationOffset;

    private int currentPhase = 3;

    private bool busy;

    private UndeadBossController.UndeadAction
        currentAction =
            UndeadBossController.UndeadAction.None;

    private Coroutine summonCoroutine;

    private Coroutine teleportCoroutine;

    // =========================================================
    // UNITY
    // =========================================================

    private void Awake()
    {
        animator =
            GetComponent<Animator>();

        rb =
            GetComponent<Rigidbody2D>();

        if (combat == null)
        {
            combat =
                GetComponent<UndeadBossCombat>();
        }
    }

    private void Update()
    {
        if (leader == null)
        {
            Destroy(
                gameObject
            );

            return;
        }

        if (busy)
        {
            return;
        }

        Vector3 target =
            leader.transform.position;

        target.x +=
            formationOffset;

        transform.position =
            Vector3.MoveTowards(
                transform.position,
                target,
                followSpeed *
                Time.deltaTime
            );

        FacePlayer();
    }

    // =========================================================
    // SETUP
    // =========================================================

    public void Setup(
        UndeadBossController newLeader,
        Transform targetPlayer,
        float offset,
        int phase,
        float lifetime)
    {
        leader =
            newLeader;

        player =
            targetPlayer;

        formationOffset =
            offset;

        currentPhase =
            phase;

        if (combat != null)
        {
            combat.SetDamageMultiplier(
                currentPhase
            );
        }

        if (lifetime > 0f)
        {
            Destroy(
                gameObject,
                lifetime
            );
        }

        FacePlayer();
    }

    // =========================================================
    // MIRROR
    // =========================================================

    public void MirrorAction(
        UndeadBossController.UndeadAction action,
        int phase,
        Transform targetPlayer)
    {
        if (busy)
        {
            return;
        }

        currentPhase =
            phase;

        player =
            targetPlayer;

        /*
         * Boss thật SoulCharge.
         * Clone không thực hiện.
         */
        if (action ==
            UndeadBossController
                .UndeadAction.SoulCharge)
        {
            return;
        }

        /*
         * Boss đang tạo Clone.
         * Clone cũ không tạo Clone tiếp.
         */
        if (action ==
            UndeadBossController
                .UndeadAction.CloneSkill)
        {
            return;
        }

        currentAction =
            action;

        busy = true;

        if (combat != null)
        {
            combat.SetDamageMultiplier(
                phase
            );
        }

        FacePlayer();

        switch (action)
        {
            case UndeadBossController
                .UndeadAction.NormalAttack:

                animator.speed = 1f;

                animator.SetTrigger(
                    attackTrigger
                );

                break;

            case UndeadBossController
                .UndeadAction.TeleportSlash:

                animator.speed = 1f;

                animator.SetTrigger(
                    teleportTrigger
                );

                break;

            case UndeadBossController
                .UndeadAction.SummonPhase1:

            case UndeadBossController
                .UndeadAction.SummonPhase2:

                animator.speed = 1f;

                animator.SetTrigger(
                    summonTrigger
                );

                break;

            default:

                FinishAction();

                break;
        }
    }

    // =========================================================
    // ATTACK
    // =========================================================

    public void HandleAttackHit()
    {
        if (combat == null)
        {
            return;
        }

        if (currentAction ==
            UndeadBossController
                .UndeadAction.NormalAttack)
        {
            combat.NormalAttackDamage();

            return;
        }

        if (currentAction ==
            UndeadBossController
                .UndeadAction.TeleportSlash)
        {
            combat.TeleportSlashDamage();
        }
    }

    // =========================================================
    // TELEPORT
    // =========================================================

    public void HandleTeleportNow()
    {
        if (player == null)
        {
            FinishAction();

            return;
        }

        if (currentAction !=
            UndeadBossController
                .UndeadAction.TeleportSlash)
        {
            return;
        }

        float side =
            Mathf.Sign(
                transform.position.x -
                player.position.x
            );

        if (Mathf.Approximately(
                side,
                0f))
        {
            side = 1f;
        }

        Vector3 position =
            transform.position;

        position.x =
            player.position.x -
            side *
            teleportBehindDistance;

        position.x +=
            formationOffset *
            0.2f;

        transform.position =
            position;

        if (rb != null)
        {
            rb.position =
                position;
        }

        FacePlayer();

        animator.speed = 0f;

        if (teleportCoroutine != null)
        {
            StopCoroutine(
                teleportCoroutine
            );
        }

        teleportCoroutine =
            StartCoroutine(
                DelayedAttack()
            );
    }

    private IEnumerator DelayedAttack()
    {
        yield return
            new WaitForSeconds(
                teleportAttackDelay
            );

        teleportCoroutine = null;

        if (currentAction !=
            UndeadBossController
                .UndeadAction.TeleportSlash)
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
    // SUMMON
    // =========================================================

    public void HandleSummonCast()
    {
        if (summonCoroutine != null)
        {
            return;
        }

        animator.speed = 0f;

        if (currentAction ==
            UndeadBossController
                .UndeadAction.SummonPhase1)
        {
            summonCoroutine =
                StartCoroutine(
                    SummonP1Routine()
                );

            return;
        }

        if (currentAction ==
            UndeadBossController
                .UndeadAction.SummonPhase2)
        {
            summonCoroutine =
                StartCoroutine(
                    RainSoulRoutine()
                );
        }
    }

    // =========================================================
    // P1 SOUL
    // =========================================================

    private IEnumerator SummonP1Routine()
    {
        for (int i = 0;
             i < soulCount;
             i++)
        {
            if (player == null)
            {
                break;
            }

            SpawnSoul();

            if (i <
                soulCount - 1)
            {
                yield return
                    new WaitForSeconds(
                        soulInterval
                    );
            }
        }

        summonCoroutine = null;

        PlayIdle();

        FinishAction();
    }

    private void SpawnSoul()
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

        soul.Initialize(
            player.position,
            soulSpeed,
            baseSoulDamage *
            currentPhase,
            1f,
            soulLifetime,
            soulArrivalRadius
        );
    }

    // =========================================================
    // P2 RAIN SOUL
    // =========================================================

    private IEnumerator RainSoulRoutine()
    {
        for (int i = 0;
             i < rainCount;
             i++)
        {
            if (player == null)
            {
                break;
            }

            SpawnRainSoulAtPlayer();

            if (i <
                rainCount - 1)
            {
                yield return
                    new WaitForSeconds(
                        rainInterval
                    );
            }
        }

        summonCoroutine = null;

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
         * Clone cũng cho Rain Soul rơi
         * trực tiếp tại vị trí Player hiện tại.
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

        rain.Initialize(
            rainFallSpeed,

            rainBaseDamage *
            currentPhase,

            groundLayer,

            rainLifetime
        );
    }

    // =========================================================
    // ACTION END
    // =========================================================

    public void HandleActionEnd()
    {
        if (currentAction ==
                UndeadBossController
                    .UndeadAction.SummonPhase1 ||
            currentAction ==
                UndeadBossController
                    .UndeadAction.SummonPhase2)
        {
            return;
        }

        FinishAction();
    }

    private void FinishAction()
    {
        if (teleportCoroutine != null)
        {
            StopCoroutine(
                teleportCoroutine
            );

            teleportCoroutine = null;
        }

        animator.speed = 1f;

        currentAction =
            UndeadBossController
                .UndeadAction.None;

        busy = false;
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

        animator.speed = 1f;

        animator.Play(
            idleStateName,
            0,
            0f
        );
    }

    // =========================================================
    // FACE PLAYER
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

        if (Mathf.Abs(difference) <
            0.05f)
        {
            return;
        }

        bool faceRight =
            difference > 0f;

        float x =
            Mathf.Abs(
                transform.localScale.x
            );

        bool positive =
            faceRight ==
            spriteFacesRight;

        Vector3 scale =
            transform.localScale;

        scale.x =
            positive
                ? x
                : -x;

        transform.localScale =
            scale;
    }
}