using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class PlayerAudio : MonoBehaviour
{
    [Header("===== COMPONENT =====")]

    [SerializeField] private AudioSource audioSource;
    [SerializeField] private Animator animator;

    [Header("===== KIỂM TRA SKILL J+K =====")]

    [Tooltip("Tên chính xác của State Skill J+K trong Animator.")]
    [SerializeField] private string comboSkillStateName = "J+K";

    [Tooltip("Layer chứa animation J+K. Base Layer thường là 0.")]
    [SerializeField] private int animatorLayer = 0;

    [Header("===== ÂM THANH HÀNH ĐỘNG =====")]

    [SerializeField] private AudioClip footstepSound;
    [SerializeField] private AudioClip jumpSound;
    [SerializeField] private AudioClip dashSound;
    [SerializeField] private AudioClip AttackSound;
    [SerializeField] private AudioClip downwardAttackSound;
    [SerializeField] private AudioClip hurtSound;
    [SerializeField] private AudioClip deathSound;

    [Header("===== ÂM LƯỢNG =====")]

    [SerializeField, Range(0f, 1f)]
    private float footstepVolume = 0.7f;

    [SerializeField, Range(0f, 1f)]
    private float jumpVolume = 1f;

    [SerializeField, Range(0f, 1f)]
    private float dashVolume = 1f;

    [SerializeField, Range(0f, 1f)]
    private float AttackVolume = 1f;

    [SerializeField, Range(0f, 1f)]
    private float downwardAttackVolume = 1f;

    [SerializeField, Range(0f, 1f)]
    private float hurtVolume = 1f;

    [SerializeField, Range(0f, 1f)]
    private float deathVolume = 1f;

    private int comboSkillStateHash;

    private void Awake()
    {
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }

        if (animator == null)
        {
            animator = GetComponent<Animator>();
        }

        comboSkillStateHash =
            Animator.StringToHash(comboSkillStateName);

        if (audioSource != null)
        {
            audioSource.playOnAwake = false;
            audioSource.loop = false;
            audioSource.spatialBlend = 0f;
        }
    }

    private void PlaySound(
        AudioClip clip,
        float volume
    )
    {
        if (audioSource == null ||
            !audioSource.enabled ||
            clip == null)
        {
            return;
        }

        audioSource.PlayOneShot(
            clip,
            volume
        );
    }

    public void PlayFootstep()
    {
        PlaySound(
            footstepSound,
            footstepVolume
        );
    }

    public void PlayJump()
    {
        PlaySound(
            jumpSound,
            jumpVolume
        );
    }

    public void PlayDash()
    {
        PlaySound(
            dashSound,
            dashVolume
        );
    }

    /// <summary>
    /// Phát âm thanh Attack thường.
    ///
    /// Nếu Animator đang chạy State J+K
    /// thì không phát âm thanh Attack thường.
    /// </summary>
    public void PlayAttack()
    {
        if (IsComboSkillAnimationPlaying())
        {
            return;
        }

        PlaySound(
            AttackSound,
            AttackVolume
        );
    }

    /*
     * Hàm dự phòng nếu Animation Event cũ
     * đang gọi tên PlayAttackSound.
     */
    public void PlayAttackSound()
    {
        PlayAttack();
    }

    public void PlayDownwardAttack()
    {
        PlaySound(
            downwardAttackSound,
            downwardAttackVolume
        );
    }

    public void PlayHurt()
    {
        PlaySound(
            hurtSound,
            hurtVolume
        );
    }

    public void PlayDeath()
    {
        PlaySound(
            deathSound,
            deathVolume
        );
    }

    /// <summary>
    /// Kiểm tra cả State hiện tại và State tiếp theo
    /// để tránh âm thanh Attack phát trong lúc
    /// đang chuyển vào animation J+K.
    /// </summary>
    private bool IsComboSkillAnimationPlaying()
    {
        if (animator == null)
        {
            return false;
        }

        AnimatorStateInfo currentState =
            animator.GetCurrentAnimatorStateInfo(
                animatorLayer
            );

        if (IsComboState(currentState))
        {
            return true;
        }

        if (animator.IsInTransition(animatorLayer))
        {
            AnimatorStateInfo nextState =
                animator.GetNextAnimatorStateInfo(
                    animatorLayer
                );

            if (IsComboState(nextState))
            {
                return true;
            }
        }

        return false;
    }

    private bool IsComboState(
        AnimatorStateInfo stateInfo
    )
    {
        return
            stateInfo.shortNameHash ==
            comboSkillStateHash ||

            stateInfo.IsName(
                comboSkillStateName
            ) ||

            stateInfo.IsName(
                "Base Layer." +
                comboSkillStateName
            );
    }
}