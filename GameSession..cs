using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Dữ liệu phiên chơi tồn tại khi Scene được tải lại.
///
/// Hệ thống lưu:
/// - Checkpoint hiện tại.
/// - Coins/Keys hiện tại tại thời điểm bấm Retry.
/// - Buff Food đã mua.
/// - Trạng thái từng Merchant.
/// - Số lượt Refresh dùng chung.
/// </summary>
public static class GameSession
{
    public static string FirstGameScene = "MAP1";

    // =========================================================
    // CHECKPOINT
    // =========================================================

    public static bool HasCheckpoint { get; private set; }
    public static string CheckpointScene { get; private set; }
    public static string CheckpointID { get; private set; }

    public static int SavedCoins { get; private set; }
    public static int SavedKeys { get; private set; }

    // =========================================================
    // TRẠNG THÁI PLAYER TẠI THỜI ĐIỂM RETRY
    // =========================================================

    public static bool HasRetryPlayerState { get; private set; }

    public static int RetryCoins { get; private set; }
    public static int RetryKeys { get; private set; }

    public static FoodBuffState RetryFoodBuffs { get; private set; }

    // =========================================================
    // TRẠNG THÁI LOAD SCENE
    // =========================================================

    public static bool IsRetrying { get; private set; }

    public static bool StartGameplayAfterLoad { get; private set; }
    public static bool ShowMainMenuAfterLoad { get; private set; }

    // =========================================================
    // DỮ LIỆU FOOD BUFF
    // =========================================================

    [Serializable]
    public struct FoodBuffState
    {
        public int appleStacks;
        public int cherryStacks;
        public int steakStacks;

        public float chickenLegTimeRemaining;

        public bool wineActive;
        public bool wineEmergencyChargeAvailable;
        public bool wineEmergencyHealing;
        public float wineHealAccumulator;

        public bool HasAnyBuff =>
            appleStacks > 0 ||
            cherryStacks > 0 ||
            steakStacks > 0 ||
            chickenLegTimeRemaining > 0f ||
            wineActive;
    }

    // =========================================================
    // DỮ LIỆU MERCHANT
    // =========================================================

    [Serializable]
    public sealed class MerchantState
    {
        public bool stockGenerated;
        public int shopOpenCount;
        public bool destroyed;

        public string[] itemIDs = new string[3];
        public bool[] soldSlots = new bool[3];

        public MerchantState Clone()
        {
            MerchantState copy = new MerchantState
            {
                stockGenerated = stockGenerated,
                shopOpenCount = shopOpenCount,
                destroyed = destroyed,
                itemIDs = new string[3],
                soldSlots = new bool[3]
            };

            for (int i = 0; i < 3; i++)
            {
                copy.itemIDs[i] =
                    itemIDs != null && i < itemIDs.Length
                        ? itemIDs[i]
                        : string.Empty;

                copy.soldSlots[i] =
                    soldSlots != null && i < soldSlots.Length &&
                    soldSlots[i];
            }

            return copy;
        }
    }

    private static readonly Dictionary<string, MerchantState>
        merchantStates =
            new Dictionary<string, MerchantState>();

    private static readonly Dictionary<string, int>
        shopRefreshStates =
            new Dictionary<string, int>();

    // =========================================================
    // CHECKPOINT
    // =========================================================

    public static void SaveCheckpoint(
        string sceneName,
        string checkpointID,
        int coins,
        int keys)
    {
        HasCheckpoint = true;

        CheckpointScene =
            sceneName ?? string.Empty;

        CheckpointID =
            checkpointID ?? string.Empty;

        SavedCoins = Mathf.Max(0, coins);
        SavedKeys = Mathf.Max(0, keys);

        Debug.Log(
            $"[CHECKPOINT][SAVE] ID={CheckpointID} | " +
            $"Scene={CheckpointScene} | " +
            $"Coins={SavedCoins} | Keys={SavedKeys}"
        );
    }

    // =========================================================
    // PLAYER RETRY SNAPSHOT
    // =========================================================

    /// <summary>
    /// Gọi ngay trước khi tải lại Scene bằng nút Retry.
    /// Giá trị này ưu tiên hơn Coins/Keys đã lưu tại Checkpoint.
    /// </summary>
    public static void CaptureRetryPlayerState(
        int coins,
        int keys,
        FoodBuffState foodBuffs)
    {
        HasRetryPlayerState = true;

        RetryCoins = Mathf.Max(0, coins);
        RetryKeys = Mathf.Max(0, keys);
        RetryFoodBuffs = foodBuffs;

        Debug.Log(
            $"[DEFEAT][SAVE RETRY STATE] " +
            $"Coins={RetryCoins} | Keys={RetryKeys} | " +
            $"Apple={foodBuffs.appleStacks} | " +
            $"Cherry={foodBuffs.cherryStacks} | " +
            $"Steak={foodBuffs.steakStacks} | " +
            $"ChickenLeg={foodBuffs.chickenLegTimeRemaining:F1}s | " +
            $"Wine={(foodBuffs.wineActive ? "ON" : "OFF")}"
        );
    }

