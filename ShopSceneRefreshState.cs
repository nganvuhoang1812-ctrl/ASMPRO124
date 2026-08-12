using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Quản lý Refresh riêng cho từng Merchant.
///
/// Không cần nhập Refresh State ID.
/// ID được lấy tự động từ MagicMerchantShop:
/// Merchant_01_Refresh, Merchant_02_Refresh...
/// </summary>
public class ShopSceneRefreshState : MonoBehaviour
{
    [Header("===== REFRESH RIÊNG CHO MERCHANT =====")]

    [SerializeField, Min(1)]
    private int maxRefreshesPerScene = 5;

    [SerializeField, Min(0)]
    private int refreshCost = 20;

    private MagicMerchantShop ownerMerchant;
    private int usedRefreshes;
    private bool stateRestored;

    public int MaxRefreshesPerScene =>
        maxRefreshesPerScene;

    public int RefreshCost =>
        refreshCost;

    public int UsedRefreshes =>
        usedRefreshes;

    public int RemainingRefreshes =>
        Mathf.Max(
            0,
            maxRefreshesPerScene - usedRefreshes
        );

    public bool CanRefresh =>
        usedRefreshes < maxRefreshesPerScene;

    private string RefreshStateID
    {
        get
        {
            ResolveOwnerMerchant();

            if (ownerMerchant != null)
            {
                return
                    ownerMerchant.PersistentMerchantID +
                    "_Refresh";
            }

            /*
             * Fallback hiếm khi xảy ra.
             * Dùng tên GameObject để tránh null.
             */
            return gameObject.name + "_Refresh";
        }
    }

    private void Awake()
    {
        ResolveOwnerMerchant();
        RestoreState();
    }

    /// <summary>
    /// MagicMerchantShop gọi hàm này tự động.
    /// Không cần gắn reference trong Inspector.
    /// </summary>
    public void BindToMerchant(
        MagicMerchantShop merchant)
    {
        ownerMerchant = merchant;

        if (!stateRestored)
            RestoreState();
    }

    public bool TryConsumeRefresh()
    {
        if (!CanRefresh)
            return false;

        usedRefreshes++;
        SaveState();

        Debug.Log(
            $"[SHOP][REFRESH SAVE] " +
            $"{RefreshStateID} | " +
            $"Đã dùng={usedRefreshes}/" +
            $"{maxRefreshesPerScene}"
        );

        return true;
    }

    public void ResetRefreshes()
    {
        usedRefreshes = 0;
        SaveState();

        Debug.Log(
            $"[SHOP][REFRESH RESET] " +
            $"{RefreshStateID}"
        );
    }

    private void ResolveOwnerMerchant()
    {
        if (ownerMerchant != null)
            return;

        ownerMerchant =
            GetComponent<MagicMerchantShop>();

        if (ownerMerchant == null)
        {
            ownerMerchant =
                GetComponentInParent<
                    MagicMerchantShop
                >();
        }
    }

    private void RestoreState()
    {
        if (stateRestored)
            return;

        string sceneName =
            SceneManager.GetActiveScene().name;

        if (GameSession.TryGetShopRefreshState(
                sceneName,
                RefreshStateID,
                out int savedUsedRefreshes))
        {
            usedRefreshes =
                Mathf.Clamp(
                    savedUsedRefreshes,
                    0,
                    maxRefreshesPerScene
                );

            Debug.Log(
                $"[SHOP][REFRESH RESTORE] " +
                $"{RefreshStateID} | " +
                $"Đã dùng={usedRefreshes}/" +
                $"{maxRefreshesPerScene}"
            );
        }
        else
        {
            usedRefreshes = 0;
            SaveState();
        }

        stateRestored = true;
    }

    private void SaveState()
    {
        GameSession.SaveShopRefreshState(
            SceneManager.GetActiveScene().name,
            RefreshStateID,
            usedRefreshes
        );
    }
}