using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

/// <summary>
/// Skill tổ hợp K + L.
///
/// Chức năng:
/// - Nhấn K và L gần nhau trong khoảng input buffer.
/// - Player lao nhanh theo hướng đang nhìn.
/// - Chạy animation riêng của K+L.
/// - Tạo nhiều Lightning Effect phía sau đường lướt.
/// - Effect luôn được xoay nằm ngang dù asset gốc đang nằm dọc.
/// - Gây damage một lần cho mỗi mục tiêu trên toàn bộ đường lướt.
/// - Tích trữ tối đa 3 lần dùng.
/// - Mỗi lần dùng tiêu hao 1 charge.
/// - Mỗi charge đã dùng tự hồi lại sau 5 giây tính từ lần dùng đó.
/// </summary>
[DefaultExecutionOrder(-11000)]
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Animator))]
[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(PlayerMovement))]
public class PlayerDashComboSkillKL : MonoBehaviour
{
    [Header("===== PHÍM SỬ DỤNG =====")]

    [SerializeField] private KeyCode skillKey = KeyCode.K;
    [SerializeField] private KeyCode dashSkillKey = KeyCode.L;

    [Header("===== ĐỘ DỄ NHẬN TỔ HỢP K+L =====")]

    [Tooltip(
        "Khoảng thời gian cho phép giữa lần nhấn K và L. " +
        "Ví dụ 0.18 nghĩa là hai phím cách nhau tối đa 0.18 giây vẫn tính là K+L."
    )]
    [SerializeField, Range(0.05f, 0.35f)]
    private float comboInputWindow = 0.18f;

    [Header("===== TÍCH TRỮ VÀ HỒI CHARGE =====")]

    [Tooltip("Số lần K+L có thể tích trữ tối đa.")]
    [SerializeField, Min(1)]
    private int maxCharges = 3;

    [Tooltip(
        "Mỗi charge đã dùng sẽ tự hồi lại sau số giây này. " +
        "Ví dụ dùng từ 3/3 xuống 2/3 thì sau 5 giây trở lại 3/3."
    )]
    [SerializeField, Min(0.1f)]
    private float rechargeTime = 5f;

    [Header("===== LAO NHANH =====")]

    [Tooltip("Tốc độ lao của Player.")]
    [SerializeField, Min(0f)]
    private float dashSpeed = 24f;

    [Tooltip("Thời gian Player lao nhanh.")]
    [SerializeField, Min(0.01f)]
    private float dashDuration = 0.25f;

    [Tooltip(
        "Bật để Player xuyên qua Enemy trong lúc K+L. " +
        "Player vẫn va chạm Ground/Wall."
    )]
    [SerializeField]
    private bool ignoreEnemyCollisionDuringDash = true;

    [Header("===== ANIMATION PLAYER =====")]

    [SerializeField] private Animator animator;

    [Tooltip(
        "Tạo Parameter loại Trigger trong Animator với đúng tên này."
    )]
    [SerializeField]
    private string dashSkillTriggerName = "DashSkillKL";

    [Header("===== LIGHTNING EFFECT =====")]

    [Tooltip(
        "Prefab Lightning từ asset Aseprite. " +
        "Effect sẽ được tạo dọc theo đường Player vừa lướt."
    )]
    [SerializeField]
    private GameObject lightningEffectPrefab;

    [Tooltip(
        "Asset Lightning gốc của bạn đang nằm dọc. " +
        "Đặt Z = 90 để ép mọi effect được tạo ra nằm ngang."
    )]
    [SerializeField]
    private float effectHorizontalRotationZ = 90f;

    [Tooltip(
        "Khoảng thời gian giữa hai effect liên tiếp trên đường lướt."
    )]
    [SerializeField, Min(0.01f)]
    private float effectSpawnInterval = 0.06f;

    [Tooltip(
        "Effect nằm lùi lại phía sau Player bao nhiêu đơn vị."
    )]
    [SerializeField]
    private float effectBackOffset = 0.45f;

