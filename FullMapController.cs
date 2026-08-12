using UnityEngine;

public class FullMapController : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private GameObject fullMapPanel;
    [SerializeField] private RectTransform mapDisplay;
    [SerializeField] private RectTransform playerMarker;

    [Header("Scene")]
    [SerializeField] private Transform player;
    [SerializeField] private Camera fullMapCamera;

    [Header("Thiết lập")]
    [SerializeField] private KeyCode mapKey = KeyCode.M;
    [SerializeField] private bool pauseGameWhenOpen = true;
    [SerializeField] private bool clampMarkerInsideMap = true;

    private bool isMapOpen;

    private void Awake()
    {
        // Manager phải luôn hoạt động.
        enabled = true;
    }

    private void Start()
    {
        CloseMap();
    }

    private void Update()
    {
        if (Input.GetKeyDown(mapKey))
        {
            Debug.Log("Nhấn M - đổi trạng thái bản đồ");
            ToggleMap();
        }

        if (isMapOpen)
        {
            UpdatePlayerMarker();
        }
    }

    private void ToggleMap()
    {
        if (isMapOpen)
        {
            CloseMap();
        }
        else
        {
            OpenMap();
        }
    }

    private void OpenMap()
    {
        if (fullMapPanel == null)
        {
            Debug.LogError("Chưa gán Full Map Panel", this);
            return;
        }

        isMapOpen = true;
        fullMapPanel.SetActive(true);

        if (pauseGameWhenOpen)
        {
            Time.timeScale = 0f;
        }

        Canvas.ForceUpdateCanvases();
        UpdatePlayerMarker();
    }

    private void CloseMap()
    {
        isMapOpen = false;

        if (fullMapPanel != null)
        {
            fullMapPanel.SetActive(false);
        }

        if (pauseGameWhenOpen)
        {
            Time.timeScale = 1f;
        }
    }

    private void UpdatePlayerMarker()
    {
        if (player == null)
        {
            Debug.LogWarning("Chưa gán Player", this);
            return;
        }

        if (fullMapCamera == null)
        {
            Debug.LogWarning("Chưa gán Full Map Camera", this);
            return;
        }

        if (mapDisplay == null || playerMarker == null)
        {
            Debug.LogWarning("Chưa gán Map Display hoặc Player Marker", this);
            return;
        }

        Vector3 viewport =
            fullMapCamera.WorldToViewportPoint(player.position);

        float width = mapDisplay.rect.width;
        float height = mapDisplay.rect.height;

        float x = (viewport.x - 0.5f) * width;
        float y = (viewport.y - 0.5f) * height;

        if (clampMarkerInsideMap)
        {
            float halfMarkerWidth =
                playerMarker.rect.width * 0.5f;

            float halfMarkerHeight =
                playerMarker.rect.height * 0.5f;

            x = Mathf.Clamp(
                x,
                -width * 0.5f + halfMarkerWidth,
                width * 0.5f - halfMarkerWidth
            );

            y = Mathf.Clamp(
                y,
                -height * 0.5f + halfMarkerHeight,
                height * 0.5f - halfMarkerHeight
            );
        }

        playerMarker.anchoredPosition = new Vector2(x, y);
    }

    private void OnDisable()
    {
        // Không để game mắc kẹt ở trạng thái pause.
        Time.timeScale = 1f;
    }

    private void OnDestroy()
    {
        Time.timeScale = 1f;
    }
}