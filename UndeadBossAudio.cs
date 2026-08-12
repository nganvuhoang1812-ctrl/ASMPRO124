using UnityEngine;

/// <summary>
/// Hệ thống âm thanh riêng cho Undead Boss.
///
/// Âm thanh:
/// - Chém.
/// - Teleport.
/// - Summon.
/// - Phân thân.
///
/// Các hàm được gọi bằng Animation Event.
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class UndeadBossAudio : MonoBehaviour
{
    // =========================================================
    // AUDIO SOURCE
    // =========================================================

    [Header("===== AUDIO SOURCE =====")]

    [SerializeField]
    private AudioSource audioSource;


    // =========================================================
    // AUDIO CLIPS
    // =========================================================

    [Header("===== AUDIO CLIPS =====")]

    [Tooltip("Âm thanh khi lưỡi hái chém.")]
    [SerializeField]
    private AudioClip slashSound;

    [Tooltip("Âm thanh khi Boss dịch chuyển.")]
    [SerializeField]
    private AudioClip teleportSound;

    [Tooltip(
        "Âm thanh khi dùng Summon P1 / P2 / SoulCharge."
    )]
    [SerializeField]
    private AudioClip summonSound;

    [Tooltip(
        "Âm thanh riêng khi Boss tạo Clone."
    )]
    [SerializeField]
    private AudioClip cloneSound;


    // =========================================================
    // VOLUME
    // =========================================================

    [Header("===== VOLUME =====")]

    [SerializeField, Range(0f, 1f)]
    private float slashVolume = 1f;

    [SerializeField, Range(0f, 1f)]
    private float teleportVolume = 1f;

    [SerializeField, Range(0f, 1f)]
    private float summonVolume = 1f;

    [SerializeField, Range(0f, 1f)]
    private float cloneVolume = 1f;


    // =========================================================
    // REFERENCES
    // =========================================================

    private UndeadBossController bossController;


    // =========================================================
    // AWAKE
    // =========================================================

    private void Awake()
    {
        if (audioSource == null)
        {
            audioSource =
                GetComponent<AudioSource>();
        }

        bossController =
            GetComponent<UndeadBossController>();


        if (audioSource != null)
        {
            audioSource.playOnAwake =
                false;
        }
    }


    // =========================================================
    // ATTACK SOUND
    // =========================================================

    /// <summary>
    /// Animation Event:
    /// Đặt đúng frame lưỡi hái chém.
    /// </summary>
    public void AE_SlashSound()
    {
        PlaySound(
            slashSound,
            slashVolume
        );
    }


    // =========================================================
    // TELEPORT SOUND
    // =========================================================

    /// <summary>
    /// Animation Event:
    /// Đặt cùng frame AE_TeleportNow.
    /// </summary>
    public void AE_TeleportSound()
    {
        PlaySound(
            teleportSound,
            teleportVolume
        );
    }


    // =========================================================
    // SUMMON / CLONE
    // =========================================================

    /// <summary>
    /// Animation Event:
    /// Đặt cùng frame AE_SummonCast.
    ///
    /// Code tự kiểm tra:
    /// - CloneSkill -> phát Clone Sound.
    /// - Skill Summon khác -> phát Summon Sound.
    /// </summary>
    public void AE_SummonOrCloneSound()
    {
        /*
         * Nếu đây là Boss thật và đang
         * thực hiện CloneSkill.
         */
        if (bossController != null &&
            bossController.CurrentAction ==
            UndeadBossController
                .UndeadAction.CloneSkill)
        {
            PlaySound(
                cloneSound,
                cloneVolume
            );

            return;
        }


        /*
         * Summon P1.
         * Summon P2.
         * SoulCharge P3.
         */
        PlaySound(
            summonSound,
            summonVolume
        );
    }


    // =========================================================
    // GENERIC PLAY
    // =========================================================

    private void PlaySound(
        AudioClip clip,
        float volume)
    {
        if (audioSource == null ||
            clip == null)
        {
            return;
        }


        /*
         * PlayOneShot:
         * âm thanh trước không bị cắt
         * khi âm thanh mới phát.
         */
        audioSource.PlayOneShot(
            clip,
            volume
        );
    }
}