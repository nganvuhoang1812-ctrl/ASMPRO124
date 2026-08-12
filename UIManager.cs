using UnityEngine;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    [Header("Panels")]
    [SerializeField] private GameObject mainMenuPanel;
    [SerializeField] private GameObject defeatPanel;

    [Header("Gameplay Objects")]
    [SerializeField] private GameObject player;
    [SerializeField] private GameObject gameplayHUD;

    [Header("Start Settings")]
    [SerializeField] private bool showMainMenuAtStart = true;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void Start()
    {
        Time.timeScale = 1f;

        // Từ nút Main Menu trong màn hình Defeat.
        if (GameSession.ShowMainMenuAfterLoad)
        {
            ShowMainMenu();
            GameSession.FinishSceneStart();
            return;
        }

        // Từ nút Play hoặc Retry.
        if (GameSession.StartGameplayAfterLoad)
        {
            StartGameplay();
            GameSession.FinishSceneStart();
            return;
        }

        // Lần đầu mở game.
        if (showMainMenuAtStart)
        {
            ShowMainMenu();
        }
        else
        {
            StartGameplay();
        }
    }

    public void ShowMainMenu()
    {
        Time.timeScale = 1f;

        if (mainMenuPanel != null)
        {
            mainMenuPanel.SetActive(true);
            mainMenuPanel.transform.SetAsLastSibling();
        }

        if (defeatPanel != null)
        {
            defeatPanel.SetActive(false);
        }

        if (player != null)
        {
            player.SetActive(false);
        }

        if (gameplayHUD != null)
        {
            gameplayHUD.SetActive(false);
        }
    }

    public void StartGameplay()
    {
        Time.timeScale = 1f;

        if (mainMenuPanel != null)
        {
            mainMenuPanel.SetActive(false);
        }

        if (defeatPanel != null)
        {
            defeatPanel.SetActive(false);
        }

        if (player != null)
        {
            player.SetActive(true);

            PlayerHealth playerHealth =
                player.GetComponent<PlayerHealth>();

            if (playerHealth != null &&
                !GameSession.IsRetrying)
            {
                playerHealth.ResetHealth();
            }
        }

        if (gameplayHUD != null)
        {
            gameplayHUD.SetActive(true);
        }
    }

    public void ShowDefeat()
    {
        if (mainMenuPanel != null)
        {
            mainMenuPanel.SetActive(false);
        }

        if (defeatPanel != null)
        {
            defeatPanel.SetActive(true);
            defeatPanel.transform.SetAsLastSibling();
        }

        if (gameplayHUD != null)
        {
            gameplayHUD.SetActive(false);
        }

        Time.timeScale = 0f;
    }
}