    [Tooltip("Điều chỉnh độ cao của effect so với Player.")]
    [SerializeField]
    private float effectYOffset = 0f;

    [Tooltip(
        "Thời gian tồn tại của mỗi effect. " +
        "Dùng Destroy theo thời gian nên không cần Animation Event."
    )]
    [SerializeField, Min(0.05f)]
    private float effectLifetime = 0.6f;

    [Tooltip(
        "Bật nếu Lightning sau khi xoay Z = 90 và Flip Y = false " +
        "đang hướng sang phải."
    )]
    [SerializeField]
    private bool effectFacesRightAfterRotation = true;

    [Header("===== DAMAGE TRÊN ĐƯỜNG LƯỚT =====")]

    [Tooltip("Damage gốc của Skill K+L.")]
    [SerializeField, Min(0)]
    private int baseDamage = 25;

    [Tooltip(
        "Chọn Layer Enemy và thêm Boss nếu Boss của bạn dùng Layer riêng."
    )]
    [SerializeField]
    private LayerMask damageLayer;

    [Tooltip("Chiều cao vùng damage dọc theo đường lướt.")]
    [SerializeField, Min(0.1f)]
    private float trailDamageHeight = 1.4f;

    [Tooltip(
        "Nới thêm chiều ngang vùng damage để không lọt Enemy giữa hai FixedUpdate."
    )]
    [SerializeField, Min(0f)]
    private float trailDamageExtraWidth = 0.4f;

    [Header("===== ÂM THANH =====")]

    [SerializeField] private AudioSource audioSource;

    [Tooltip("Âm thanh riêng của Skill K+L. Có thể để trống.")]
    [SerializeField] private AudioClip dashSkillSound;

    [SerializeField, Range(0f, 1f)]
    private float dashSkillVolume = 1f;

    [Header("===== COMPONENT PLAYER =====")]

    [SerializeField] private Rigidbody2D playerRigidbody;
    [SerializeField] private SpriteRenderer playerSprite;
    [SerializeField] private PlayerMovement playerMovement;
    [SerializeField] private PlayerAttackDamage playerAttackDamage;
    [SerializeField] private PlayerHealth playerHealth;

    private readonly HashSet<int> damagedTargetsThisDash =
        new HashSet<int>();

    /*
     * Mỗi phần tử là thời điểm một charge đã dùng sẽ hồi lại.
     * Ví dụ dùng 2 lần cách nhau 1 giây:
     * - charge 1 hồi sau 5 giây tính từ lần dùng 1
     * - charge 2 hồi sau 5 giây tính từ lần dùng 2
     */
    private readonly List<float> rechargeFinishTimes =
        new List<float>();

    private int currentCharges;

    private float lastSkillKeyPressedTime =
        float.NegativeInfinity;

    private float lastDashKeyPressedTime =
        float.NegativeInfinity;

    private float dashEndTime;
    private float nextEffectSpawnTime;

    private float dashDirection;
    private float originalGravityScale;

    private CollisionDetectionMode2D originalCollisionDetectionMode;

    private Vector2 lastDamagePosition;

    private bool isUsingSkill;

    private int comboConsumeVersion;
    private int comboConsumedFrame = -1;

    private int dashSkillTriggerHash;

    public bool IsUsingSkill => isUsingSkill;

    public int CurrentCharges => currentCharges;

    public int MaxCharges =>
        Mathf.Max(1, maxCharges);

    public float ComboInputWindow =>
        Mathf.Max(0f, comboInputWindow);

    public int ComboConsumeVersion =>
        comboConsumeVersion;

    public bool WasComboConsumedThisFrame =>
        comboConsumedFrame == Time.frameCount;

