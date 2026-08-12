using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Magic Merchant:
/// - Nhấn E để mở Shop.
/// - Mỗi NPC chỉ cho mở 3 lần; lần thứ 4 sẽ Destroy NPC.
/// - Mỗi Slot random độc lập theo Sale Weight nên có thể trùng Food.
/// - Mỗi Merchant tự có ID: Merchant_01, Merchant_02, Merchant_03...
/// - Mỗi Merchant tự có 5 lượt Refresh riêng.
/// - Refresh thứ hai có thể kích hoạt sự kiện Sold Out ngẫu nhiên.
/// </summary>
[RequireComponent(typeof(Collider2D))]
[RequireComponent(typeof(AudioSource))]
[RequireComponent(typeof(ShopSceneRefreshState))]
public class MagicMerchantShop : MonoBehaviour
{
    private static MagicMerchantShop activeMerchant;

    [Header("===== ID TỰ ĐỘNG =====")]

    [Tooltip(
        "Được code tự tạo theo thứ tự Merchant trong Hierarchy. " +
        "Không cần nhập thủ công."
    )]
    [SerializeField, HideInInspector]
    private string automaticMerchantID;

    [Header("===== TƯƠNG TÁC NPC =====")]
    [SerializeField] private KeyCode interactKey = KeyCode.E;
    [SerializeField] private GameObject interactHint;
    [SerializeField, Min(1)] private int maxShopOpenTimes = 3;
    [SerializeField] private bool destroyNpcAfterLimit = true;
    [SerializeField] private bool pauseGameWhenOpen = true;

    [Header("===== UI SHOP =====")]
    [SerializeField] private GameObject shopPanel;
    [SerializeField] private ShopSlotUI[] shopSlots = new ShopSlotUI[3];
    [SerializeField] private TMP_Text playerCoinsText;
    [SerializeField] private TMP_Text refreshCountText;
    [SerializeField] private TMP_Text refreshCostText;
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private Button refreshButton;
    [SerializeField] private Button closeButton;

    [Header("===== ÂM THANH SHOP =====")]

    [Tooltip("AudioSource dùng riêng cho âm thanh mua hàng và Refresh.")]
    [SerializeField] private AudioSource shopAudioSource;

    [Tooltip("Âm thanh phát khi mua Food thành công.")]
    [SerializeField] private AudioClip buySuccessClip;

    [Tooltip("Âm thanh phát khi Refresh thành công.")]
    [SerializeField] private AudioClip refreshSuccessClip;

    [Tooltip("Âm thanh phát khi Player bấm Buy nhưng không đủ Coins.")]
    [SerializeField] private AudioClip notEnoughCoinsClip;

    [Tooltip("Âm lượng chung của âm thanh Shop.")]
    [SerializeField, Range(0f, 1f)] private float shopSoundVolume = 1f;

    [Header("===== CẢNH BÁO KHÔNG ĐỦ COINS =====")]

    [Tooltip("Màu nháy của Item được chọn và số Coins hiện tại.")]
    [SerializeField] private Color insufficientCoinsFlashColor = Color.red;

    [Tooltip("Số lần nháy đỏ khi không đủ Coins.")]
    [SerializeField, Min(1)] private int insufficientCoinsFlashCount = 3;

    [Tooltip(
        "Thời gian giữa mỗi lần đổi màu. " +
        "Dùng thời gian thực nên vẫn chạy khi Shop pause game."
    )]
    [SerializeField, Min(0.02f)] private float insufficientCoinsFlashInterval = 0.12f;

    [Header("===== FOOD CÓ THỂ BÁN =====")]
    [SerializeField] private List<ShopItemData> availableFoods = new List<ShopItemData>();

    [Header("===== REFRESH RIÊNG TỰ ĐỘNG =====")]
    [SerializeField, HideInInspector]
    private ShopSceneRefreshState sceneRefreshState;

    [Header("===== SỰ KIỆN SOLD OUT =====")]
    [Tooltip("Sự kiện được kiểm tra sau lần Refresh thứ mấy trong Scene.")]
    [SerializeField, Min(1)] private int soldOutEventRefreshNumber = 2;

    [Tooltip("Xác suất sự kiện xảy ra ở lần Refresh đã chọn.")]
    [SerializeField, Range(0f, 1f)] private float soldOutEventChance = 0.5f;

