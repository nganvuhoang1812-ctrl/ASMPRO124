using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Điều khiển một Slot Shop theo đúng cấu trúc:
///
/// Slot_1 / Slot_2 / Slot_3
/// ├── SoldButton   (Button + Image hiển thị Food)
/// ├── PriceText    (TMP_Text)
/// │   └── Coins    (Image)
/// └── SoldOutText  (TMP_Text)
///
/// Khi đưa chuột vào Slot, ShopTooltipUI sẽ hiện thông tin Food.
/// </summary>
public class ShopSlotUI :
    MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler
{
    [Header("===== UI SLOT =====")]

    [SerializeField] private Button soldButton;
    [SerializeField] private Image itemIcon;
    [SerializeField] private TMP_Text priceText;
    [SerializeField] private Image coinsIcon;
    [SerializeField] private TMP_Text soldOutText;

    [Header("===== THÔNG TIN KHI HOVER =====")]

    [Tooltip(
        "Cả 3 Slot kéo cùng một TooltipPanel " +
        "có component ShopTooltipUI vào đây."
    )]
    [SerializeField] private ShopTooltipUI tooltipUI;

    private ShopItemData currentItem;
    private Action currentBuyAction;
    private bool isSoldOut;
    private bool pointerInside;

    private Coroutine insufficientCoinsFlashCoroutine;
    private Color normalItemIconColor = Color.white;
    private Color normalPriceTextColor = Color.white;

    public ShopItemData CurrentItem => currentItem;
    public bool IsSoldOut => isSoldOut;

    private void Reset()
    {
        FindOwnChildren(true);
        FindTooltipAutomatically();
        ConfigureHoverRaycasts();
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        FindOwnChildren(true);
        FindTooltipAutomatically();
        ConfigureHoverRaycasts();
    }
#endif

    private void Awake()
    {
        FindOwnChildren(true);
        FindTooltipAutomatically();
        ConfigureHoverRaycasts();

        if (itemIcon != null)
            normalItemIconColor = itemIcon.color;

        if (priceText != null)
            normalPriceTextColor = priceText.color;

        if (soldButton != null)
        {
            soldButton.onClick.RemoveListener(
                OnBuyPressed
            );

            soldButton.onClick.AddListener(
                OnBuyPressed
            );

            soldButton.transition =
                Selectable.Transition.ColorTint;

            soldButton.targetGraphic = itemIcon;

            soldButton.navigation =
                new Navigation
                {
                    mode = Navigation.Mode.None
                };
        }

        ClearSlot();

        if (tooltipUI == null)
        {
            Debug.LogWarning(
                $"{name}: không tìm thấy ShopTooltipUI trong ShopCanvas.",
                gameObject
            );
        }
    }

    private void FindOwnChildren(
        bool forceReplace)
    {
        Transform buttonTransform =
            transform.Find("SoldButton");

        Transform priceTransform =
            transform.Find("PriceText");

        Transform coinTransform =
            transform.Find("PriceText/Coins");

        Transform soldOutTransform =
            transform.Find("SoldOutText");

        if (forceReplace ||
            soldButton == null)
        {
            soldButton =
                buttonTransform != null
                    ? buttonTransform
                        .GetComponent<Button>()
                    : null;
        }

        if (forceReplace ||
            itemIcon == null)
        {
            itemIcon =
                buttonTransform != null
                    ? buttonTransform
                        .GetComponent<Image>()
                    : null;
        }

        if (forceReplace ||
            priceText == null)
        {
            priceText =
                priceTransform != null
                    ? priceTransform
                        .GetComponent<TMP_Text>()
                    : null;
        }

        if (forceReplace ||
            coinsIcon == null)
        {
            coinsIcon =
                coinTransform != null
                    ? coinTransform
                        .GetComponent<Image>()
                    : null;
        }

        if (forceReplace ||
            soldOutText == null)
        {
            soldOutText =
                soldOutTransform != null
                    ? soldOutTransform
                        .GetComponent<TMP_Text>()
                    : null;
        }
    }

    /// <summary>
    /// Tự tìm TooltipPanel trong cùng ShopCanvas.
    /// Nhờ vậy Slot_1, Slot_2 và Slot_3 không cần kéo thủ công
    /// nếu trường Tooltip UI đang bị bỏ trống.
    /// </summary>
    private void FindTooltipAutomatically()
    {
        if (tooltipUI != null)
            return;

        Canvas canvas =
            GetComponentInParent<Canvas>();

        if (canvas != null)
        {
            tooltipUI =
                canvas.GetComponentInChildren<ShopTooltipUI>(
                    true
                );
        }
    }

    /// <summary>
    /// Chỉ Image của nút Food nhận Raycast.
    /// PriceText, Coins và SoldOutText không được chặn Hover.
    /// </summary>
    private void ConfigureHoverRaycasts()
    {
        if (itemIcon != null)
            itemIcon.raycastTarget = true;

        if (priceText != null)
            priceText.raycastTarget = false;

        if (coinsIcon != null)
            coinsIcon.raycastTarget = false;

        if (soldOutText != null)
            soldOutText.raycastTarget = false;
    }

    /// <summary>
    /// Hiển thị Food mới lên Slot.
    /// </summary>
    public void ShowItem(
        ShopItemData item,
        Action buyAction)
    {
        StopInsufficientCoinsFlash();

        currentItem = item;
        currentBuyAction = buyAction;
        isSoldOut = false;

        if (currentItem == null)
        {
            ClearSlot();
            return;
        }

        if (itemIcon != null)
        {
            itemIcon.enabled = true;
            itemIcon.color = normalItemIconColor;
            itemIcon.sprite = currentItem.icon;
            itemIcon.preserveAspect = true;
        }

        if (priceText != null)
        {
            priceText.gameObject.SetActive(true);
            priceText.color = normalPriceTextColor;
            priceText.text =
                currentItem.price.ToString();
        }

        if (coinsIcon != null)
        {
            coinsIcon.gameObject.SetActive(true);
        }

        if (soldOutText != null)
        {
            soldOutText.gameObject.SetActive(false);
        }

        if (soldButton != null)
        {
            soldButton.interactable = true;
        }

        RefreshTooltipIfPointerInside();
    }

    /// <summary>
    /// Đánh dấu Slot đã hết hàng.
    /// Tooltip vẫn có thể hiện thông tin của Food đã Sold Out.
    /// </summary>
    public void SetSoldOut()
    {
        StopInsufficientCoinsFlash();

        if (currentItem == null)
        {
            return;
        }

        isSoldOut = true;
        currentBuyAction = null;

        if (soldButton != null)
        {
            soldButton.interactable = false;
        }

        if (priceText != null)
        {
            priceText.gameObject.SetActive(false);
        }

        if (coinsIcon != null)
        {
            coinsIcon.gameObject.SetActive(false);
        }

        if (soldOutText != null)
        {
            soldOutText.text = "SoldOut";
            soldOutText.gameObject.SetActive(true);
        }

        RefreshTooltipIfPointerInside();
    }

    /// <summary>
    /// Xóa nội dung Slot trước khi Shop tạo hàng.
    /// </summary>
    public void ClearSlot()
    {
        StopInsufficientCoinsFlash();

        currentItem = null;
        currentBuyAction = null;
        isSoldOut = false;

        if (itemIcon != null)
        {
            itemIcon.sprite = null;
            itemIcon.enabled = false;
            itemIcon.color = normalItemIconColor;
        }

        if (priceText != null)
        {
            priceText.text = "";
            priceText.color = normalPriceTextColor;
            priceText.gameObject.SetActive(false);
        }

        if (coinsIcon != null)
        {
            coinsIcon.gameObject.SetActive(false);
        }

        if (soldOutText != null)
        {
            soldOutText.gameObject.SetActive(false);
        }

        if (soldButton != null)
        {
            soldButton.interactable = false;
        }

        if (pointerInside &&
            tooltipUI != null)
        {
            tooltipUI.Hide();
        }
    }

    private void OnBuyPressed()
    {
        if (currentItem == null ||
            isSoldOut ||
            currentBuyAction == null)
        {
            return;
        }

        currentBuyAction.Invoke();
    }

    // =========================================================
    // NHÁY ĐỎ KHI KHÔNG ĐỦ COINS
    // =========================================================

    /// <summary>
    /// Làm giá của Item được bấm nháy đỏ, không đổi màu icon.
    /// Dùng WaitForSecondsRealtime nên vẫn chạy khi Shop pause game.
    /// </summary>
    public void FlashInsufficientCoins(
        Color flashColor,
        int flashCount,
        float flashInterval)
    {
        if (currentItem == null || isSoldOut)
            return;

        StopInsufficientCoinsFlash();

        insufficientCoinsFlashCoroutine =
            StartCoroutine(
                InsufficientCoinsFlashCoroutine(
                    flashColor,
                    Mathf.Max(1, flashCount),
                    Mathf.Max(0.02f, flashInterval)
                )
            );
    }

    private IEnumerator InsufficientCoinsFlashCoroutine(
        Color flashColor,
        int flashCount,
        float flashInterval)
    {
        for (int i = 0; i < flashCount; i++)
        {
            SetItemWarningColor(flashColor);

            yield return new WaitForSecondsRealtime(
                flashInterval
            );

            RestoreItemNormalColor();

            yield return new WaitForSecondsRealtime(
                flashInterval
            );
        }

        RestoreItemNormalColor();
        insufficientCoinsFlashCoroutine = null;
    }

    public void StopInsufficientCoinsFlash()
    {
        if (insufficientCoinsFlashCoroutine != null)
        {
            StopCoroutine(
                insufficientCoinsFlashCoroutine
            );

            insufficientCoinsFlashCoroutine = null;
        }

        RestoreItemNormalColor();
    }

    private void SetItemWarningColor(Color warningColor)
    {
        /*
         * Chỉ làm giá của Item nháy đỏ.
         * Không đổi màu icon Food để giữ nguyên màu Sprite.
         */
        if (priceText != null)
            priceText.color = warningColor;
    }

    private void RestoreItemNormalColor()
    {
        /*
         * Icon luôn giữ nguyên màu ban đầu.
         * Chỉ trả màu PriceText về bình thường.
         */
        if (itemIcon != null)
            itemIcon.color = normalItemIconColor;

        if (priceText != null)
            priceText.color = normalPriceTextColor;
    }

    // =========================================================
    // HOVER TOOLTIP
    // =========================================================

    public void OnPointerEnter(
        PointerEventData eventData)
    {
        pointerInside = true;

        if (tooltipUI != null &&
            currentItem != null)
        {
            tooltipUI.Show(currentItem);
        }
    }

    public void OnPointerExit(
        PointerEventData eventData)
    {
        pointerInside = false;

        if (tooltipUI != null)
        {
            tooltipUI.Hide();
        }
    }

    private void RefreshTooltipIfPointerInside()
    {
        if (!pointerInside ||
            tooltipUI == null)
        {
            return;
        }

        if (currentItem == null)
        {
            tooltipUI.Hide();
        }
        else
        {
            tooltipUI.Show(currentItem);
        }
    }

    private void OnDisable()
    {
        StopInsufficientCoinsFlash();

        pointerInside = false;

        if (tooltipUI != null)
        {
            tooltipUI.Hide();
        }
    }

    private void OnDestroy()
    {
        StopInsufficientCoinsFlash();

        if (soldButton != null)
        {
            soldButton.onClick.RemoveListener(
                OnBuyPressed
            );
        }
    }
}