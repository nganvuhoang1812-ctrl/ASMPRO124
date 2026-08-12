using System.Collections;
using UnityEngine;

[DefaultExecutionOrder(-9000)]
[RequireComponent(typeof(Animator))]
[RequireComponent(typeof(SpriteRenderer))]
public class PlayerSkill : MonoBehaviour
{
    [Header("Phím sử dụng Skill")]
    [SerializeField] private KeyCode skillKey = KeyCode.K;

    [Header("Thiết lập Skill")]
    [SerializeField] private GameObject skillPrefab;
    [SerializeField] private Transform skillSpawnPoint;
    [SerializeField] private float cooldownTime = 10f;
    [SerializeField] private float skillManaCost = 15f;

    [Header("Animation")]
    [SerializeField] private Animator animator;

    [Header("Khóa di chuyển khi tung Skill")]
    [Tooltip(
        "Player chỉ bị khóa di chuyển từ lúc nhấn K " +
        "đến frame AnimationEvent_SpawnSkill."
    )]
    [SerializeField] private PlayerMovement playerMovement;

    [Tooltip(
        "Tự tìm PlayerComboSkill để dùng cùng khoảng buffer J+K."
    )]
    [SerializeField] private PlayerComboSkill playerComboSkill;

    [Tooltip(
        "Tự tìm PlayerDashComboSkillKL để K thường không kích hoạt " +
        "khi người chơi đang nhập tổ hợp K+L."
    )]
    [SerializeField] private PlayerDashComboSkillKL playerDashComboSkillKL;

    private PlayerMana playerMana;

    [Header("Âm thanh Skill")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip skillSound;
    [SerializeField, Range(0f, 1f)] private float skillVolume = 1f;

    private SpriteRenderer playerSprite;
    private GameObject currentSkill;

    private float nextSkillTime;
    private bool waitingToSpawn;
    private Coroutine pendingSkillInputCoroutine;

    private static readonly int SkillHash =
        Animator.StringToHash("Skill");

    private void Awake()
    {
        if (animator == null)
        {
            animator = GetComponent<Animator>();
        }

        if (playerMovement == null)
        {
            playerMovement = GetComponent<PlayerMovement>();
        }

        if (playerComboSkill == null)
        {
            playerComboSkill =
                GetComponent<PlayerComboSkill>();
        }

        if (playerDashComboSkillKL == null)
        {
            playerDashComboSkillKL =
                GetComponent<PlayerDashComboSkillKL>();
        }

        playerSprite = GetComponent<SpriteRenderer>();
        playerMana = GetComponent<PlayerMana>();

        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }

        if (audioSource != null)
        {
            audioSource.playOnAwake = false;
            audioSource.loop = false;
        }
    }

    private void Update()
    {
        CheckSkillInput();
    }

    private void CheckSkillInput()
    {
        if (!Input.GetKeyDown(skillKey))
        {
            return;
        }

        /*
         * Nếu J+K hoặc K+L đã tiêu thụ phím K trong chính frame này
         * thì không tạo Skill K thường.
         */
        if ((playerComboSkill != null &&
             playerComboSkill.WasComboConsumedThisFrame) ||
            (playerDashComboSkillKL != null &&
             playerDashComboSkillKL.WasComboConsumedThisFrame))
        {
            return;
        }

        /*
         * K đang được dùng chung cho:
         * - Skill K thường.
         * - Combo J+K.
         * - Combo K+L.
         *
         * Vì vậy chờ một khoảng input buffer rất ngắn.
         * Nếu combo nào được nhận trong khoảng đó thì hủy K thường.
         */
        if (pendingSkillInputCoroutine != null)
        {
            StopCoroutine(
                pendingSkillInputCoroutine
            );
        }

        int jkComboVersionAtPress =
            playerComboSkill != null
                ? playerComboSkill.ComboConsumeVersion
                : 0;

        int klComboVersionAtPress =
            playerDashComboSkillKL != null
                ? playerDashComboSkillKL.ComboConsumeVersion
                : 0;

        float jkInputWindow =
            playerComboSkill != null
                ? playerComboSkill.ComboInputWindow
                : 0f;

        float klInputWindow =
            playerDashComboSkillKL != null
                ? playerDashComboSkillKL.ComboInputWindow
                : 0f;

        float inputWindow =
            Mathf.Max(
                jkInputWindow,
                klInputWindow
            );

        pendingSkillInputCoroutine =
            StartCoroutine(
                ResolveSkillInputAfterComboWindow(
                    jkComboVersionAtPress,
                    klComboVersionAtPress,
                    inputWindow
                )
            );
    }

