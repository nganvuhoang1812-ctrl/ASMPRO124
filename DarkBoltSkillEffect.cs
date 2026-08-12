using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

/// <summary>
/// Điều khiển Dark-Bolt mà không cần Animation Event.
///
/// - Tự đọc frame hiện tại của clip.
/// - Đến teleportDamageFrame thì teleport Player và gây AOE.
/// - Khi clip chạy hết thì tự kết thúc.
/// - Hỗ trợ Undead Boss Phase 3 né Skill J+K.
/// </summary>
[RequireComponent(typeof(Animator))]
public class DarkBoltSkillEffect : MonoBehaviour
{
    [Header("===== ANIMATOR =====")]

    [SerializeField] private Animator animator;

    [Tooltip("Layer animation của Dark-Bolt. Base Layer là 0.")]
    [SerializeField] private int animatorLayer = 0;

    [Tooltip(
        "Frame sẽ teleport Player và gây damage. " +
        "Trong hình của bạn có thể thử frame 49."
    )]
    [SerializeField] private int teleportDamageFrame = 49;

    [Tooltip(
        "Nếu bật, Skill tự kết thúc khi animation chạy đủ một lần."
    )]
    [SerializeField] private bool endWhenAnimationFinishes = true;

    [Tooltip(
        "Thời gian tối đa tồn tại để tránh Player bị kẹt."
    )]
    [SerializeField] private float maximumLifetime = 5f;


    [Header("===== ĐIỂM TELEPORT VÀ AOE =====")]

    [Tooltip(
        "Điểm Player xuất hiện. Để trống sẽ dùng tâm Dark-Bolt."
    )]
    [SerializeField] private Transform teleportPoint;

    [Tooltip(
        "Tâm vùng damage. Để trống sẽ dùng tâm Dark-Bolt."
    )]
    [SerializeField] private Transform aoePoint;


    [Header("===== DAMAGE AOE =====")]

    [SerializeField] private int damage = 30;

    [SerializeField] private float aoeRadius = 2f;

    [Tooltip(
        "Chọn các Layer Enemy, Boss và Undead Boss."
    )]
    [SerializeField] private LayerMask enemyLayer;


    [Header("===== ĐẨY LÙI =====")]

    [SerializeField] private float horizontalKnockback = 3f;

    [SerializeField] private float verticalKnockback = 1f;


    private PlayerComboSkill owner;

    private bool damageWasDealt;
    private bool skillEnded;

    private float lifeTimer;


    // =========================================================
    // INITIALIZE
    // =========================================================

    public void Initialize(
        PlayerComboSkill comboSkillOwner)
    {
        owner = comboSkillOwner;

        lifeTimer = 0f;

        damageWasDealt = false;
        skillEnded = false;
    }


    private void Awake()
    {
        if (animator == null)
        {
            animator =
                GetComponent<Animator>();
        }
    }


    // =========================================================
    // UPDATE
    // =========================================================

    private void Update()
    {
        if (skillEnded)
        {
            return;
        }

        lifeTimer +=
            Time.deltaTime;

        float currentFrame;
        float normalizedTime;

        bool hasAnimationInformation =
            TryGetAnimationInformation(
                out currentFrame,
                out normalizedTime
            );

        if (hasAnimationInformation)
        {
            if (!damageWasDealt &&
                currentFrame >=
                teleportDamageFrame)
            {
                ExecuteTeleportAndDamage();
            }

            if (endWhenAnimationFinishes &&
                normalizedTime >= 1f)
            {
                /*
                 * Nếu frame damage được đặt lớn hơn
                 * tổng số frame, vẫn teleport ở cuối
                 * để Player không bị kẹt vô hình.
                 */
                if (!damageWasDealt)
                {
                    ExecuteTeleportAndDamage();
                }

                EndSkill();

                return;
            }
        }

        if (lifeTimer >= maximumLifetime)
        {
            Debug.LogWarning(
                "Dark-Bolt vượt quá Maximum Lifetime. " +
                "Skill sẽ tự kết thúc để tránh Player bị kẹt."
            );

            if (!damageWasDealt)
            {
                ExecuteTeleportAndDamage();
            }

            EndSkill();
        }
    }


    // =========================================================
    // ANIMATION INFORMATION
    // =========================================================