    [Tooltip("Trọng số Sold Out đúng 1 Slot.")]
    [SerializeField, Min(0f)] private float oneSoldOutWeight = 50f;

    [Tooltip("Trọng số Sold Out đúng 2 Slot.")]
    [SerializeField, Min(0f)] private float twoSoldOutWeight = 35f;

    [Tooltip("Trọng số Sold Out cả 3 Slot.")]
    [SerializeField, Min(0f)] private float threeSoldOutWeight = 15f;

    private PlayerInventory playerInventory;
    private PlayerFoodEffects playerFoodEffects;

    private readonly ShopItemData[] currentItems = new ShopItemData[3];
    private readonly bool[] soldSlots = new bool[3];

    private bool playerInside;
    private bool shopIsOpen;
    private bool stockGenerated;

    private int playerColliderCount;
    private int shopOpenCount;
    private float previousTimeScale = 1f;

    private Coroutine playerCoinsFlashCoroutine;
    private Color playerCoinsNormalColor = Color.white;

    private bool markedDestroyed;

    private void Reset()
    {
        RefreshAutomaticMerchantID();
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        RefreshAutomaticMerchantID();
    }
#endif

    private void Awake()
    {
        RefreshAutomaticMerchantID();
        EnsureOwnRefreshState();

        Collider2D interactionCollider = GetComponent<Collider2D>();
        interactionCollider.isTrigger = true;

        if (shopAudioSource == null)
            shopAudioSource = GetComponent<AudioSource>();

        if (shopAudioSource != null)
            shopAudioSource.playOnAwake = false;

        if (playerCoinsText != null)
            playerCoinsNormalColor = playerCoinsText.color;

        if (shopPanel != null)
            shopPanel.SetActive(false);

        if (interactHint != null)
            interactHint.SetActive(false);

        if (refreshButton != null)
        {
            refreshButton.onClick.RemoveListener(OnRefreshButtonPressed);
            refreshButton.onClick.AddListener(OnRefreshButtonPressed);
        }

        if (closeButton != null)
        {
            closeButton.onClick.RemoveListener(CloseShop);
            closeButton.onClick.AddListener(CloseShop);
        }

        ClearShopUI();
    }

    private void Start()
    {
        RestorePersistentState();
    }

    private void Update()
    {
        if (!playerInside || !Input.GetKeyDown(interactKey))
            return;

        if (shopIsOpen)
        {
            CloseShop();
            return;
        }

        TryOpenShop();
    }

    private void OnDestroy()
    {
        StopPlayerCoinsFlash();

        if (refreshButton != null)
            refreshButton.onClick.RemoveListener(OnRefreshButtonPressed);

        if (closeButton != null)
            closeButton.onClick.RemoveListener(CloseShop);

        if (activeMerchant == this)
        {
            CloseShop();
            activeMerchant = null;
        }
    }

    private void TryOpenShop()
    {
        if (shopOpenCount >= maxShopOpenTimes)
        {
            Debug.Log(
                $"[SHOP][DESTROY] {PersistentMerchantID} " +
                $"đã mở đủ {maxShopOpenTimes} lần."
            );

            CloseShop();

            if (destroyNpcAfterLimit)
            {
                markedDestroyed = true;
                SavePersistentState(true);
                Destroy(gameObject);
            }

            return;
        }

        if (!ValidateReferences())
            return;

        if (activeMerchant != null && activeMerchant != this)
            activeMerchant.CloseShop();

        activeMerchant = this;
        shopOpenCount++;
        shopIsOpen = true;
        shopPanel.SetActive(true);

        if (!stockGenerated)
            GenerateNewStock();
        else
            DisplayCurrentStock();

        UpdateAllShopUI();

        SetMessage(
            $"[SHOP][OPEN] {PersistentMerchantID} | " +
            $"Lần {shopOpenCount}/{maxShopOpenTimes}"
        );

        SavePersistentState();

        if (pauseGameWhenOpen)
        {
            previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;
        }
    }

    public void CloseShop()
    {
        if (!shopIsOpen)
            return;

        shopIsOpen = false;

        StopPlayerCoinsFlash();

        if (shopSlots != null)
        {
            foreach (ShopSlotUI slot in shopSlots)
            {
                if (slot != null)
                    slot.StopInsufficientCoinsFlash();
            }
        }

        if (shopPanel != null)
            shopPanel.SetActive(false);

        if (pauseGameWhenOpen)
            Time.timeScale = previousTimeScale;

        if (activeMerchant == this)
            activeMerchant = null;

        SavePersistentState();
    }

