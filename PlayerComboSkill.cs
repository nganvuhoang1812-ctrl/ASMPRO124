using UnityEngine;
using System.Collections;

/// <summary>
/// Skill tổ hợp J + K.
///
/// Trình tự:
/// 1. Nhấn J + K.
/// 2. Khóa điều khiển Player nhưng không tắt PlayerMovement.
/// 3. Chạy animation J+K.
/// 4. Đến frame chỉ định thì ẩn Player.
/// 5. Phát âm thanh Dark-Bolt.
/// 6. Tạo Dark-Bolt phía trước Player.
/// 7. Camera Follow Player sẽ kéo theo vị trí Dark-Bolt.
/// 8. Dark-Bolt teleport Player, gây AOE rồi kết thúc.
/// 9. Mở lại điều khiển Player.
/// </summary>
[DefaultExecutionOrder(-10000)]
[RequireComponent(typeof(Animator))]
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(PlayerMovement))]
public class PlayerComboSkill : MonoBehaviour
{
    [Header("===== PHÍM SỬ DỤNG =====")]

    [SerializeField] private KeyCode attackKey = KeyCode.J;
    [SerializeField] private KeyCode skillKey = KeyCode.K;

    [Header("===== ĐỘ DỄ NHẬN TỔ HỢP =====")]

    [Tooltip(
        "Khoảng thời gian cho phép giữa lần nhấn J và K. " +
        "Ví dụ 0.18 nghĩa là nhấn hai phím cách nhau tối đa 0.18 giây vẫn tính là J+K."
    )]
    [SerializeField, Range(0.05f, 0.35f)]
    private float comboInputWindow = 0.18f;

    [Header("===== PREFAB SKILL =====")]

    [Tooltip("Prefab Dark-Bolt có gắn DarkBoltSkillEffect.")]
    [SerializeField] private GameObject darkBoltPrefab;

    [Tooltip("Khoảng cách Dark-Bolt xuất hiện phía trước Player.")]
    [SerializeField] private float teleportDistance = 5f;

    [Header("===== MANA VÀ COOLDOWN =====")]

    [SerializeField] private float manaCost = 30f;
    [SerializeField] private float cooldownTime = 15f;

    [Header("===== ÂM THANH =====")]

    [Tooltip(
        "AudioSource của Player. " +
        "Có thể dùng chung AudioSource với PlayerAudio."
    )]
    [SerializeField] private AudioSource audioSource;

    [Tooltip(
        "Âm thanh riêng khi Dark-Bolt xuất hiện. " +
        "Có thể để trống nếu không cần."
    )]
    [SerializeField] private AudioClip darkBoltSpawnSound;

    [SerializeField, Range(0f, 1f)]
    private float darkBoltSpawnVolume = 1f;

    [Header("===== ANIMATION PLAYER =====")]

    [Tooltip("Tên Trigger trong Animator Parameters.")]
    [SerializeField] private string comboSkillTrigger = "ComboSkill";

    [Tooltip("Tên State animation J+K trong Animator.")]
    [SerializeField] private string comboSkillStateName = "J+K";

    [Tooltip("Layer chứa animation J+K. Base Layer thường là 0.")]
    [SerializeField] private int animatorLayer = 0;

    [Tooltip(
        "Player sẽ biến mất tại frame này của animation J+K."
    )]
    [SerializeField] private int hidePlayerAtFrame = 12;

    [Tooltip(
        "Thời gian tối đa chờ Animator chuyển vào State J+K."
    )]
    [SerializeField] private float stateEnterTimeout = 1f;

    [Header("===== KIỂM TRA VẬT CẢN =====")]

    [Tooltip(
        "Chọn Ground và Wall để không teleport xuyên tường."
    )]
    [SerializeField] private LayerMask teleportBlockMask;

    [SerializeField] private float wallPadding = 0.3f;

    [Header("===== CHỐNG HẤT BAY KHI TELEPORT =====")]

    [Tooltip(
        "Bật để tạm bỏ va chạm vật lý Player/Enemy trong lúc J+K. " +
        "Điều này ngăn Player bị hất lên khi teleport trùng vị trí Enemy."
    )]
    [SerializeField] private bool ignoreEnemyCollisionDuringCombo = true;