    private bool TryGetAnimationInformation(
        out float currentFrame,
        out float normalizedTime)
    {
        currentFrame = 0f;
        normalizedTime = 0f;

        if (animator == null)
        {
            return false;
        }

        AnimatorClipInfo[] clipInfos =
            animator.GetCurrentAnimatorClipInfo(
                animatorLayer
            );

        if (clipInfos == null ||
            clipInfos.Length == 0 ||
            clipInfos[0].clip == null)
        {
            return false;
        }

        AnimationClip currentClip =
            clipInfos[0].clip;

        AnimatorStateInfo stateInfo =
            animator.GetCurrentAnimatorStateInfo(
                animatorLayer
            );

        normalizedTime =
            stateInfo.normalizedTime;

        float currentTime =
            normalizedTime *
            currentClip.length;

        currentFrame =
            currentTime *
            currentClip.frameRate;

        return true;
    }


    // =========================================================
    // TELEPORT + DAMAGE
    // =========================================================

    private void ExecuteTeleportAndDamage()
    {
        if (damageWasDealt)
        {
            return;
        }

        damageWasDealt = true;

        Vector2 teleportPosition =
            teleportPoint != null
                ? teleportPoint.position
                : transform.position;

        Vector2 damageCenter =
            aoePoint != null
                ? aoePoint.position
                : transform.position;

        if (owner != null)
        {
            owner.TeleportPlayerTo(
                teleportPosition
            );
        }

        DealAreaDamage(
            damageCenter
        );
    }


    // =========================================================
    // AOE DAMAGE
    // =========================================================

    private void DealAreaDamage(
        Vector2 damageCenter)
    {
        Collider2D[] hitColliders =
            Physics2D.OverlapCircleAll(
                damageCenter,
                aoeRadius,
                enemyLayer
            );

        /*
         * Tránh object có nhiều Collider
         * nhận damage nhiều lần.
         */
        HashSet<int> damagedObjects =
            new HashSet<int>();

        foreach (
            Collider2D hitCollider
            in hitColliders)
        {
            if (hitCollider == null)
            {
                continue;
            }


            // =================================================
            // UNDEAD BOSS - ƯU TIÊN KIỂM TRA TRƯỚC
            // =================================================

            UndeadBossHealth undead =
                hitCollider.GetComponentInParent<
                    UndeadBossHealth
                >();

            if (undead != null)
            {
                if (undead.IsDead)
                {
                    continue;
                }

                int undeadID =
                    undead.GetInstanceID();

                if (damagedObjects.Contains(
                        undeadID))
                {
                    continue;
                }

                damagedObjects.Add(
                    undeadID
                );

                /*
                 * J+K là SKILL.
                 *
                 * Phase 1/2:
                 * → nhận damage bình thường.
                 *
                 * Phase 3:
                 * → có tỉ lệ né.
                 */
                undead.TakeSkillDamage(
                    damage,
                    damageCenter
                );

                /*
                 * Không ApplyKnockback cho Undead.
                 *
                 * Nếu Boss vừa né bằng teleport mà vẫn
                 * bị AddForce thì sẽ phá cơ chế né.
                 */
                continue;
            }


            // =================================================
            // HỆ THỐNG ENEMY / BOSS CŨ
            // GIỮ NGUYÊN REFLECTION
            // =================================================

            MonoBehaviour damageReceiver;
            MethodInfo damageMethod;
            bool usesFloat;

            bool foundReceiver =
                TryFindDamageReceiver(
                    hitCollider,
                    out damageReceiver,
                    out damageMethod,
                    out usesFloat
                );

            if (!foundReceiver ||
                damageReceiver == null ||
                damageMethod == null)
            {
                continue;
            }

            int objectID =
                damageReceiver.GetInstanceID();

            if (damagedObjects.Contains(
                    objectID))
            {
                continue;
            }

            damagedObjects.Add(
                objectID
            );

            ApplyDamage(
                damageReceiver,
                damageMethod,
                usesFloat
            );

            ApplyKnockback(
                hitCollider,
                damageCenter
            );
        }
    }


    // =========================================================
    // DAMAGE RECEIVER CŨ
    // =========================================================

