using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Skill lốc xoáy:
/// - Bay ra phía trước.
/// - Quay lại vị trí được tạo ra.
/// - Gây damage một lần lúc bay ra.
/// - Có thể gây damage thêm một lần lúc quay về.
/// - Không biến mất khi chạm enemy.
/// - Hỗ trợ Undead Boss riêng.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(Collider2D))]
[RequireComponent(typeof(Rigidbody2D))]
public class ReturningSkill : MonoBehaviour
{
    [Header("===== BAY RA PHÍA TRƯỚC =====")]

    [Tooltip("Tốc độ skill bay ra.")]
    [SerializeField] private float moveSpeed = 12f;

    [Tooltip("Khoảng cách tối đa skill bay được.")]
    [SerializeField] private float maxDistance = 5f;


    [Header("===== BAY TRỞ VỀ VỊ TRÍ SPAWN =====")]

    [Tooltip("Tốc độ skill bay trở về.")]
    [SerializeField] private float returnSpeed = 15f;

    [Tooltip("Khoảng cách đủ gần vị trí spawn để skill biến mất.")]
    [SerializeField] private float disappearDistance = 0.2f;


    [Header("===== SÁT THƯƠNG =====")]

    [Tooltip("Sát thương Skill K gây ra cho enemy.")]
    [SerializeField] private int skillDamage = 20;

    [Tooltip(
        "Layer của Enemy và Undead Boss."
    )]
    [SerializeField] private LayerMask enemyLayer;

    [Tooltip(
        "Bật để skill tiếp tục gây sát thương " +
        "trong quá trình bay trở về."
    )]
    [SerializeField] private bool damageWhileReturning = true;


    [Header("===== HƯỚNG SPRITE =====")]

    [Tooltip("Bật nếu sprite gốc của skill nhìn sang phải.")]
    [SerializeField] private bool spriteFacesRight = true;


    private SpriteRenderer skillSprite;
    private Collider2D skillCollider;
    private Rigidbody2D skillRb;

    // Vị trí skill được tạo ra.
    private Vector3 spawnPosition;

    // Vị trí xa nhất skill bay tới.
    private Vector3 targetPosition;

    private bool skillStarted;
    private bool returningToSpawn;


    // =========================================================
    // ENEMYBASE ĐÃ TRÚNG
    // =========================================================

    /*
     * Enemy đã trúng lúc skill bay ra.
     * Mỗi Enemy chỉ nhận damage một lần trong lượt đi.
     */
    private readonly HashSet<EnemyBase>
        damagedEnemiesGoingOut =
            new HashSet<EnemyBase>();

    /*
     * Enemy đã trúng lúc skill quay về.
     */
    private readonly HashSet<EnemyBase>
        damagedEnemiesReturning =
            new HashSet<EnemyBase>();


    // =========================================================
    // UNDEAD ĐÃ TRÚNG
    // =========================================================

    /*
     * Tách HashSet riêng để Boss có nhiều Collider
     * cũng chỉ bị kiểm tra damage một lần/lượt.
     */
    private readonly HashSet<UndeadBossHealth>
        damagedUndeadGoingOut =
            new HashSet<UndeadBossHealth>();

    private readonly HashSet<UndeadBossHealth>
        damagedUndeadReturning =
            new HashSet<UndeadBossHealth>();


    private void Awake()
    {
        skillSprite =
            GetComponent<SpriteRenderer>();

        skillCollider =
            GetComponent<Collider2D>();

        skillRb =
            GetComponent<Rigidbody2D>();

        // Collider skill phải là Trigger.
        skillCollider.isTrigger = true;

        // Skill được di chuyển bằng Transform.
        skillRb.gravityScale = 0f;
        skillRb.freezeRotation = true;
    }


    private void Update()
    {
        if (!skillStarted)
        {
            return;
        }

        if (returningToSpawn)
        {
            ReturnToSpawnPosition();
        }
        else
        {
            MoveForward();
        }
    }


    /// <summary>
    /// Được PlayerSkill gọi khi tạo skill.
    /// </summary>
    public void StartSkill(
        Transform playerTransform,
        float direction)
    {
        spawnPosition =
            transform.position;

        direction =
            direction < 0f
                ? -1f
                : 1f;

        targetPosition =
            spawnPosition +
            Vector3.right *
            direction *
            maxDistance;

        SetSkillDirection(direction);

        // Làm sạch dữ liệu lượt skill mới.
        damagedEnemiesGoingOut.Clear();
        damagedEnemiesReturning.Clear();

        damagedUndeadGoingOut.Clear();
        damagedUndeadReturning.Clear();

        returningToSpawn = false;
        skillStarted = true;
    }


    // =========================================================
    // BAY RA
    // =========================================================

    private void MoveForward()
    {
        transform.position =
            Vector3.MoveTowards(
                transform.position,
                targetPosition,
                moveSpeed *
                Time.deltaTime
            );

        float distanceToTarget =
            Vector3.Distance(
                transform.position,
                targetPosition
            );

        if (distanceToTarget <= 0.01f)
        {
            BeginReturning();
        }
    }


    private void BeginReturning()
    {
        returningToSpawn = true;

        /*
         * Enemy từng bị đánh ở lượt đi
         * vẫn được nhận thêm damage ở lượt về.
         */
        damagedEnemiesReturning.Clear();
        damagedUndeadReturning.Clear();
    }


