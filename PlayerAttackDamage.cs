using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Quản lý damage:
/// - Đánh thường: không knockback.
/// - Attack Air: AOE và knockback EnemyBase.
/// - Nhận hệ số damage từ hệ thống Food Buff.
/// - Hỗ trợ UndeadBossHealth riêng, không ảnh hưởng EnemyBase.
///
/// Steak và Wine không sửa trực tiếp damage gốc.
/// PlayerFoodBuffs sẽ tính hệ số tổng rồi gọi:
///     SetFoodDamageMultiplier(multiplier);
/// </summary>
public class PlayerAttackDamage : MonoBehaviour
{
    [Header("===== ĐÁNH THƯỜNG =====")]

    [Tooltip("Điểm trung tâm vùng đánh thường.")]
    [SerializeField] private Transform attackPoint;

    [Tooltip("Bán kính vùng đánh thường.")]
    [SerializeField] private float attackRadius = 0.8f;

    [Tooltip("Damage gốc của đánh thường.")]
    [SerializeField] private int normalAttackDamage = 10;


    [Header("===== ATTACK AIR AOE =====")]

    [Tooltip("Điểm trung tâm AOE, nên đặt gần chân Player.")]
    [SerializeField] private Transform slamAOEPoint;

    [Tooltip("Bán kính Attack Air AOE.")]
    [SerializeField] private float slamAOERadius = 1.2f;

    [Tooltip("Damage gốc của Attack Air.")]
    [SerializeField] private int slamAOEDamage = 15;


    [Header("===== ATTACK AIR KNOCKBACK =====")]

    [Tooltip("Khoảng cách/tốc độ đẩy ngang của Enemy.")]
    [SerializeField] private float slamKnockbackForceX = 5f;

    [Tooltip("Lực hất nhẹ Enemy lên trên.")]
    [SerializeField] private float slamKnockbackForceY = 1.5f;

    [Tooltip("Thời gian Enemy bị đẩy.")]
    [SerializeField] private float slamKnockbackDuration = 0.2f;


    [Header("===== FOOD DAMAGE BUFF =====")]

    [Tooltip(
        "Hệ số damage hiện tại do Food cung cấp. " +
        "1 = damage gốc, 1.01 = tăng 1%, 1.25 = tăng 25%."
    )]
    [SerializeField, Min(0f)]
    private float foodDamageMultiplier = 1f;


    [Header("===== LAYER =====")]

    [Tooltip(
        "Layer của Enemy. " +
        "Phải bao gồm cả Layer của Undead Boss."
    )]
    [SerializeField] private LayerMask enemyLayer;


    // =========================================================
    // ENEMY ĐÃ TRÚNG - NORMAL ATTACK
    // =========================================================

    private readonly HashSet<EnemyBase> enemiesHitThisAttack =
        new HashSet<EnemyBase>();

    private readonly HashSet<UndeadBossHealth> undeadHitThisAttack =
        new HashSet<UndeadBossHealth>();


    // =========================================================
    // ENEMY ĐÃ TRÚNG - SLAM
    // =========================================================

    private readonly HashSet<EnemyBase> enemiesHitThisSlam =
        new HashSet<EnemyBase>();

    private readonly HashSet<UndeadBossHealth> undeadHitThisSlam =
        new HashSet<UndeadBossHealth>();


    private bool normalDamageUsed;
    private bool slamDamageUsed;


    // =========================================================
    // PUBLIC DAMAGE INFO
    // =========================================================

    public int BaseNormalAttackDamage =>
        normalAttackDamage;

    public int BaseSlamDamage =>
        slamAOEDamage;

    public float FoodDamageMultiplier =>
        foodDamageMultiplier;

    public int CurrentNormalAttackDamage =>
        CalculateFinalDamage(normalAttackDamage);

    public int CurrentSlamDamage =>
        CalculateFinalDamage(slamAOEDamage);


    // =========================================================
    // ĐÁNH THƯỜNG — KHÔNG ĐẨY LÙI
    // =========================================================

    /// <summary>
    /// Bắt đầu một lượt đánh mới.
    /// PlayerMovement gọi hàm này trước khi chạy animation Attack.
    /// </summary>
    public void BeginAttack()
    {
        enemiesHitThisAttack.Clear();
        undeadHitThisAttack.Clear();

        normalDamageUsed = false;
    }


    /// <summary>
    /// Gọi bằng Animation Event tại frame chạm Enemy.
    /// </summary>
    public void AnimationEvent_DealNormalAttackDamage()
    {
        if (normalDamageUsed)
        {
            return;
        }

        normalDamageUsed = true;

        if (attackPoint == null)
        {
            Debug.LogWarning(
                "PlayerAttackDamage: Chưa gán Attack Point.",
                gameObject
            );

            return;
        }

        Collider2D[] hitColliders =
            Physics2D.OverlapCircleAll(
                attackPoint.position,
                attackRadius,
                enemyLayer
            );

        int finalDamage =
            CalculateFinalDamage(
                normalAttackDamage
            );

        foreach (Collider2D hitCollider in hitColliders)
        {
            if (hitCollider == null)
            {
                continue;
            }

            // =================================================
            // ENEMYBASE CŨ
            // =================================================

            EnemyBase enemy =
                hitCollider.GetComponentInParent<EnemyBase>();

            if (enemy != null)
            {
                if (enemy.IsDead())
                {
                    continue;
                }

                if (!enemiesHitThisAttack.Add(enemy))
                {
                    continue;
                }

                /*
                 * GIỮ NGUYÊN logic EnemyBase cũ.
                 */
                enemy.TakeDamage(
                    finalDamage,
                    transform.position
                );

                continue;
            }


            // =================================================
            // UNDEAD BOSS RIÊNG
            // =================================================

            UndeadBossHealth undead =
                hitCollider.GetComponentInParent<
                    UndeadBossHealth
                >();

            if (undead == null ||
                undead.IsDead)
            {
                continue;
            }

            /*
             * Boss có nhiều Collider cũng chỉ
             * nhận damage một lần trong một đòn.
             */
            if (!undeadHitThisAttack.Add(undead))
            {
                continue;
            }

            /*
             * J là đánh thường.
             *
             * KHÔNG gọi TakeSkillDamage().
             * Vì vậy Phase 3 không được né J.
             */
            undead.TakeDamage(
                finalDamage,
                transform.position
            );
        }
    }