    private bool ValidateReferences()
    {
        if (shopPanel == null)
        {
            Debug.LogError($"{name}: chưa gắn Shop Panel.", gameObject);
            return false;
        }

        if (playerInventory == null || playerFoodEffects == null)
        {
            Debug.LogError($"{name}: không tìm thấy PlayerInventory hoặc PlayerFoodEffects.", gameObject);
            return false;
        }

        if (sceneRefreshState == null)
        {
            EnsureOwnRefreshState();

            if (sceneRefreshState == null)
            {
                Debug.LogError(
                    $"{name}: không thể tạo ShopSceneRefreshState.",
                    gameObject
                );

                return false;
            }
        }

        if (shopSlots == null || shopSlots.Length != 3)
        {
            Debug.LogError($"{name}: Shop Slots phải có đúng 3 phần tử.", gameObject);
            return false;
        }

        return true;
    }

    private void GenerateNewStock()
    {
        for (int i = 0; i < 3; i++)
        {
            currentItems[i] = GetRandomFoodByWeight();
            soldSlots[i] = false;
        }

        stockGenerated = true;
        DisplayCurrentStock();
        SavePersistentState();

        Debug.Log(
            $"[SHOP][STOCK SAVE] {PersistentMerchantID} " +
            "đã lưu 3 Item hiện tại."
        );
    }

    private ShopItemData GetRandomFoodByWeight()
    {
        float totalWeight = 0f;

        foreach (ShopItemData food in availableFoods)
        {
            if (food == null || food.foodType == FoodType.AppleWorm || food.saleWeight <= 0f)
                continue;

            totalWeight += food.saleWeight;
        }

        if (totalWeight <= 0f)
        {
            Debug.LogError($"{name}: không có Food hợp lệ để random.", gameObject);
            return null;
        }

        float randomValue = Random.Range(0f, totalWeight);
        float accumulatedWeight = 0f;

        foreach (ShopItemData food in availableFoods)
        {
            if (food == null || food.foodType == FoodType.AppleWorm || food.saleWeight <= 0f)
                continue;

            accumulatedWeight += food.saleWeight;

            if (randomValue <= accumulatedWeight)
                return food;
        }

        return null;
    }

    private void DisplayCurrentStock()
    {
        for (int i = 0; i < 3; i++)
        {
            if (shopSlots[i] == null)
                continue;

            int capturedIndex = i;
            shopSlots[i].ShowItem(currentItems[i], () => BuyFood(capturedIndex));

            if (soldSlots[i])
                shopSlots[i].SetSoldOut();
        }
    }

    private void BuyFood(int slotIndex)
    {
        if (activeMerchant != this || !shopIsOpen)
            return;

        if (slotIndex < 0 || slotIndex >= 3 || soldSlots[slotIndex])
            return;

        ShopItemData item = currentItems[slotIndex];
        if (item == null)
            return;

        if (!playerInventory.HasEnoughCoins(item.price))
        {
            // Phát âm thanh báo thiếu Coins.
            PlayShopSound(notEnoughCoinsClip);

            /*
             * Item vừa bấm và số Coins hiện tại cùng nháy đỏ.
             * Dùng realtime để vẫn chạy khi Time.timeScale = 0.
             */
            if (shopSlots[slotIndex] != null)
            {
                shopSlots[slotIndex].FlashInsufficientCoins(
                    insufficientCoinsFlashColor,
                    insufficientCoinsFlashCount,
                    insufficientCoinsFlashInterval
                );
            }

            FlashPlayerCoinsText();

            SetMessage(
                $"Không đủ Coins. Cần {item.price}, " +
                $"hiện có {playerInventory.Coins}."
            );

            return;
        }

        if (!playerInventory.TrySpendCoins(item.price))
        {
            SetMessage("Thanh toán thất bại.");
            return;
        }

        // Food mua từ NPC phải dùng ApplyShopFood().
        playerFoodEffects.ApplyShopFood(item.foodType);

        // Chỉ phát âm thanh khi mua thành công.
        PlayShopSound(buySuccessClip);

        soldSlots[slotIndex] = true;
        shopSlots[slotIndex].SetSoldOut();

        UpdateCoinsUI();
        UpdateRefreshUI();
        SavePersistentState();

        SetMessage(
            $"[SHOP][BUY] {item.itemName} | " +
            $"Giá={item.price} | Coins còn={playerInventory.Coins}"
        );
    }