    [Tooltip(
        "Sau khi J+K kết thúc, chờ thêm một khoảng rất ngắn rồi mới " +
        "bật lại va chạm Player/Enemy để physics không đẩy Player bật lên."
    )]
    [SerializeField, Min(0f)]
    private float enemyCollisionRestoreDelay = 0.2f;

    [Header("===== CAMERA KHI DÙNG SKILL =====")]

    [Tooltip(
        "Bật để camera đang Follow Player di chuyển theo Dark-Bolt " +
        "ngay khi Player biến mất."
    )]
    [SerializeField] private bool cameraFollowSkill = true;

    [Tooltip(
        "Điều chỉnh tâm nhìn của camera so với tâm Dark-Bolt. " +
        "Ví dụ Y = 1 nếu muốn camera nhìn cao hơn."
    )]
    [SerializeField] private Vector2 cameraFollowOffset = Vector2.zero;

    [Header("===== COMPONENT PLAYER =====")]

    [SerializeField] private Animator animator;
    [SerializeField] private Rigidbody2D playerRigidbody;
    [SerializeField] private PlayerMovement playerMovement;

    [Tooltip(
        "SpriteRenderer chính dùng để kiểm tra hướng Player."
    )]
    [SerializeField] private SpriteRenderer facingSprite;

    [Tooltip(
        "Các SpriteRenderer sẽ bị ẩn. " +
        "Để trống sẽ tự tìm toàn bộ SpriteRenderer con."
    )]
    [SerializeField] private SpriteRenderer[] renderersToHide;

    [Tooltip(
        "Các Collider2D sẽ bị tắt khi Player biến mất. " +
        "Để trống sẽ tự tìm toàn bộ Collider2D con."
    )]
    [SerializeField] private Collider2D[] collidersToDisable;

    private PlayerMana playerMana;

    private GameObject currentEffect;
    private Coroutine skillCoroutine;
    private Coroutine restoreEnemyCollisionCoroutine;

    private bool isUsingSkill;
    private bool playerIsHidden;
    private bool rigidbodyWasSimulated;

    private bool[] previousRendererStates;
    private bool[] previousColliderStates;

    private float nextSkillTime;

    // Lưu thời điểm nhấn J/K để tạo input buffer.
    private float lastAttackPressedTime = float.NegativeInfinity;
    private float lastSkillPressedTime = float.NegativeInfinity;

    /*
     * Tăng mỗi khi J+K được nhận diện.
     * PlayerMovement và PlayerSkill dùng số này để hủy hành động đơn
     * đang chờ, tránh vừa đánh J/vừa tung K cùng lúc với combo.
     */
    private int comboConsumeVersion;
    private int comboConsumedFrame = -1;

    private int comboTriggerHash;
    private int comboStateHash;

    public bool IsUsingSkill => isUsingSkill;

    public float ComboInputWindow =>
        Mathf.Max(0f, comboInputWindow);

    public int ComboConsumeVersion =>
        comboConsumeVersion;

    public bool WasComboConsumedThisFrame =>
        comboConsumedFrame == Time.frameCount;

    public float FacingDirection
    {
        get
        {
            if (facingSprite == null)
            {
                return 1f;
            }

            return facingSprite.flipX ? -1f : 1f;
        }
    }

    private void Awake()
    {
        if (animator == null)
        {
            animator = GetComponent<Animator>();
        }

        if (playerRigidbody == null)
        {
            playerRigidbody = GetComponent<Rigidbody2D>();
        }

        if (playerMovement == null)
        {
            playerMovement = GetComponent<PlayerMovement>();
        }

        if (facingSprite == null)
        {
            facingSprite = GetComponent<SpriteRenderer>();
        }

        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }

        if (renderersToHide == null ||
            renderersToHide.Length == 0)
        {
            renderersToHide =
                GetComponentsInChildren<SpriteRenderer>(true);
        }

        if (collidersToDisable == null ||
            collidersToDisable.Length == 0)
        {
            collidersToDisable =
                GetComponentsInChildren<Collider2D>(true);
        }

