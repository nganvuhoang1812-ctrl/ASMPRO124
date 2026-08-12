using UnityEngine;
using UnityEngine.SceneManagement;

public class DefeatUI : MonoBehaviour
{
    [Header("Scene đầu tiên của game")]
    [SerializeField] private string firstGameScene = "MAP1";

    [Header("UI")]
    [SerializeField] private GameObject defeatPanel;

    private bool isLoading;

    public void Retry()
    {
        if (isLoading)
            return;

        isLoading = true;
        Time.timeScale = 1f;

        /*
         * Lưu Coins, Keys và Buff ngay tại lúc bấm Retry.
         * Không dùng lại Coins cũ tại thời điểm chạm Checkpoint.
         */
        CaptureCurrentPlayerState();

        if (GameSession.HasCheckpoint)
        {
            string checkpointScene =
                GameSession.CheckpointScene;

            Debug.Log(
                $"[DEFEAT][RETRY BUTTON] " +
                $"Tải lại Scene={checkpointScene} | " +
                $"Checkpoint={GameSession.CheckpointID}"
            );

            GameSession.BeginRetry();
            SceneManager.LoadScene(checkpointScene);
        }
        else
        {
            Debug.Log(
                "[DEFEAT][RETRY BUTTON] Chưa có Checkpoint, " +
                "bắt đầu New Game."
            );

            GameSession.BeginNewGame();
            SceneManager.LoadScene(firstGameScene);
        }
    }

    public void ReturnToMainMenu()
    {
        if (isLoading)
            return;

        isLoading = true;
        Time.timeScale = 1f;

        Debug.Log(
            "[DEFEAT][MAIN MENU] Trở về Main Menu " +
            "và xóa dữ liệu phiên chơi."
        );

        GameSession.BeginReturnToMainMenu();
        SceneManager.LoadScene(firstGameScene);
    }

    public void Show()
    {
        if (defeatPanel != null)
        {
            defeatPanel.SetActive(true);
            defeatPanel.transform.SetAsLastSibling();
        }
        else
        {
            gameObject.SetActive(true);
        }

        Debug.Log("[DEFEAT][SHOW] Player đã bị hạ.");
    }

    public void Hide()
    {
        if (defeatPanel != null)
            defeatPanel.SetActive(false);
        else
            gameObject.SetActive(false);
    }

    private void CaptureCurrentPlayerState()
    {
        GameObject player =
            GameObject.FindGameObjectWithTag("Player");

        if (player == null)
        {
            Debug.LogWarning(
                "[DEFEAT][SAVE RETRY STATE] " +
                "Không tìm thấy Player. " +
                "Sẽ dùng dữ liệu tại Checkpoint."
            );

            return;
        }

        PlayerInventory inventory =
            player.GetComponent<PlayerInventory>();

        if (inventory == null)
        {
            inventory =
                player.GetComponentInParent<PlayerInventory>();
        }

        PlayerFoodEffects foodEffects =
            player.GetComponent<PlayerFoodEffects>();

        if (foodEffects == null)
        {
            foodEffects =
                player.GetComponentInParent<PlayerFoodEffects>();
        }

        int coins =
            inventory != null
                ? inventory.Coins
                : GameSession.SavedCoins;

        int keys =
            inventory != null
                ? inventory.Keys
                : GameSession.SavedKeys;

        GameSession.FoodBuffState foodState =
            foodEffects != null
                ? foodEffects.CreateSessionState()
                : default;

        GameSession.CaptureRetryPlayerState(
            coins,
            keys,
            foodState
        );
    }
}