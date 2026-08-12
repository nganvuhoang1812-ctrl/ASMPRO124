using UnityEngine;
using TMPro;

public class PlayerInventory : MonoBehaviour
{
    [Header("Số lượng hiện tại")]
    [SerializeField] private int startingCoins = 0;
    [SerializeField] private int startingKeys = 0;

    public int Coins { get; private set; }
    public int Keys { get; private set; }

    [Header("UI Hiển thị")]
    [SerializeField] private TMP_Text coinsText;
    [SerializeField] private TMP_Text keysText;

    private void Start()
    {
        Coins = Mathf.Max(0, startingCoins);
        Keys = Mathf.Max(0, startingKeys);

        UpdateUI();
    }

    // =========================
    // COINS
    // =========================

    public void AddCoins(int amount)
    {
        if (amount < 0)
            return;

        Coins += amount;

        Debug.Log(
            $"Nhận được {amount} coins. Tổng coins: {Coins}"
        );

        UpdateUI();
    }

    /// <summary>
    /// Kiểm tra Player có đủ Coins hay không.
    /// </summary>
    public bool HasEnoughCoins(int amount)
    {
        if (amount < 0)
            return false;

        return Coins >= amount;
    }

    /// <summary>
    /// Trừ Coins khi mua vật phẩm.
    /// Trả về true nếu mua thành công.
    /// </summary>
    public bool TrySpendCoins(int amount)
    {
        if (amount < 0)
        {
            Debug.LogWarning("Số Coins cần trừ không được nhỏ hơn 0.");
            return false;
        }

        if (Coins < amount)
        {
            Debug.Log(
                $"Không đủ Coins! Cần {amount}, hiện có {Coins}."
            );

            return false;
        }

        Coins -= amount;

        Debug.Log(
            $"Đã sử dụng {amount} Coins. Còn lại: {Coins}"
        );

        UpdateUI();

        return true;
    }

    // =========================
    // KEYS
    // =========================

    public void AddKey(int amount = 1)
    {
        if (amount <= 0)
            return;

        Keys += amount;

        Debug.Log(
            $"Nhận được {amount} key. Số key hiện tại: {Keys}"
        );

        UpdateUI();
    }

    public bool TryUseKey()
    {
        if (Keys <= 0)
        {
            Debug.Log("Không có key để mở rương vàng!");
            return false;
        }

        Keys--;

        Debug.Log(
            $"Đã dùng 1 key. Số key còn lại: {Keys}"
        );

        UpdateUI();

        return true;
    }

    // =========================
    // KHÔI PHỤC DỮ LIỆU
    // =========================

    public void SetInventory(int coins, int keys)
    {
        Coins = Mathf.Max(0, coins);
        Keys = Mathf.Max(0, keys);

        UpdateUI();

        Debug.Log(
            $"Đã khôi phục inventory. Coins: {Coins}, Keys: {Keys}"
        );
    }

    // =========================
    // UI
    // =========================

    private void UpdateUI()
    {
        if (coinsText != null)
        {
coinsText.text = FormatNumber(Coins);
        }

        if (keysText != null)
        {
            keysText.text = FormatNumber(Keys);
        }
    }

    private string FormatNumber(int value)
    {
        if (value >= 1000000)
        {
            return (value / 1000000f).ToString("0.#") + "M";
        }

        if (value >= 1000)
        {
            return (value / 1000f).ToString("0.#") + "K";
        }

        return value.ToString();
    }
}
