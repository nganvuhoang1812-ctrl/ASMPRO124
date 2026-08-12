using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Tooltip thông tin Food:
/// - Hiện phía trên con trỏ.
/// - Không nhấp nháy.
/// - Dùng đúng hệ tọa độ của object cha nên không bị chạy sang bên trái.
/// - Tự giới hạn bên trong vùng UI cha.
/// </summary>
[RequireComponent(typeof(RectTransform))]
[RequireComponent(typeof(CanvasGroup))]
public class ShopTooltipUI : MonoBehaviour
{
    [Header("===== TOOLTIP UI =====")]

    [SerializeField] private Canvas shopCanvas;
    [SerializeField] private Image itemIcon;
    [SerializeField] private TMP_Text itemNameText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private TMP_Text priceText;
    [SerializeField] private GameObject coinsIcon;

    [Header("===== VỊ TRÍ =====")]

    [Tooltip("X = lệch ngang, Y dương = nằm phía trên con trỏ.")]
    [SerializeField] private Vector2 pointerOffset =
        new Vector2(0f, 50f);

    [SerializeField] private bool clampInsideCanvas = true;

    private RectTransform tooltipRect;
    private RectTransform parentRect;
    private CanvasGroup canvasGroup;

    private bool isVisible;

    private void Awake()
    {
        tooltipRect = GetComponent<RectTransform>();
        parentRect = tooltipRect.parent as RectTransform;
        canvasGroup = GetComponent<CanvasGroup>();

        if (shopCanvas == null)
            shopCanvas = GetComponentInParent<Canvas>();

        /*
         * Pivot ở giữa cạnh dưới:
         * toàn bộ bảng Tooltip sẽ mở lên phía trên con trỏ.
         */
        tooltipRect.pivot = new Vector2(0.5f, 0f);
        tooltipRect.localScale = Vector3.one;

        /*
         * Tooltip tuyệt đối không chặn Raycast.
         * Nhờ vậy khi Tooltip đi qua con trỏ sẽ không bị nhấp nháy.
         */
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        DisableRaycastsOnChildren();
        Hide();
    }

    private void Update()
    {
        if (isVisible)
            FollowPointer();
    }

    public void Show(ShopItemData item)
    {
        if (item == null)
        {
            Hide();
            return;
        }

        if (itemIcon != null)
        {
            itemIcon.sprite = item.icon;
            itemIcon.enabled = item.icon != null;
            itemIcon.preserveAspect = true;
        }

        if (itemNameText != null)
            itemNameText.text = item.itemName;

        if (descriptionText != null)
            descriptionText.text = item.description;

        if (priceText != null)
            priceText.text = item.price.ToString();

        if (coinsIcon != null)
            coinsIcon.SetActive(true);

        transform.SetAsLastSibling();

        isVisible = true;
        canvasGroup.alpha = 1f;

        FollowPointer();
    }

    public void Hide()
    {
        isVisible = false;

        if (canvasGroup == null)
            return;

        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;
    }

    private void FollowPointer()
    {
        if (tooltipRect == null ||
            parentRect == null ||
            shopCanvas == null)
        {
            return;
        }

        Camera uiCamera = null;

        if (shopCanvas.renderMode !=
            RenderMode.ScreenSpaceOverlay)
        {
            uiCamera = shopCanvas.worldCamera;
        }

        /*
         * Quan trọng:
         * Chuyển vị trí chuột sang hệ tọa độ của parent TooltipPanel,
         * không chuyển sang Canvas rồi gán vào anchoredPosition.
         */
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                parentRect,
                Input.mousePosition,
                uiCamera,
                out Vector2 localPointerPosition))
        {
            return;
        }

        Vector2 targetPosition =
            localPointerPosition + pointerOffset;

        if (clampInsideCanvas)
        {
            targetPosition =
                ClampInsideParent(targetPosition);
        }

        Vector3 currentLocalPosition =
            tooltipRect.localPosition;

        tooltipRect.localPosition =
            new Vector3(
                targetPosition.x,
                targetPosition.y,
                currentLocalPosition.z
            );
    }

    private Vector2 ClampInsideParent(
        Vector2 targetPosition)
    {
        Rect bounds = parentRect.rect;

        Vector2 tooltipSize =
            tooltipRect.rect.size;

        Vector2 pivot =
            tooltipRect.pivot;

        float scaleX =
            Mathf.Abs(tooltipRect.localScale.x);

        float scaleY =
            Mathf.Abs(tooltipRect.localScale.y);

        float width =
            tooltipSize.x * scaleX;

        float height =
            tooltipSize.y * scaleY;

        float minX =
            bounds.xMin + width * pivot.x;

        float maxX =
            bounds.xMax - width * (1f - pivot.x);

        float minY =
            bounds.yMin + height * pivot.y;

        float maxY =
            bounds.yMax - height * (1f - pivot.y);

        /*
         * Tránh Mathf.Clamp bị sai nếu Tooltip lớn hơn parent.
         */
        if (minX <= maxX)
        {
            targetPosition.x =
                Mathf.Clamp(
                    targetPosition.x,
                    minX,
                    maxX
                );
        }

        if (minY <= maxY)
        {
            targetPosition.y =
                Mathf.Clamp(
                    targetPosition.y,
                    minY,
                    maxY
                );
        }

        return targetPosition;
    }

    private void DisableRaycastsOnChildren()
    {
        Graphic[] graphics =
            GetComponentsInChildren<Graphic>(true);

        foreach (Graphic graphic in graphics)
            graphic.raycastTarget = false;
    }
}