    private void OnRefreshButtonPressed()
    {
        if (activeMerchant == this && shopIsOpen)
            RefreshShop();
    }

    public void RefreshShop()
    {
        if (sceneRefreshState == null || playerInventory == null)
            return;

        if (!sceneRefreshState.CanRefresh)
        {
            SetMessage("Đã hết lượt Refresh trong Scene.");
            UpdateRefreshUI();
            return;
        }

        int refreshCost = sceneRefreshState.RefreshCost;

        if (!playerInventory.HasEnoughCoins(refreshCost))
        {
            SetMessage($"Không đủ Coins để Refresh. Cần {refreshCost}, hiện có {playerInventory.Coins}.");
            return;
        }

        if (!playerInventory.TrySpendCoins(refreshCost))
        {
            SetMessage("Không thể thanh toán Refresh.");
            return;
        }

        if (!sceneRefreshState.TryConsumeRefresh())
        {
            playerInventory.AddCoins(refreshCost);
            SetMessage("Không thể Refresh. Coins đã được hoàn lại.");
            return;
        }

        GenerateNewStock();
        TryTriggerSoldOutEvent();

        // Chỉ phát âm thanh sau khi đã trừ Coins và Refresh thành công.
        PlayShopSound(refreshSuccessClip);

        UpdateAllShopUI();
        SavePersistentState();

        SetMessage(
            $"[SHOP][REFRESH] Còn " +
            $"{sceneRefreshState.RemainingRefreshes}/" +
            $"{sceneRefreshState.MaxRefreshesPerScene} lượt."
        );
    }

    private void TryTriggerSoldOutEvent()
    {
        if (sceneRefreshState.UsedRefreshes != soldOutEventRefreshNumber)
            return;

        if (Random.value > soldOutEventChance)
            return;

        int soldOutCount = GetRandomSoldOutCount();
        List<int> indexes = new List<int> { 0, 1, 2 };

        for (int i = 0; i < indexes.Count; i++)
        {
            int randomIndex = Random.Range(i, indexes.Count);
            (indexes[i], indexes[randomIndex]) = (indexes[randomIndex], indexes[i]);
        }

        for (int i = 0; i < soldOutCount; i++)
        {
            int slotIndex = indexes[i];
            soldSlots[slotIndex] = true;
            shopSlots[slotIndex].SetSoldOut();
        }

        SetMessage($"Sự kiện Sold Out: {soldOutCount}/3 Slot đã hết hàng.");
    }

    private int GetRandomSoldOutCount()
    {
        float totalWeight = oneSoldOutWeight + twoSoldOutWeight + threeSoldOutWeight;
        if (totalWeight <= 0f)
            return 1;

        float value = Random.Range(0f, totalWeight);

        if (value < oneSoldOutWeight)
            return 1;

        value -= oneSoldOutWeight;

        if (value < twoSoldOutWeight)
            return 2;

        return 3;
    }

    private void UpdateAllShopUI()
    {
        UpdateCoinsUI();
        UpdateRefreshUI();
    }

    private void UpdateCoinsUI()
    {
        if (playerCoinsText != null && playerInventory != null)
            playerCoinsText.text = playerInventory.Coins.ToString();
    }

    private void UpdateRefreshUI()
    {
        if (sceneRefreshState == null)
            return;

        if (refreshCountText != null)
            refreshCountText.text = sceneRefreshState.RemainingRefreshes + "/" + sceneRefreshState.MaxRefreshesPerScene;

        if (refreshCostText != null)
            refreshCostText.text = sceneRefreshState.RefreshCost.ToString();

        if (refreshButton != null)
        {
            refreshButton.interactable =
                sceneRefreshState.CanRefresh &&
                playerInventory != null &&
                playerInventory.HasEnoughCoins(sceneRefreshState.RefreshCost);
        }
    }

    // =========================================================
    // ID VÀ REFRESH TỰ ĐỘNG
    // =========================================================

    /// <summary>
    /// Tự tạo Merchant_01, Merchant_02, Merchant_03...
    /// dựa trên thứ tự ổn định trong Hierarchy của Scene.
    /// </summary>
    private void RefreshAutomaticMerchantID()
    {
        MagicMerchantShop[] allMerchants =
            FindObjectsByType<MagicMerchantShop>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None
            );