    private void Awake()
    {
        if (playerRigidbody == null)
        {
            playerRigidbody =
                GetComponent<Rigidbody2D>();
        }

        if (animator == null)
        {
            animator =
                GetComponent<Animator>();
        }

        if (playerSprite == null)
        {
            playerSprite =
                GetComponent<SpriteRenderer>();
        }

        if (playerMovement == null)
        {
            playerMovement =
                GetComponent<PlayerMovement>();
        }

        if (playerAttackDamage == null)
        {
            playerAttackDamage =
                GetComponent<PlayerAttackDamage>();
        }

        if (playerHealth == null)
        {
            playerHealth =
                GetComponent<PlayerHealth>();
        }

        if (audioSource == null)
        {
            audioSource =
                GetComponent<AudioSource>();
        }

        dashSkillTriggerHash =
            Animator.StringToHash(
                dashSkillTriggerName
            );

        maxCharges = Mathf.Max(1, maxCharges);
        currentCharges = maxCharges;
        rechargeFinishTimes.Clear();
    }

    private void Update()
    {
        RechargeFinishedCharges();

        /*
         * Nếu Player bị Hurt hoặc chết giữa lúc lao,
         * dừng Skill ngay để Health có quyền điều khiển.
         */
        if (isUsingSkill &&
            playerHealth != null &&
            (playerHealth.IsHurt ||
             playerHealth.IsDead))
        {
            EndDashSkill();
            return;
        }

        CheckComboInput();

        if (isUsingSkill &&
            Time.time >= dashEndTime)
        {
            EndDashSkill();
        }
    }

    private void FixedUpdate()
    {
        if (!isUsingSkill ||
            playerRigidbody == null ||
            !playerRigidbody.simulated)
        {
            return;
        }

        Vector2 currentPosition =
            playerRigidbody.position;

        /*
         * Quét toàn bộ đoạn Player đã đi qua giữa hai physics frame.
         * Enemy có nhiều Collider cũng chỉ nhận damage một lần.
         */
        DealDamageAlongSegment(
            lastDamagePosition,
            currentPosition
        );

        lastDamagePosition =
            currentPosition;

        if (Time.time >= nextEffectSpawnTime)
        {
            SpawnTrailEffect(currentPosition);

            nextEffectSpawnTime =
                Time.time + effectSpawnInterval;
        }

        /*
         * PlayerMovement đang bị khóa input,
         * nhưng không ghi đè Rigidbody trong K+L.
         * Vì vậy script này có toàn quyền giữ vận tốc lao.
         */
        playerRigidbody.linearVelocity =
            new Vector2(
                dashDirection * dashSpeed,
                0f
            );
    }

    private void CheckComboInput()
    {
        bool skillPressed =
            Input.GetKeyDown(skillKey);

        bool dashKeyPressed =
            Input.GetKeyDown(dashSkillKey);

        if (!skillPressed &&
            !dashKeyPressed)
        {
            return;
        }

        float currentInputTime =
            Time.unscaledTime;

        if (skillPressed)
        {
            lastSkillKeyPressedTime =
                currentInputTime;
        }

        if (dashKeyPressed)
        {
            lastDashKeyPressedTime =
                currentInputTime;
        }

        float timeBetweenKeys =
            Mathf.Abs(
                lastSkillKeyPressedTime -
                lastDashKeyPressedTime
            );

        if (timeBetweenKeys >
            ComboInputWindow)
        {
            return;
        }

        /*
         * Đã nhận K+L:
         * - Tiêu thụ phím K để PlayerSkill không tung K thường.
         * - Reset timestamp để một lần nhấn không bị dùng hai lần.
         */
        comboConsumeVersion++;
        comboConsumedFrame =
            Time.frameCount;

        lastSkillKeyPressedTime =
            float.NegativeInfinity;

        lastDashKeyPressedTime =
            float.NegativeInfinity;

        TryUseDashSkill();
    }