    // =========================================================
    // BAY VỀ
    // =========================================================

    private void ReturnToSpawnPosition()
    {
        transform.position =
            Vector3.MoveTowards(
                transform.position,
                spawnPosition,
                returnSpeed *
                Time.deltaTime
            );

        float distanceToSpawn =
            Vector3.Distance(
                transform.position,
                spawnPosition
            );

        if (distanceToSpawn <=
            disappearDistance)
        {
            Destroy(gameObject);
        }
    }


    // =========================================================
    // HƯỚNG SPRITE
    // =========================================================

    private void SetSkillDirection(float direction)
    {
        bool movingLeft =
            direction < 0f;

        if (spriteFacesRight)
        {
            skillSprite.flipX =
                movingLeft;
        }
        else
        {
            skillSprite.flipX =
                !movingLeft;
        }
    }


    // =========================================================
    // COLLISION DAMAGE
    // =========================================================

    private void OnTriggerEnter2D(
        Collider2D other)
    {
        TryDamageEnemy(other);
    }


    private void OnTriggerStay2D(
        Collider2D other)
    {
        /*
         * Hỗ trợ trường hợp skill spawn bên trong collider
         * hoặc di chuyển nhanh.
         *
         * HashSet ngăn damage liên tục.
         */
        TryDamageEnemy(other);
    }


    private void TryDamageEnemy(
        Collider2D other)
    {
        if (!skillStarted)
        {
            return;
        }

        if (other == null)
        {
            return;
        }

        if (!IsInEnemyLayer(
                other.gameObject.layer))
        {
            return;
        }


        // =====================================================
        // ENEMYBASE CŨ
        // =====================================================

        EnemyBase enemy =
            other.GetComponentInParent<EnemyBase>();

        if (enemy != null)
        {
            if (enemy.IsDead())
            {
                return;
            }

            if (returningToSpawn)
            {
                TryDamageWhileReturning(
                    enemy
                );
            }
            else
            {
                TryDamageWhileGoingOut(
                    enemy
                );
            }

            return;
        }


        // =====================================================
        // UNDEAD BOSS RIÊNG
        // =====================================================

        UndeadBossHealth undead =
            other.GetComponentInParent<
                UndeadBossHealth
            >();

        if (undead == null ||
            undead.IsDead)
        {
            return;
        }

        if (returningToSpawn)
        {
            TryDamageUndeadWhileReturning(
                undead
            );
        }
        else
        {
            TryDamageUndeadWhileGoingOut(
                undead
            );
        }
    }


    // =========================================================
    // ENEMYBASE - LƯỢT ĐI
    // =========================================================

    private void TryDamageWhileGoingOut(
        EnemyBase enemy)
    {
        if (!damagedEnemiesGoingOut.Add(enemy))
        {
            return;
        }

        /*
         * GIỮ NGUYÊN logic EnemyBase.
         */
        enemy.TakeDamage(
            skillDamage,
            transform.position
        );

        Debug.Log(
            "Skill K bay ra gây " +
            skillDamage +
            " damage cho " +
            enemy.name
        );
    }


    // =========================================================
    // ENEMYBASE - LƯỢT VỀ
    // =========================================================

    private void TryDamageWhileReturning(
        EnemyBase enemy)
    {
        if (!damageWhileReturning)
        {
            return;
        }

        if (!damagedEnemiesReturning.Add(enemy))
        {
            return;
        }

        /*
         * GIỮ NGUYÊN code cũ:
         * lượt về dùng TakeDamage(int).
         */
        enemy.TakeDamage(
            skillDamage
        );

        Debug.Log(
            "Skill K quay về gây " +
            skillDamage +
            " damage cho " +
            enemy.name
        );
    }


    // =========================================================
    // UNDEAD - LƯỢT ĐI
    // =========================================================

    private void TryDamageUndeadWhileGoingOut(
        UndeadBossHealth undead)
    {
        /*
         * Add vào HashSet TRƯỚC khi roll né.
         *
         * Nếu Boss né thành công,
         * OnTriggerStay cũng không được roll lại liên tục.
         */
        if (!damagedUndeadGoingOut.Add(undead))
        {
            return;
        }

        /*
         * Đây là Skill K.
         *
         * Phase 1/2:
         * → nhận damage.
         *
         * Phase 3:
         * → có thể roll né.
         */
        undead.TakeSkillDamage(
            skillDamage,
            transform.position
        );

        Debug.Log(
            "Skill K lượt đi chạm Undead Boss."
        );
    }


    // =========================================================
    // UNDEAD - LƯỢT VỀ
    // =========================================================

    private void TryDamageUndeadWhileReturning(
        UndeadBossHealth undead)
    {
        if (!damageWhileReturning)
        {
            return;
        }

        if (!damagedUndeadReturning.Add(undead))
        {
            return;
        }

        /*
         * Lượt về là một hit riêng.
         * Boss Phase 3 có thể roll né lại
         * nếu cooldown né đã kết thúc.
         */
        undead.TakeSkillDamage(
            skillDamage,
            transform.position
        );

        Debug.Log(
            "Skill K lượt về chạm Undead Boss."
        );
    }


    // =========================================================
    // LAYER
    // =========================================================

    private bool IsInEnemyLayer(
        int objectLayer)
    {
        return (
            enemyLayer.value &
            (1 << objectLayer)
        ) != 0;
    }
}