        List<MagicMerchantShop> sceneMerchants =
            new List<MagicMerchantShop>();

        foreach (MagicMerchantShop merchant in allMerchants)
        {
            if (merchant != null &&
                merchant.gameObject.scene ==
                gameObject.scene)
            {
                sceneMerchants.Add(merchant);
            }
        }

        sceneMerchants.Sort(
            CompareMerchantHierarchyOrder
        );

        int index =
            sceneMerchants.IndexOf(this);

        if (index < 0)
            index = 0;

        automaticMerchantID =
            $"Merchant_{index + 1:00}";
    }

    private static int CompareMerchantHierarchyOrder(
        MagicMerchantShop first,
        MagicMerchantShop second)
    {
        string firstPath =
            GetHierarchySortPath(first.transform);

        string secondPath =
            GetHierarchySortPath(second.transform);

        return System.String.CompareOrdinal(
            firstPath,
            secondPath
        );
    }

    private static string GetHierarchySortPath(
        Transform target)
    {
        List<string> pathParts =
            new List<string>();

        Transform current = target;

        while (current != null)
        {
            pathParts.Add(
                $"{current.GetSiblingIndex():D5}_" +
                current.name
            );

            current = current.parent;
        }

        pathParts.Reverse();

        return string.Join("/", pathParts);
    }

    /// <summary>
    /// Mỗi Merchant luôn dùng ShopSceneRefreshState
    /// nằm trên chính GameObject của nó.
    /// Không cần kéo reference và không dùng chung với NPC khác.
    /// </summary>
    private void EnsureOwnRefreshState()
    {
        sceneRefreshState =
            GetComponent<ShopSceneRefreshState>();

        if (sceneRefreshState == null)
        {
            sceneRefreshState =
                gameObject.AddComponent<
                    ShopSceneRefreshState
                >();
        }

        sceneRefreshState.BindToMerchant(this);
    }

    // =========================================================
    // LƯU / KHÔI PHỤC TRẠNG THÁI SHOP
    // =========================================================

    /// <summary>
    /// ID tự động ổn định theo thứ tự của Merchant trong Hierarchy.
    /// Ví dụ: Merchant_01, Merchant_02, Merchant_03...
    /// </summary>
    public string PersistentMerchantID
    {
        get
        {
            if (string.IsNullOrWhiteSpace(
                    automaticMerchantID))
            {
                RefreshAutomaticMerchantID();
            }

            return automaticMerchantID;
        }
    }

    private void SavePersistentState(
        bool destroyed = false)
    {
        GameSession.MerchantState state =
            new GameSession.MerchantState
            {
                stockGenerated = stockGenerated,
                shopOpenCount = shopOpenCount,
                destroyed = destroyed || markedDestroyed,
                itemIDs = new string[3],
                soldSlots = new bool[3]
            };

        for (int i = 0; i < 3; i++)
        {
            ShopItemData item =
                currentItems[i];

            state.itemIDs[i] =
                item != null
                    ? item.itemID
                    : string.Empty;

            state.soldSlots[i] =
                soldSlots[i];
        }

        GameSession.SaveMerchantState(
            SceneManager.GetActiveScene().name,
            PersistentMerchantID,
            state
        );
    }

    private void RestorePersistentState()
    {
        if (!GameSession.TryGetMerchantState(
                SceneManager.GetActiveScene().name,
                PersistentMerchantID,
                out GameSession.MerchantState state))
        {
            return;
        }

        markedDestroyed = state.destroyed;

        if (markedDestroyed)
        {
            Debug.Log(
                $"[SHOP][RESTORE] {PersistentMerchantID} " +
                "đã biến mất từ trước Retry."
            );

            Destroy(gameObject);
            return;
        }

        shopOpenCount =
            Mathf.Max(0, state.shopOpenCount);

        stockGenerated =
            state.stockGenerated;

        bool allItemsRestored =
            stockGenerated;

        for (int i = 0; i < 3; i++)
        {
            string savedItemID =
                state.itemIDs != null &&
                i < state.itemIDs.Length
                    ? state.itemIDs[i]
                    : string.Empty;

            currentItems[i] =
                FindFoodByID(savedItemID);

            soldSlots[i] =
                state.soldSlots != null &&
                i < state.soldSlots.Length &&
                state.soldSlots[i];

            if (stockGenerated &&
                currentItems[i] == null)
            {
                allItemsRestored = false;
            }
        }

        /*
         * Nếu Asset Food bị đổi ID hoặc bị xóa,
         * lần mở Shop tiếp theo sẽ random lại an toàn.
         */
        if (stockGenerated && !allItemsRestored)
        {
            stockGenerated = false;

            for (int i = 0; i < 3; i++)
            {
                currentItems[i] = null;
                soldSlots[i] = false;
            }
        }

        Debug.Log(
            $"[SHOP][RESTORE] {PersistentMerchantID} | " +
            $"Open={shopOpenCount}/{maxShopOpenTimes} | " +
            $"Stock={(stockGenerated ? "RESTORED" : "EMPTY")}"
        );
    }

    private ShopItemData FindFoodByID(
        string savedItemID)
    {
        if (string.IsNullOrWhiteSpace(savedItemID))
            return null;

        foreach (ShopItemData food in availableFoods)
        {
            if (food != null &&
                food.itemID == savedItemID)
            {
                return food;
            }
        }

        return null;
    }

    // =========================================================
    // ÂM THANH SHOP
    // =========================================================

    private void PlayShopSound(AudioClip clip)
    {
        if (shopAudioSource == null || clip == null)
            return;

        /*
         * PlayOneShot vẫn phát bình thường khi Shop đang pause game
         * bằng Time.timeScale = 0.
         */
        shopAudioSource.PlayOneShot(
            clip,
            shopSoundVolume
        );
    }

    // =========================================================
    // NHÁY ĐỎ KHI KHÔNG ĐỦ COINS
    // =========================================================

    private void FlashPlayerCoinsText()
    {
        if (playerCoinsText == null)
            return;

        StopPlayerCoinsFlash();

        playerCoinsFlashCoroutine =
            StartCoroutine(
                PlayerCoinsFlashCoroutine()
            );
    }

    private IEnumerator PlayerCoinsFlashCoroutine()
    {
        for (int i = 0;
             i < insufficientCoinsFlashCount;
             i++)
        {
            if (playerCoinsText == null)
                yield break;

            playerCoinsText.color =
                insufficientCoinsFlashColor;

            yield return new WaitForSecondsRealtime(
                insufficientCoinsFlashInterval
            );

            playerCoinsText.color =
                playerCoinsNormalColor;

            yield return new WaitForSecondsRealtime(
                insufficientCoinsFlashInterval
            );
        }

        if (playerCoinsText != null)
            playerCoinsText.color = playerCoinsNormalColor;

        playerCoinsFlashCoroutine = null;
    }

    private void StopPlayerCoinsFlash()
    {
        if (playerCoinsFlashCoroutine != null)
        {
            StopCoroutine(playerCoinsFlashCoroutine);
            playerCoinsFlashCoroutine = null;
        }

        if (playerCoinsText != null)
            playerCoinsText.color = playerCoinsNormalColor;
    }

    private void SetMessage(string message)
    {
        if (messageText != null)
            messageText.text = message;

        Debug.Log(message);
    }

    private void ClearShopUI()
    {
        if (shopSlots == null)
            return;

        foreach (ShopSlotUI slot in shopSlots)
        {
            if (slot != null)
                slot.ClearSlot();
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        PlayerInventory foundInventory = other.GetComponentInParent<PlayerInventory>();
        if (foundInventory == null)
            return;

        PlayerFoodEffects foundFoodEffects = foundInventory.GetComponent<PlayerFoodEffects>();
        if (foundFoodEffects == null)
        {
            Debug.LogError("Player chưa có PlayerFoodEffects.", foundInventory);
            return;
        }

        if (playerInventory != foundInventory)
        {
            playerInventory = foundInventory;
            playerFoodEffects = foundFoodEffects;
            playerColliderCount = 0;
        }

        playerColliderCount++;
        playerInside = true;

        if (interactHint != null)
            interactHint.SetActive(true);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        PlayerInventory foundInventory = other.GetComponentInParent<PlayerInventory>();

        if (foundInventory == null || foundInventory != playerInventory)
            return;

        playerColliderCount = Mathf.Max(0, playerColliderCount - 1);

        if (playerColliderCount > 0)
            return;

        playerInside = false;

        if (interactHint != null)
            interactHint.SetActive(false);

        CloseShop();
        playerInventory = null;
        playerFoodEffects = null;
    }
}