    private void TryUseDashSkill()
    {
        if (isUsingSkill)
        {
            return;
        }

        if (currentCharges <= 0)
        {
            Debug.Log(
                $"Skill K+L hết charge. " +
                $"Charge tiếp theo còn {GetNextChargeCooldownRemaining():F1} giây."
            );

            return;
        }

        if (playerMovement != null &&
            !playerMovement.CanStartSkillAction())
        {
            return;
        }

        if (playerHealth != null &&
            (playerHealth.IsHurt ||
             playerHealth.IsDead))
        {
            return;
        }

        if (playerRigidbody == null ||
            !playerRigidbody.simulated)
        {
            return;
        }

        ConsumeCharge();

        isUsingSkill = true;

        damagedTargetsThisDash.Clear();

        dashDirection =
            playerSprite != null &&
            playerSprite.flipX
                ? -1f
                : 1f;

        originalGravityScale =
            playerRigidbody.gravityScale;

        originalCollisionDetectionMode =
            playerRigidbody.collisionDetectionMode;

        playerRigidbody.gravityScale = 0f;

        /*
         * Continuous giúp hạn chế xuyên tường khi dashSpeed cao.
         */
        playerRigidbody.collisionDetectionMode =
            CollisionDetectionMode2D.Continuous;

        playerRigidbody.linearVelocity =
            new Vector2(
                dashDirection * dashSpeed,
                0f
            );

        lastDamagePosition =
            playerRigidbody.position;

        dashEndTime =
            Time.time + dashDuration;

        nextEffectSpawnTime =
            Time.time;

        if (playerMovement != null)
        {
            playerMovement
                .SetDashSkillKLMovementLocked(true);

            if (ignoreEnemyCollisionDuringDash)
            {
                playerMovement
                    .SetDashSkillKLEnemyCollisionIgnored(true);
            }
        }

        if (animator != null)
        {
            animator.ResetTrigger(
                dashSkillTriggerHash
            );

            animator.SetTrigger(
                dashSkillTriggerHash
            );
        }

        PlayDashSkillSound();

        /*
         * Tạo effect đầu tiên ngay vị trí bắt đầu
         * để đường lướt không bị trống ở phía sau.
         */
        SpawnTrailEffect(
            playerRigidbody.position
        );

        Debug.Log(
            $"Đã dùng Skill K+L. Charge còn lại: " +
            $"{currentCharges}/{MaxCharges}. " +
            $"Charge vừa dùng sẽ hồi sau {rechargeTime:F1} giây."
        );
    }

    private void EndDashSkill()
    {
        if (!isUsingSkill)
        {
            return;
        }

        if (playerRigidbody != null)
        {
            /*
             * Quét đoạn cuối trước khi kết thúc.
             */
            DealDamageAlongSegment(
                lastDamagePosition,
                playerRigidbody.position
            );

            SpawnTrailEffect(
                playerRigidbody.position
            );

            playerRigidbody.gravityScale =
                originalGravityScale;

            playerRigidbody.collisionDetectionMode =
                originalCollisionDetectionMode;

            playerRigidbody.linearVelocity =
                new Vector2(
                    0f,
                    playerRigidbody.linearVelocity.y
                );
        }

        if (playerMovement != null)
        {
            if (ignoreEnemyCollisionDuringDash)
            {
                playerMovement
                    .SetDashSkillKLEnemyCollisionIgnored(false);
            }

            playerMovement
                .SetDashSkillKLMovementLocked(false);
        }

        damagedTargetsThisDash.Clear();
        isUsingSkill = false;
    }

    private void ConsumeCharge()
    {
        if (currentCharges <= 0)
        {
            return;
        }

        currentCharges--;

        /*
         * Mỗi lần dùng tạo một mốc hồi riêng.
         * Vì vậy:
         * 3/3 -> dùng -> 2/3
         * sau 5 giây -> 3/3
         *
         * Nếu dùng liên tiếp nhiều charge, từng charge
         * sẽ hồi sau 5 giây tính từ chính lần dùng đó.
         */
        rechargeFinishTimes.Add(
            Time.time + rechargeTime
        );
    }

    private void RechargeFinishedCharges()
    {
        if (currentCharges >= MaxCharges)
        {
            /*
             * Nếu đã đầy charge thì không cần giữ các mốc thừa.
             */
            if (rechargeFinishTimes.Count > 0)
            {
                rechargeFinishTimes.Clear();
            }

            currentCharges = MaxCharges;
            return;
        }

        /*
         * Duyệt từ cuối về đầu để xóa phần tử an toàn.
         */
        for (int i = rechargeFinishTimes.Count - 1;
             i >= 0;
             i--)
        {
            if (Time.time < rechargeFinishTimes[i])
            {
                continue;
            }

            rechargeFinishTimes.RemoveAt(i);

            currentCharges =
                Mathf.Min(
                    currentCharges + 1,
                    MaxCharges
                );
        }
    }