        playerMana = GetComponent<PlayerMana>();

        comboTriggerHash =
            Animator.StringToHash(comboSkillTrigger);

        comboStateHash =
            Animator.StringToHash(comboSkillStateName);
    }

    private void Update()
    {
        CheckComboInput();
    }

    private void LateUpdate()
    {
        UpdateCameraFollowDuringSkill();
    }

    private void CheckComboInput()
    {
        bool attackPressed =
            Input.GetKeyDown(attackKey);

        bool skillPressed =
            Input.GetKeyDown(skillKey);

        if (!attackPressed &&
            !skillPressed)
        {
            return;
        }

        float currentInputTime =
            Time.unscaledTime;

        if (attackPressed)
        {
            lastAttackPressedTime =
                currentInputTime;
        }

        if (skillPressed)
        {
            lastSkillPressedTime =
                currentInputTime;
        }

        float timeBetweenKeys =
            Mathf.Abs(
                lastAttackPressedTime -
                lastSkillPressedTime
            );

        if (timeBetweenKeys >
            ComboInputWindow)
        {
            return;
        }

        /*
         * Đã nhận đúng J+K trong khoảng buffer:
         * - Tiêu thụ cả hai phím.
         * - Hủy J thường và K thường đang chờ.
         * - Thử thực hiện combo.
         */
        comboConsumeVersion++;
        comboConsumedFrame = Time.frameCount;

        lastAttackPressedTime =
            float.NegativeInfinity;

        lastSkillPressedTime =
            float.NegativeInfinity;

        TryUseComboSkill();
    }

    /// <summary>
    /// Hàm cũ được giữ lại để các script khác không lỗi biên dịch.
    /// Hệ thống chính hiện dùng input buffer trong CheckComboInput().
    /// </summary>
    public static bool IsComboInputThisFrame(
        KeyCode firstKey,
        KeyCode secondKey
    )
    {
        bool firstThenSecond =
            Input.GetKey(firstKey) &&
            Input.GetKeyDown(secondKey);

        bool secondThenFirst =
            Input.GetKey(secondKey) &&
            Input.GetKeyDown(firstKey);

        return firstThenSecond ||
               secondThenFirst;
    }

    private void TryUseComboSkill()
    {
        if (isUsingSkill ||
            currentEffect != null)
        {
            return;
        }

        if (darkBoltPrefab == null)
        {
            Debug.LogWarning(
                "PlayerComboSkill chưa gắn Dark-Bolt Prefab.",
                gameObject
            );

            return;
        }

        /*
         * Không cho Skill J+K bắt đầu khi Player đang Attack,
         * Skill K, Dash, Slam, Hurt hoặc Death.
         */
        if (playerMovement != null &&
            !playerMovement.CanStartSkillAction())
        {
            return;
        }

        if (Time.time < nextSkillTime)
        {
            float remainingTime =
                nextSkillTime - Time.time;

            Debug.Log(
                $"Skill J+K đang hồi: {remainingTime:F1} giây."
            );

            return;
        }

        if (playerMana != null &&
            !playerMana.TryUseMana(manaCost))
        {
            Debug.Log(
                "Không đủ mana để sử dụng Skill J+K."
            );

            return;
        }

        nextSkillTime =
            Time.time + cooldownTime;

        isUsingSkill = true;

        SetComboMovementLocked(true);

        /*
         * J+K có thể teleport Player đúng vào Collider Enemy.
         * Nếu bật collision ngay lúc xuất hiện, Rigidbody2D có thể
         * giải quyết overlap bằng cách hất Player lên trên.
         * Vì vậy tạm bỏ va chạm vật lý Player/Enemy.
         */
        SetComboEnemyCollisionIgnored(true);

        if (playerRigidbody != null)
        {
            playerRigidbody.linearVelocity =
                Vector2.zero;
        }

        animator.ResetTrigger(comboTriggerHash);
        animator.SetTrigger(comboTriggerHash);

        skillCoroutine =
            StartCoroutine(WaitForHideFrame());
    }

    private IEnumerator WaitForHideFrame()
    {
        float timer = 0f;
        bool enteredState = false;

        while (timer < stateEnterTimeout)
        {
            AnimatorStateInfo stateInfo =
                animator.GetCurrentAnimatorStateInfo(
                    animatorLayer
                );

            if (IsComboState(stateInfo))
            {
                enteredState = true;
                break;
            }

            timer += Time.deltaTime;

            yield return null;
        }

        if (!enteredState)
        {
            Debug.LogWarning(
                "Animator không chuyển vào State J+K. " +
                "Hãy kiểm tra Condition ComboSkill trên dây " +
                "Any State → J+K.",
                gameObject
            );

            CancelComboSkill(false);
            yield break;
        }

        while (isUsingSkill &&
               currentEffect == null)
        {
            AnimatorStateInfo stateInfo =
                animator.GetCurrentAnimatorStateInfo(
                    animatorLayer
                );

            if (!IsComboState(stateInfo))
            {
                Debug.LogWarning(
                    "Animation J+K đã kết thúc trước khi tới " +
                    $"frame {hidePlayerAtFrame}.",
                    gameObject
                );

                CancelComboSkill(false);
                yield break;
            }

            float currentFrame =
                GetCurrentAnimationFrame(
                    animator,
                    animatorLayer
                );

            if (currentFrame >= hidePlayerAtFrame)
            {
                HidePlayerAndSpawnDarkBolt();

                skillCoroutine = null;
                yield break;
            }

            yield return null;
        }

        skillCoroutine = null;
    }

    private bool IsComboState(
        AnimatorStateInfo stateInfo
    )
    {
        return stateInfo.shortNameHash ==
               comboStateHash ||
               stateInfo.IsName(comboSkillStateName);
    }

    private float GetCurrentAnimationFrame(
        Animator targetAnimator,
        int layer
    )
    {
        AnimatorClipInfo[] clipInfos =
            targetAnimator.GetCurrentAnimatorClipInfo(
                layer
            );

        if (clipInfos == null ||
            clipInfos.Length == 0 ||
            clipInfos[0].clip == null)
        {
            return -1f;
        }

        AnimationClip currentClip =
            clipInfos[0].clip;

        AnimatorStateInfo stateInfo =
            targetAnimator.GetCurrentAnimatorStateInfo(
                layer
            );

        float currentTime =
            stateInfo.normalizedTime *
            currentClip.length;

        return currentTime *
               currentClip.frameRate;
    }

    /// <summary>
    /// Giữ lại hàm này để Animation Event cũ trên clip J+K không báo:
    /// "has no receiver".
    ///
    /// Hệ thống hiện tại vẫn có thể tự canh frame bằng code.
    /// Nếu Animation Event cũng gọi hàm này thì guard trong
    /// HidePlayerAndSpawnDarkBolt() sẽ ngăn spawn hai lần.
    /// </summary>
    public void AnimationEvent_HidePlayerAndSpawnDarkBolt()
    {
        HidePlayerAndSpawnDarkBolt();
    }

    private void HidePlayerAndSpawnDarkBolt()
    {
        if (!isUsingSkill ||
            currentEffect != null)
        {
            return;
        }

        Vector2 destination =
            CalculateSkillDestination();

        HidePlayer();

        // Phát âm thanh riêng khi Dark-Bolt được triệu hồi.
        PlayDarkBoltSpawnSound();

        currentEffect = Instantiate(
            darkBoltPrefab,
            destination,
            Quaternion.identity
        );

        DarkBoltSkillEffect effect =
            currentEffect.GetComponent<DarkBoltSkillEffect>();

        if (effect == null)
        {
            Debug.LogError(
                "Dark-Bolt Prefab chưa có DarkBoltSkillEffect.",
                currentEffect
            );

            CancelComboSkill(true);
            return;
        }

        effect.Initialize(this);

        /*
         * Player đang bị ẩn và Rigidbody đã ngừng mô phỏng,
         * vì vậy có thể đưa Transform Player tới Dark-Bolt ngay.
         * Camera vốn Follow Player sẽ bắt đầu kéo theo Skill,
         * nhưng Player chỉ hiện lại ở frame teleport thật sự.
         */
        UpdateCameraFollowDuringSkill();
    }

    private void UpdateCameraFollowDuringSkill()
    {
        if (!cameraFollowSkill ||
            !isUsingSkill ||
            !playerIsHidden ||
            currentEffect == null)
        {
            return;
        }

        Vector3 cameraTargetPosition =
            currentEffect.transform.position;

        cameraTargetPosition.x +=
            cameraFollowOffset.x;

        cameraTargetPosition.y +=
            cameraFollowOffset.y;

        cameraTargetPosition.z =
            transform.position.z;

        transform.position =
            cameraTargetPosition;

        if (playerRigidbody != null)
        {
            playerRigidbody.position =
                new Vector2(
                    cameraTargetPosition.x,
                    cameraTargetPosition.y
                );
        }
    }

    private Vector2 CalculateSkillDestination()
    {
        Vector2 startPosition =
            playerRigidbody != null
                ? playerRigidbody.position
                : transform.position;

        float direction =
            FacingDirection;

        Vector2 desiredPosition =
            startPosition +
            Vector2.right *
            direction *
            teleportDistance;

        if (teleportBlockMask.value != 0)
        {
            RaycastHit2D hit =
                Physics2D.Linecast(
                    startPosition,
                    desiredPosition,
                    teleportBlockMask
                );

            if (hit.collider != null)
            {
                desiredPosition =
                    hit.point -
                    Vector2.right *
                    direction *
                    wallPadding;
            }
        }

        desiredPosition.y =
            startPosition.y;

        return desiredPosition;
    }

    private void HidePlayer()
    {
        if (playerIsHidden)
        {
            return;
        }

        playerIsHidden = true;

        previousRendererStates =
            new bool[renderersToHide.Length];

        for (int i = 0;
             i < renderersToHide.Length;
             i++)
        {
            SpriteRenderer spriteRenderer =
                renderersToHide[i];

            if (spriteRenderer == null)
            {
                continue;
            }

            previousRendererStates[i] =
                spriteRenderer.enabled;

            spriteRenderer.enabled = false;
        }

        previousColliderStates =
            new bool[collidersToDisable.Length];

        for (int i = 0;
             i < collidersToDisable.Length;
             i++)
        {
            Collider2D playerCollider =
                collidersToDisable[i];

            if (playerCollider == null)
            {
                continue;
            }

            previousColliderStates[i] =
                playerCollider.enabled;

            playerCollider.enabled = false;
        }

        if (playerRigidbody != null)
        {
            playerRigidbody.linearVelocity =
                Vector2.zero;

            rigidbodyWasSimulated =
                playerRigidbody.simulated;

            playerRigidbody.simulated = false;
        }
    }

    private void ShowPlayer()
    {
        if (!playerIsHidden)
        {
            return;
        }

        playerIsHidden = false;

        if (previousRendererStates != null)
        {
            for (int i = 0;
                 i < renderersToHide.Length &&
                 i < previousRendererStates.Length;
                 i++)
            {
                SpriteRenderer spriteRenderer =
                    renderersToHide[i];

                if (spriteRenderer == null)
                {
                    continue;
                }

                spriteRenderer.enabled =
                    previousRendererStates[i];
            }
        }

        if (previousColliderStates != null)
        {
            for (int i = 0;
                 i < collidersToDisable.Length &&
                 i < previousColliderStates.Length;
                 i++)
            {
                Collider2D playerCollider =
                    collidersToDisable[i];

                if (playerCollider == null)
                {
                    continue;
                }

                playerCollider.enabled =
                    previousColliderStates[i];
            }
        }

        if (playerRigidbody != null)
        {
            playerRigidbody.simulated =
                rigidbodyWasSimulated;

            playerRigidbody.linearVelocity =
                Vector2.zero;
        }

        Physics2D.SyncTransforms();
    }

    public void TeleportPlayerTo(
        Vector2 destination
    )
    {
        if (!isUsingSkill)
        {
            return;
        }

        Vector3 newPosition =
            new Vector3(
                destination.x,
                destination.y,
                transform.position.z
            );

        transform.position = newPosition;

        if (playerRigidbody != null)
        {
            playerRigidbody.position =
                destination;
        }

        ShowPlayer();
        Physics2D.SyncTransforms();
    }

    public void CompleteComboSkill(
        DarkBoltSkillEffect effect
    )
    {
        if (!isUsingSkill)
        {
            return;
        }

        if (effect != null &&
            currentEffect != null &&
            effect.gameObject != currentEffect)
        {
            return;
        }

        currentEffect = null;
        isUsingSkill = false;

        ShowPlayer();
        SetComboMovementLocked(false);

        BeginRestoreComboEnemyCollision();
    }

    public void NotifyEffectDestroyed(
        DarkBoltSkillEffect effect
    )
    {
        if (effect == null ||
            currentEffect != effect.gameObject)
        {
            return;
        }

        currentEffect = null;
        isUsingSkill = false;

        ShowPlayer();
        SetComboMovementLocked(false);

        BeginRestoreComboEnemyCollision();
    }

    private void SetComboMovementLocked(bool locked)
    {
        if (playerMovement == null)
        {
            return;
        }

        playerMovement.SetComboSkillMovementLocked(locked);
    }

    private void SetComboEnemyCollisionIgnored(bool ignored)
    {
        if (playerMovement == null ||
            !ignoreEnemyCollisionDuringCombo)
        {
            return;
        }

        playerMovement.SetComboSkillEnemyCollisionIgnored(ignored);
    }

    private void BeginRestoreComboEnemyCollision()
    {
        if (!ignoreEnemyCollisionDuringCombo)
        {
            return;
        }

        if (restoreEnemyCollisionCoroutine != null)
        {
            StopCoroutine(restoreEnemyCollisionCoroutine);
        }

        restoreEnemyCollisionCoroutine =
            StartCoroutine(
                RestoreComboEnemyCollisionCoroutine()
            );
    }

    private IEnumerator RestoreComboEnemyCollisionCoroutine()
    {
        if (enemyCollisionRestoreDelay > 0f)
        {
            yield return new WaitForSeconds(
                enemyCollisionRestoreDelay
            );
        }

        SetComboEnemyCollisionIgnored(false);
        restoreEnemyCollisionCoroutine = null;
    }

    private void RestoreComboEnemyCollisionImmediately()
    {
        if (restoreEnemyCollisionCoroutine != null)
        {
            StopCoroutine(restoreEnemyCollisionCoroutine);
            restoreEnemyCollisionCoroutine = null;
        }

        SetComboEnemyCollisionIgnored(false);
    }

    private void PlayDarkBoltSpawnSound()
    {
        if (audioSource == null ||
            darkBoltSpawnSound == null)
        {
            return;
        }

        audioSource.PlayOneShot(
            darkBoltSpawnSound,
            darkBoltSpawnVolume
        );
    }

    private void CancelComboSkill(
        bool destroyEffect
    )
    {
        if (skillCoroutine != null)
        {
            StopCoroutine(skillCoroutine);
            skillCoroutine = null;
        }

        GameObject effectToDestroy =
            currentEffect;

        currentEffect = null;
        isUsingSkill = false;

        animator.ResetTrigger(comboTriggerHash);

        ShowPlayer();
        SetComboMovementLocked(false);
        RestoreComboEnemyCollisionImmediately();

        if (destroyEffect &&
            effectToDestroy != null)
        {
            Destroy(effectToDestroy);
        }
    }

    public float GetCooldownRemaining()
    {
        return Mathf.Max(
            0f,
            nextSkillTime - Time.time
        );
    }

    public bool CanUseComboSkill()
    {
        bool movementAllowsSkill =
            playerMovement == null ||
            playerMovement.CanStartSkillAction();

        return !isUsingSkill &&
               currentEffect == null &&
               Time.time >= nextSkillTime &&
               movementAllowsSkill;
    }

    private void OnDisable()
    {
        lastAttackPressedTime =
            float.NegativeInfinity;

        lastSkillPressedTime =
            float.NegativeInfinity;

        comboConsumedFrame = -1;

        CancelComboSkill(true);
    }
}