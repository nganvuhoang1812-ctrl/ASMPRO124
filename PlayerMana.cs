using UnityEngine;
using UnityEngine.UI;

public class PlayerMana : MonoBehaviour
{
    // =========================================================
    // MANA PLAYER
    // =========================================================

    [Header("Mana Player")]
    [SerializeField] private float maxMana = 75f;
    [SerializeField] private float currentMana = 75f;

    [Header("Hồi Mana")]
    [SerializeField] private float manaRegenPerSecond = 8f;

    [Header("UI Mana")]
    [SerializeField] private Image manaBarImage;

    private void Start()
    {
        currentMana = maxMana;
        UpdateManaUI();
    }

    private void Update()
    {
        RecoverMana();
    }

    // =========================================================
    // CODE AI VIẾT: HỒI MANA
    // =========================================================

    private void RecoverMana()
    {
        if (currentMana >= maxMana)
        {
            return;
        }

        currentMana += manaRegenPerSecond * Time.deltaTime;

        if (currentMana > maxMana)
        {
            currentMana = maxMana;
        }

        UpdateManaUI();
    }

    // =========================================================
    // CODE AI VIẾT: DÙNG MANA
    // =========================================================

    public bool TryUseMana(float amount)
    {
        if (currentMana < amount)
        {
            Debug.Log("Không đủ mana!");
            return false;
        }

        currentMana -= amount;

        if (currentMana < 0f)
        {
            currentMana = 0f;
        }

        UpdateManaUI();

        return true;
    }

    // =========================================================
    // CODE AI VIẾT: CỘNG MANA
    // =========================================================

    public void AddMana(float amount)
    {
        currentMana += amount;

        if (currentMana > maxMana)
        {
            currentMana = maxMana;
        }

        UpdateManaUI();
    }

    // =========================================================
    // CODE AI VIẾT: CẬP NHẬT UI
    // =========================================================

    private void UpdateManaUI()
    {
        if (manaBarImage == null)
        {
            return;
        }

        manaBarImage.fillAmount =
            currentMana / maxMana;
    }

    public float GetCurrentMana()
    {
        return currentMana;
    }

    public float GetMaxMana()
    {
        return maxMana;
    }
}