    /// <summary>
    /// Thời gian còn lại trước khi charge gần nhất hồi lại.
    /// Trả về 0 nếu đang đầy charge hoặc không có charge nào đang hồi.
    /// </summary>
    public float GetNextChargeCooldownRemaining()
    {
        if (currentCharges >= MaxCharges ||
            rechargeFinishTimes.Count == 0)
        {
            return 0f;
        }

        float nearestFinishTime =
            float.PositiveInfinity;

        foreach (float finishTime in rechargeFinishTimes)
        {
            if (finishTime < nearestFinishTime)
            {
                nearestFinishTime = finishTime;
            }
        }

        return Mathf.Max(
            0f,
            nearestFinishTime - Time.time
        );
    }

    /// <summary>
    /// Giữ tên này để UI/code nào đang đọc cooldown vẫn dùng được.
    /// </summary>
    public float GetCooldownRemaining()
    {
        return GetNextChargeCooldownRemaining();
    }

    private void SpawnTrailEffect(
        Vector2 playerPosition
    )
    {
        if (lightningEffectPrefab == null)
        {
            return;
        }

        Vector3 spawnPosition =
            new Vector3(
                playerPosition.x -
                dashDirection *
                effectBackOffset,

                playerPosition.y +
                effectYOffset,

                transform.position.z
            );

        /*
         * QUAN TRỌNG:
         * Asset Lightning gốc nằm dọc.
         * Không dùng Quaternion.identity.
         * Luôn ép Rotation Z theo effectHorizontalRotationZ,
         * mặc định 90 độ để effect nằm ngang.
         */
        Quaternion horizontalRotation =
            Quaternion.Euler(
                0f,
                0f,
                effectHorizontalRotationZ
            );

        GameObject effectObject =
            Instantiate(
                lightningEffectPrefab,
                spawnPosition,
                horizontalRotation
            );

        ApplyEffectFacing(
            effectObject
        );

        Destroy(
            effectObject,
            effectLifetime
        );
    }

    private void ApplyEffectFacing(
        GameObject effectObject
    )
    {
        if (effectObject == null)
        {
            return;
        }

        /*
         * Vì Sprite đã xoay Z = 90 độ:
         * - Flip X sẽ tác động theo trục dọc sau khi xoay.
         * - Flip Y mới đảo hướng trái/phải của hình theo đường lướt.
         */
        bool shouldFlipY =
            effectFacesRightAfterRotation
                ? dashDirection < 0f
                : dashDirection > 0f;

        SpriteRenderer[] renderers =
            effectObject.GetComponentsInChildren<
                SpriteRenderer
            >(true);

        foreach (SpriteRenderer renderer
                 in renderers)
        {
            if (renderer == null)
            {
                continue;
            }

            renderer.flipY =
                shouldFlipY;
        }
    }

    private void DealDamageAlongSegment(
        Vector2 from,
        Vector2 to
    )
    {
        if (damageLayer.value == 0 ||
            baseDamage <= 0)
        {
            return;
        }

        float distance =
            Mathf.Abs(to.x - from.x);

        float width =
            Mathf.Max(
                trailDamageExtraWidth,
                distance +
                trailDamageExtraWidth
            );

        Vector2 center =
            (from + to) * 0.5f;

        Vector2 size =
            new Vector2(
                width,
                trailDamageHeight
            );

        Collider2D[] hitColliders =
            Physics2D.OverlapBoxAll(
                center,
                size,
                0f,
                damageLayer
            );

        int finalDamage =
            playerAttackDamage != null
                ? playerAttackDamage
                    .CalculateFinalDamage(baseDamage)
                : baseDamage;

        foreach (Collider2D hitCollider
                 in hitColliders)
        {
            if (hitCollider == null)
            {
                continue;
            }

            TryDamageCollider(
                hitCollider,
                finalDamage
            );
        }
    }

