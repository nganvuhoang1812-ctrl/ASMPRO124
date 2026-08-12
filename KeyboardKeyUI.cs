using UnityEngine;
using UnityEngine.UI;

public class KeyboardKeyUI : MonoBehaviour
{
    [Header("Phím cần kiểm tra")]
    [SerializeField] private KeyCode key;

    [Header("Hiệu ứng khi nhấn")]
    [SerializeField] private float pressedScale = 0.85f;

    [SerializeField] private Color normalColor = Color.white;

    [SerializeField] private Color pressedColor =
        new Color(0.7f, 0.7f, 0.7f, 1f);

    [Header("UI")]
    [SerializeField] private Image keyImage;

    private Vector3 originalScale;

    private void Awake()
    {
        if (keyImage == null)
        {
            keyImage = GetComponent<Image>();
        }

        originalScale = transform.localScale;
    }

    private void Update()
    {
        if (Input.GetKey(key))
        {
            ShowPressed();
        }
        else
        {
            ShowNormal();
        }
    }

    private void ShowPressed()
    {
        transform.localScale =
            originalScale * pressedScale;

        if (keyImage != null)
        {
            keyImage.color = pressedColor;
        }
    }

    private void ShowNormal()
    {
        transform.localScale = originalScale;

        if (keyImage != null)
        {
            keyImage.color = normalColor;
        }
    }
}