    public static int GetRespawnCoins()
    {
        return HasRetryPlayerState
            ? RetryCoins
            : SavedCoins;
    }

    public static int GetRespawnKeys()
    {
        return HasRetryPlayerState
            ? RetryKeys
            : SavedKeys;
    }

    // =========================================================
    // RETRY / NEW GAME / MAIN MENU
    // =========================================================

    public static void BeginRetry()
    {
        IsRetrying = true;
        StartGameplayAfterLoad = true;
        ShowMainMenuAfterLoad = false;

        Debug.Log(
            $"[DEFEAT][RETRY BEGIN] " +
            $"Scene={CheckpointScene} | " +
            $"Checkpoint={CheckpointID}"
        );
    }

    public static void BeginNewGame()
    {
        ClearAllGameplayData();

        IsRetrying = false;
        StartGameplayAfterLoad = true;
        ShowMainMenuAfterLoad = false;

        Debug.Log("[SESSION][NEW GAME] Bắt đầu phiên chơi mới.");
    }

    public static void BeginReturnToMainMenu()
    {
        ClearAllGameplayData();

        IsRetrying = false;
        StartGameplayAfterLoad = false;
        ShowMainMenuAfterLoad = true;

        Debug.Log(
            "[SESSION][MAIN MENU] Đã xóa dữ liệu phiên chơi."
        );
    }

    public static void FinishRetry()
    {
        IsRetrying = false;

        /*
         * Dữ liệu đã được áp vào Player mới.
         * Xóa snapshot tạm để lần load Scene bình thường sau đó
         * không vô tình dùng lại dữ liệu Retry.
         */
        HasRetryPlayerState = false;
        RetryCoins = 0;
        RetryKeys = 0;
        RetryFoodBuffs = default;

        Debug.Log("[DEFEAT][RETRY COMPLETE] Khôi phục hoàn tất.");
    }

    public static void FinishSceneStart()
    {
        StartGameplayAfterLoad = false;
        ShowMainMenuAfterLoad = false;
    }

    public static void ClearSession()
    {
        ClearAllGameplayData();

        IsRetrying = false;
        StartGameplayAfterLoad = false;
        ShowMainMenuAfterLoad = false;

        Debug.Log("[SESSION][CLEAR] Đã xóa toàn bộ dữ liệu.");
    }

    // =========================================================
    // MERCHANT STATE
    // =========================================================

    public static void SaveMerchantState(
        string sceneName,
        string merchantID,
        MerchantState state)
    {
        if (state == null)
            return;

        string key =
            BuildStateKey(sceneName, merchantID);

        merchantStates[key] =
            state.Clone();
    }

    public static bool TryGetMerchantState(
        string sceneName,
        string merchantID,
        out MerchantState state)
    {
        string key =
            BuildStateKey(sceneName, merchantID);

        if (merchantStates.TryGetValue(
                key,
                out MerchantState storedState))
        {
            state = storedState.Clone();
            return true;
        }

        state = null;
        return false;
    }

    // =========================================================
    // SHARED SHOP REFRESH STATE
    // =========================================================

    public static void SaveShopRefreshState(
        string sceneName,
        string refreshStateID,
        int usedRefreshes)
    {
        string key =
            BuildStateKey(sceneName, refreshStateID);

        shopRefreshStates[key] =
            Mathf.Max(0, usedRefreshes);
    }

    public static bool TryGetShopRefreshState(
        string sceneName,
        string refreshStateID,
        out int usedRefreshes)
    {
        string key =
            BuildStateKey(sceneName, refreshStateID);

        return shopRefreshStates.TryGetValue(
            key,
            out usedRefreshes
        );
    }

    // =========================================================
    // CLEAR
    // =========================================================

    private static void ClearAllGameplayData()
    {
        HasCheckpoint = false;

        CheckpointScene = string.Empty;
        CheckpointID = string.Empty;

        SavedCoins = 0;
        SavedKeys = 0;

        HasRetryPlayerState = false;
        RetryCoins = 0;
        RetryKeys = 0;
        RetryFoodBuffs = default;

        merchantStates.Clear();
        shopRefreshStates.Clear();
    }

    private static string BuildStateKey(
        string sceneName,
        string stateID)
    {
        string safeScene =
            string.IsNullOrWhiteSpace(sceneName)
                ? "UnknownScene"
                : sceneName.Trim();

        string safeID =
            string.IsNullOrWhiteSpace(stateID)
                ? "UnnamedState"
                : stateID.Trim();

        return safeScene + "::" + safeID;
    }
}