    private void TryDamageCollider(
        Collider2D hitCollider,
        int finalDamage
    )
    {
        /*
         * Hệ thống Enemy thường của project.
         */
        EnemyBase enemy =
            hitCollider.GetComponentInParent<
                EnemyBase
            >();

        if (enemy != null)
        {
            if (enemy.IsDead())
            {
                return;
            }

            int enemyID =
                enemy.GetInstanceID();

            if (!damagedTargetsThisDash.Add(
                    enemyID
                ))
            {
                return;
            }

            enemy.TakeDamage(
                finalDamage,
                transform.position
            );

            return;
        }

        /*
         * Hỗ trợ Boss hoặc đối tượng khác không kế thừa EnemyBase.
         * Chỉ tìm TakeDamage(int) hoặc TakeDamage(int, Vector3)
         * trên object thuộc Damage Layer.
         */
        MonoBehaviour[] behaviours =
            hitCollider.GetComponentsInParent<
                MonoBehaviour
            >(true);

        BindingFlags flags =
            BindingFlags.Instance |
            BindingFlags.Public |
            BindingFlags.NonPublic;

        foreach (MonoBehaviour behaviour
                 in behaviours)
        {
            if (behaviour == null ||
                behaviour == this)
            {
                continue;
            }

            Type targetType =
                behaviour.GetType();

            MethodInfo damageWithSourceMethod =
                targetType.GetMethod(
                    "TakeDamage",
                    flags,
                    null,
                    new Type[]
                    {
                        typeof(int),
                        typeof(Vector3)
                    },
                    null
                );

            MethodInfo damageMethod =
                targetType.GetMethod(
                    "TakeDamage",
                    flags,
                    null,
                    new Type[]
                    {
                        typeof(int)
                    },
                    null
                );

            MethodInfo methodToUse =
                damageWithSourceMethod != null
                    ? damageWithSourceMethod
                    : damageMethod;

            if (methodToUse == null)
            {
                continue;
            }

            int targetID =
                behaviour.GetInstanceID();

            if (!damagedTargetsThisDash.Add(
                    targetID
                ))
            {
                return;
            }

            try
            {
                if (damageWithSourceMethod != null)
                {
                    methodToUse.Invoke(
                        behaviour,
                        new object[]
                        {
                            finalDamage,
                            transform.position
                        }
                    );
                }
                else
                {
                    methodToUse.Invoke(
                        behaviour,
                        new object[]
                        {
                            finalDamage
                        }
                    );
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning(
                    $"Skill K+L không thể gây damage cho " +
                    $"{behaviour.name}.\n" +
                    exception.Message,
                    behaviour
                );
            }

            return;
        }
    }

    private void PlayDashSkillSound()
    {
        if (audioSource == null ||
            dashSkillSound == null)
        {
            return;
        }

        audioSource.PlayOneShot(
            dashSkillSound,
            dashSkillVolume
        );
    }

    public bool CanUseSkill()
    {
        bool movementAllowsSkill =
            playerMovement == null ||
            playerMovement.CanStartSkillAction();

        bool healthAllowsSkill =
            playerHealth == null ||
            (!playerHealth.IsHurt &&
             !playerHealth.IsDead);

        return !isUsingSkill &&
               currentCharges > 0 &&
               movementAllowsSkill &&
               healthAllowsSkill;
    }

    private void OnDisable()
    {
        if (isUsingSkill)
        {
            EndDashSkill();
        }

        lastSkillKeyPressedTime =
            float.NegativeInfinity;

        lastDashKeyPressedTime =
            float.NegativeInfinity;
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 center =
            transform.position;

        Vector3 size =
            new Vector3(
                Mathf.Max(
                    0.1f,
                    trailDamageExtraWidth
                ),
                trailDamageHeight,
                0f
            );

        Gizmos.DrawWireCube(
            center,
            size
        );
    }
}