    /// <summary>
    /// Gọi bằng Animation Event ở cuối animation Attack.
    /// </summary>
    public void AnimationEvent_EndNormalAttack()
    {
        normalDamageUsed = false;

        enemiesHitThisAttack.Clear();
        undeadHitThisAttack.Clear();
    }


    // =========================================================
    // ATTACK AIR — AOE VÀ ĐẨY LÙI
    // =========================================================

    /// <summary>
    /// Bắt đầu một lượt Attack Air mới.
    /// </summary>
    public void BeginSlamAttack()
    {
        enemiesHitThisSlam.Clear();
        undeadHitThisSlam.Clear();

        slamDamageUsed = false;
    }


    /// <summary>
    /// Gây AOE khi Player chạm đất.
    /// </summary>
    public void DealSlamAOEDamage()
    {
        if (slamDamageUsed)
        {
            return;
        }

        slamDamageUsed = true;

        Vector2 aoeCenter =
            slamAOEPoint != null
                ? slamAOEPoint.position
                : transform.position;

        Collider2D[] hitColliders =
            Physics2D.OverlapCircleAll(
                aoeCenter,
                slamAOERadius,
                enemyLayer
            );

        int finalDamage =
            CalculateFinalDamage(
                slamAOEDamage
            );

        foreach (Collider2D hitCollider in hitColliders)
        {
            if (hitCollider == null)
            {
                continue;
            }

            // =================================================
            // ENEMYBASE CŨ
            // =================================================

            EnemyBase enemy =
                hitCollider.GetComponentInParent<EnemyBase>();

            if (enemy != null)
            {
                if (enemy.IsDead())
                {
                    continue;
                }

                if (!enemiesHitThisSlam.Add(enemy))
                {
                    continue;
                }

                // Gây damage trước.
                enemy.TakeDamage(
                    finalDamage
                );

                /*
                 * GIỮ NGUYÊN knockback EnemyBase cũ.
                 */
                if (!enemy.IsDead())
                {
                    enemy.ApplySlamKnockback(
                        aoeCenter,
                        slamKnockbackForceX,
                        slamKnockbackForceY,
                        slamKnockbackDuration
                    );
                }

                continue;
            }


            // =================================================
            // UNDEAD BOSS
            // =================================================

            UndeadBossHealth undead =
                hitCollider.GetComponentInParent<
                    UndeadBossHealth
                >();

            if (undead == null ||
                undead.IsDead)
            {
                continue;
            }

            if (!undeadHitThisSlam.Add(undead))
            {
                continue;
            }

            /*
             * Attack Air không phải Skill K/J+K.
             * Không kích hoạt khả năng né Phase 3.
             *
             * Không knockback Undead Boss.
             */
            undead.TakeDamage(
                finalDamage,
                transform.position
            );
        }
    }


    /// <summary>
    /// Có thể gọi bằng Animation Event nếu animation Slam cần nó.
    /// </summary>
    public void AnimationEvent_DealSlamAOEDamage()
    {
        DealSlamAOEDamage();
    }


    // =========================================================
    // DAMAGE BUFF TỪ FOOD
    // =========================================================

    /// <summary>
    /// Đặt hệ số damage tổng do Food cung cấp.
    ///
    /// 1f    = damage gốc.
    /// 1.01f = tăng 1%.
    /// 1.25f = tăng 25%.
    /// </summary>
    public void SetFoodDamageMultiplier(float multiplier)
    {
        foodDamageMultiplier =
            Mathf.Max(
                0f,
                multiplier
            );
    }


    /// <summary>
    /// Xóa toàn bộ damage buff từ Food.
    /// </summary>
    public void ResetFoodDamageBuff()
    {
        foodDamageMultiplier = 1f;
    }


    /// <summary>
    /// Tính damage cuối cùng sau buff.
    /// </summary>
    public int CalculateFinalDamage(int baseDamage)
    {
        if (baseDamage <= 0)
        {
            return 0;
        }

        float calculatedDamage =
            baseDamage *
            foodDamageMultiplier;

        return Mathf.Max(
            1,
            Mathf.RoundToInt(
                calculatedDamage
            )
        );
    }


    // =========================================================
    // GIZMOS
    // =========================================================

    private void OnDrawGizmosSelected()
    {
        if (attackPoint != null)
        {
            Gizmos.DrawWireSphere(
                attackPoint.position,
                attackRadius
            );
        }

        Vector3 slamCenter =
            slamAOEPoint != null
                ? slamAOEPoint.position
                : transform.position;

        Gizmos.DrawWireSphere(
            slamCenter,
            slamAOERadius
        );
    }
}