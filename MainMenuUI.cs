using UnityEngine;
using UnityEngine.SceneManagement;

#if UNITY_EDITOR
using System.Reflection;
#endif

public class MainMenuUI : MonoBehaviour
{
    [Header("Scene đầu tiên của game")]
    [SerializeField] private string firstGameScene = "MAP1";

    public void PlayGame()
    {
        Time.timeScale = 1f;

#if UNITY_EDITOR
        ClearConsole();
#endif

        // Xóa checkpoint, coin và key đã lưu trong phiên trước.
        GameSession.BeginNewGame();

        Debug.Log("=== BẮT ĐẦU VÁN CHƠI MỚI ===");

        // Tải mới Scene 1 để reset toàn bộ gameplay.
        SceneManager.LoadScene(firstGameScene);
    }

    public void QuitGame()
    {
        Time.timeScale = 1f;
        GameSession.ClearSession();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

#if UNITY_EDITOR
    private static void ClearConsole()
    {
        Assembly editorAssembly =
            Assembly.GetAssembly(typeof(UnityEditor.Editor));

        System.Type logEntriesType =
            editorAssembly.GetType("UnityEditor.LogEntries");

        MethodInfo clearMethod =
            logEntriesType?.GetMethod(
                "Clear",
                BindingFlags.Static |
                BindingFlags.Public
            );

        clearMethod?.Invoke(null, null);
    }
#endif
}