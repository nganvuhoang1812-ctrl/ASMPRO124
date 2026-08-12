using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Collider2D))]
public class Checkpoint : MonoBehaviour
{
    [Header("Checkpoint Identity")]
    [Tooltip("Mỗi checkpoint phải có ID khác nhau.")]
    [SerializeField] private string checkpointID = "Checkpoint_01";

    [Header("Spawn Position")]
    [Tooltip("Player sẽ xuất hiện tại vị trí này khi Retry.")]
    [SerializeField] private Transform respawnPoint;

    [Header("Animation")]
    [SerializeField] private Animator animator;

    [SerializeField] private string saveTrigger = "CheckpointSave";
    [SerializeField] private string resurrectionTrigger = "Resurrection";

    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;

    [Tooltip("Âm thanh phát khi Player lưu checkpoint.")]
    [SerializeField] private AudioClip checkpointSaveClip;

    [Tooltip("Âm thanh phát khi Player hồi sinh tại checkpoint.")]
    [SerializeField] private AudioClip resurrectionClip;

    [Range(0f, 1f)]
    [SerializeField] private float checkpointSaveVolume = 1f;

    [Range(0f, 1f)]
    [SerializeField] private float resurrectionVolume = 1f;

    [Header("Settings")]
    [SerializeField] private bool saveOnlyOnce = true;

    private bool hasBeenActivated;
    private bool isRetryRespawning;

    public string CheckpointID => checkpointID;

    public Vector3 RespawnPosition
    {
        get
        {
            return respawnPoint != null
                ? respawnPoint.position
                : transform.position;
        }
    }

    private void Awake()
    {
        if (animator == null)
            animator = GetComponent<Animator>();

        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();
    }

    /// <summary>
    /// Chờ hết một frame để PlayerFoodEffects.Start() reset xong
    /// rồi mới khôi phục Buff Retry.
    /// </summary>
    private IEnumerator Start()
    {
        yield return null;
        CheckForRetryRespawn();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (isRetryRespawning)
            return;

        PlayerInventory inventory =
            other.GetComponentInParent<PlayerInventory>();

        if (inventory == null)
            return;

        if (saveOnlyOnce && hasBeenActivated)
            return;

        GameSession.SaveCheckpoint(
            SceneManager.GetActiveScene().name,
            checkpointID,
            inventory.Coins,
            inventory.Keys
        );

        hasBeenActivated = true;

        if (animator != null &&
            !string.IsNullOrWhiteSpace(saveTrigger))
        {
            animator.ResetTrigger(resurrectionTrigger);
            animator.SetTrigger(saveTrigger);
        }

        PlayCheckpointSaveSound();
    }

    private void CheckForRetryRespawn()
    {
        if (!GameSession.IsRetrying ||
            !GameSession.HasCheckpoint)
        {
            return;
        }

        string currentScene =
            SceneManager.GetActiveScene().name;

        if (GameSession.CheckpointScene != currentScene ||
            GameSession.CheckpointID != checkpointID)
        {
            return;
        }

        RespawnPlayer();
    }

    private void RespawnPlayer()
    {
        GameObject player =
            GameObject.FindGameObjectWithTag("Player");

        if (player == null)
        {
            Debug.LogWarning(
                "[CHECKPOINT][RETRY] Không tìm thấy Player."
            );

            return;
        }

        isRetryRespawning = true;
        hasBeenActivated = true;

        Rigidbody2D playerRb =
            player.GetComponent<Rigidbody2D>();

        if (playerRb != null)
        {
            playerRb.simulated = true;
            playerRb.linearVelocity = Vector2.zero;
            playerRb.angularVelocity = 0f;
        }

        player.transform.position = RespawnPosition;
        Physics2D.SyncTransforms();

        PlayerInventory inventory =
            player.GetComponent<PlayerInventory>();

        if (inventory == null)
        {
            inventory =
                player.GetComponentInParent<PlayerInventory>();
        }

        int restoredCoins =
            GameSession.GetRespawnCoins();

        int restoredKeys =
            GameSession.GetRespawnKeys();

        if (inventory != null)
        {
            inventory.SetInventory(
                restoredCoins,
                restoredKeys
            );
        }

        /*
         * Khôi phục Buff trước khi hồi đầy máu.
         * Apple có thể tăng Max HP, sau đó RespawnAtCheckpoint()
         * sẽ hồi đầy theo Max HP mới.
         */
        RestorePlayerFoodBuffs(player);
        RestorePlayerHealth(player);

        if (animator != null &&
            !string.IsNullOrWhiteSpace(resurrectionTrigger))
        {
            animator.ResetTrigger(saveTrigger);
            animator.SetTrigger(resurrectionTrigger);
        }

        PlayResurrectionSound();

        Debug.Log(
            $"[CHECKPOINT][RETRY RESPAWN] " +
            $"ID={checkpointID} | " +
            $"Coins={restoredCoins} | Keys={restoredKeys} | " +
            $"Position={RespawnPosition}"
        );

        GameSession.FinishRetry();
        isRetryRespawning = false;
    }

    private void RestorePlayerFoodBuffs(GameObject player)
    {
        if (!GameSession.HasRetryPlayerState)
            return;

        PlayerFoodEffects foodEffects =
            player.GetComponent<PlayerFoodEffects>();

        if (foodEffects == null)
        {
            foodEffects =
                player.GetComponentInParent<PlayerFoodEffects>();
        }

        if (foodEffects != null)
        {
            foodEffects.RestoreSessionState(
                GameSession.RetryFoodBuffs
            );
        }
        else
        {
            Debug.LogWarning(
                "[FOOD][RETRY] Player chưa có PlayerFoodEffects."
            );
        }
    }

    private void RestorePlayerHealth(GameObject player)
    {
        PlayerHealth health =
            player.GetComponent<PlayerHealth>();

        if (health == null)
        {
            health =
                player.GetComponentInParent<PlayerHealth>();
        }

        if (health != null)
        {
            health.RespawnAtCheckpoint();
        }
    }

    private void PlayCheckpointSaveSound()
    {
        if (audioSource == null ||
            checkpointSaveClip == null)
        {
            return;
        }

        audioSource.PlayOneShot(
            checkpointSaveClip,
            checkpointSaveVolume
        );
    }

    private void PlayResurrectionSound()
    {
        if (audioSource == null ||
            resurrectionClip == null)
        {
            return;
        }

        audioSource.PlayOneShot(
            resurrectionClip,
            resurrectionVolume
        );
    }

#if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        Gizmos.color = Color.cyan;

        Vector3 position =
            respawnPoint != null
                ? respawnPoint.position
                : transform.position;

        Gizmos.DrawWireSphere(position, 0.25f);
        Gizmos.DrawLine(transform.position, position);
    }
#endif
}