    private IEnumerator ResolveSkillInputAfterComboWindow(
        int jkComboVersionAtPress,
        int klComboVersionAtPress,
        float inputWindow
    )
    {
        float elapsedTime = 0f;

        while (elapsedTime < inputWindow)
        {
            if (WasAnyComboConsumed(
                    jkComboVersionAtPress,
                    klComboVersionAtPress
                ))
            {
                pendingSkillInputCoroutine = null;
                yield break;
            }

            elapsedTime +=
                Time.unscaledDeltaTime;

            yield return null;
        }

        pendingSkillInputCoroutine = null;

        if (WasAnyComboConsumed(
                jkComboVersionAtPress,
                klComboVersionAtPress
            ))
        {
            yield break;
        }

        TryUseSkill();
    }

    private bool WasAnyComboConsumed(
        int jkComboVersionAtPress,
        int klComboVersionAtPress
    )
    {
        bool jkConsumed =
            playerComboSkill != null &&
            playerComboSkill.ComboConsumeVersion !=
            jkComboVersionAtPress;

        bool klConsumed =
            playerDashComboSkillKL != null &&
            playerDashComboSkillKL.ComboConsumeVersion !=
            klComboVersionAtPress;

        return jkConsumed || klConsumed;
    }

    private void TryUseSkill()
    {
        if (waitingToSpawn)
        {
            return;
        }

        if (currentSkill != null)
        {
            return;
        }

        /*
         * Không cho tung Skill khi Player đang Dash, Slam,
         * Attack, Hurt, Death hoặc đang thực hiện Skill J+K.
         */
        if (playerMovement != null &&
            !playerMovement.CanStartSkillAction())
        {
            return;
        }

        if (Time.time < nextSkillTime)
        {
            float cooldownRemaining =
                nextSkillTime - Time.time;

            Debug.Log(
                $"Skill đang hồi: {cooldownRemaining:F1} giây"
            );

            return;
        }

        // Skill K tốn mana.
        if (playerMana != null &&
            !playerMana.TryUseMana(skillManaCost))
        {
            return;
        }

        nextSkillTime = Time.time + cooldownTime;
        waitingToSpawn = true;

        /*
         * Khóa di chuyển ngang trong thời gian niệm.
         * Khi projectile được tạo, khóa sẽ được mở ngay.
         */
        SetCastingMovementLocked(true);

        animator.ResetTrigger(SkillHash);
        animator.SetTrigger(SkillHash);
    }

    /*
     * Gắn hàm này vào Animation Event
     * tại đúng frame Player tung Skill K.
     */
    public void AnimationEvent_SpawnSkill()
    {
        if (!waitingToSpawn)
        {
            return;
        }

        waitingToSpawn = false;

        if (skillPrefab == null)
        {
            Debug.LogWarning(
                "Chưa gắn Skill Prefab vào PlayerSkill!"
            );

            SetCastingMovementLocked(false);
            return;
        }

        PlaySkillSound();

        float direction =
            playerSprite.flipX ? -1f : 1f;

        Vector3 spawnPosition =
            GetSpawnPosition(direction);

        currentSkill = Instantiate(
            skillPrefab,
            spawnPosition,
            Quaternion.identity
        );

        ReturningSkill returningSkill =
            currentSkill.GetComponent<ReturningSkill>();

        if (returningSkill == null)
        {
            Debug.LogWarning(
                "Skill Prefab chưa có ReturningSkill!"
            );

            Destroy(currentSkill);
            currentSkill = null;

            SetCastingMovementLocked(false);
            return;
        }

        returningSkill.StartSkill(
            transform,
            direction
        );

        /*
         * Projectile đã được tạo nên Player được di chuyển lại,
         * còn ReturningSkill tiếp tục bay độc lập.
         */
        SetCastingMovementLocked(false);
    }

    private Vector3 GetSpawnPosition(float direction)
    {
        if (skillSpawnPoint == null)
        {
            return transform.position;
        }

        Vector3 offset =
            skillSpawnPoint.position - transform.position;

        offset.x =
            Mathf.Abs(offset.x) * direction;

        return transform.position + offset;
    }

    private void SetCastingMovementLocked(bool locked)
    {
        if (playerMovement == null)
        {
            return;
        }

        playerMovement.SetSkillKMovementLocked(locked);
    }

    private void PlaySkillSound()
    {
        if (audioSource == null ||
            skillSound == null)
        {
            return;
        }

        audioSource.PlayOneShot(
            skillSound,
            skillVolume
        );
    }

    public float GetCooldownRemaining()
    {
        return Mathf.Max(
            0f,
            nextSkillTime - Time.time
        );
    }

    public bool CanUseSkill()
    {
        bool movementAllowsSkill =
            playerMovement == null ||
            playerMovement.CanStartSkillAction();

        return Time.time >= nextSkillTime &&
               currentSkill == null &&
               !waitingToSpawn &&
               movementAllowsSkill;
    }

    private void OnDisable()
    {
        if (pendingSkillInputCoroutine != null)
        {
            StopCoroutine(
                pendingSkillInputCoroutine
            );

            pendingSkillInputCoroutine = null;
        }

        waitingToSpawn = false;
        SetCastingMovementLocked(false);

        if (currentSkill != null)
        {
            Destroy(currentSkill);
            currentSkill = null;
        }
    }
}