    /// <summary>
    /// Tự tìm:
    /// TakeDamage(int)
    /// hoặc TakeDamage(float)
    /// trên Enemy/Boss cũ.
    /// </summary>
    private bool TryFindDamageReceiver(
        Collider2D hitCollider,
        out MonoBehaviour receiver,
        out MethodInfo damageMethod,
        out bool usesFloat)
    {
        receiver = null;
        damageMethod = null;
        usesFloat = false;

        MonoBehaviour[] behaviours =
            hitCollider.GetComponentsInParent<
                MonoBehaviour
            >(true);

        BindingFlags flags =
            BindingFlags.Instance |
            BindingFlags.Public |
            BindingFlags.NonPublic;


        // =====================================================
        // TakeDamage(int)
        // =====================================================

        foreach (
            MonoBehaviour behaviour
            in behaviours)
        {
            if (behaviour == null)
            {
                continue;
            }

            MethodInfo method =
                behaviour.GetType().GetMethod(
                    "TakeDamage",
                    flags,
                    null,
                    new Type[]
                    {
                        typeof(int)
                    },
                    null
                );

            if (method == null)
            {
                continue;
            }

            receiver = behaviour;
            damageMethod = method;
            usesFloat = false;

            return true;
        }


        // =====================================================
        // TakeDamage(float)
        // =====================================================

        foreach (
            MonoBehaviour behaviour
            in behaviours)
        {
            if (behaviour == null)
            {
                continue;
            }

            MethodInfo method =
                behaviour.GetType().GetMethod(
                    "TakeDamage",
                    flags,
                    null,
                    new Type[]
                    {
                        typeof(float)
                    },
                    null
                );

            if (method == null)
            {
                continue;
            }

            receiver = behaviour;
            damageMethod = method;
            usesFloat = true;

            return true;
        }

        return false;
    }


    // =========================================================
    // APPLY DAMAGE CŨ
    // =========================================================

    private void ApplyDamage(
        MonoBehaviour receiver,
        MethodInfo damageMethod,
        bool usesFloat)
    {
        try
        {
            if (usesFloat)
            {
                damageMethod.Invoke(
                    receiver,
                    new object[]
                    {
                        (float)damage
                    }
                );
            }
            else
            {
                damageMethod.Invoke(
                    receiver,
                    new object[]
                    {
                        damage
                    }
                );
            }
        }
        catch (Exception exception)
        {
            Debug.LogError(
                $"Dark-Bolt không thể gây damage cho " +
                $"{receiver.name}.\n{exception}"
            );
        }
    }


    // =========================================================
    // KNOCKBACK CŨ
    // =========================================================

private void ApplyKnockback(
    Collider2D enemyCollider,
    Vector2 damageCenter
)
{
    if (enemyCollider == null)
    {
        return;
    }

    Rigidbody2D enemyRigidbody =
        enemyCollider.attachedRigidbody;

    if (enemyRigidbody == null)
    {
        enemyRigidbody =
            enemyCollider.GetComponentInParent<Rigidbody2D>();
    }

    if (enemyRigidbody == null)
    {
        return;
    }

    // Chỉ xử lý Rigidbody Dynamic.
    if (enemyRigidbody.bodyType != RigidbodyType2D.Dynamic)
    {
        return;
    }

    float direction =
        Mathf.Sign(
            enemyRigidbody.position.x -
            damageCenter.x
        );

    // Enemy nằm chính giữa skill.
    if (Mathf.Approximately(direction, 0f))
    {
        direction =
            owner != null
                ? owner.FacingDirection
                : 1f;
    }

    /*
     * CHỈ ĐẨY NGANG.
     *
     * Không dùng AddForce theo trục Y nữa
     * nên Enemy không bị Skill J+K hất lên trời.
     */
    float currentYVelocity =
        enemyRigidbody.linearVelocity.y;

    /*
     * Nếu Enemy đang có vận tốc bay lên do lần va chạm
     * cùng frame, xóa vận tốc hướng lên.
     *
     * Nếu Enemy đang rơi thì vẫn giữ vận tốc rơi.
     */
    if (currentYVelocity > 0f)
    {
        currentYVelocity = 0f;
    }

    enemyRigidbody.linearVelocity =
        new Vector2(
            direction * horizontalKnockback,
            currentYVelocity
        );
}


    // =========================================================
    // END SKILL
    // =========================================================

    private void EndSkill()
    {
        if (skillEnded)
        {
            return;
        }

        skillEnded = true;

        PlayerComboSkill savedOwner =
            owner;

        owner = null;

        if (savedOwner != null)
        {
            savedOwner.CompleteComboSkill(
                this
            );
        }

        Destroy(gameObject);
    }


    // =========================================================
    // DESTROY SAFETY
    // =========================================================

    private void OnDestroy()
    {
        if (skillEnded ||
            owner == null)
        {
            return;
        }

        PlayerComboSkill savedOwner =
            owner;

        owner = null;

        savedOwner.NotifyEffectDestroyed(
            this
        );
    }


    // =========================================================
    // GIZMOS
    // =========================================================

    private void OnDrawGizmosSelected()
    {
        Vector3 center =
            aoePoint != null
                ? aoePoint.position
                : transform.position;

        Gizmos.DrawWireSphere(
            center,
            aoeRadius
        );
    }
}