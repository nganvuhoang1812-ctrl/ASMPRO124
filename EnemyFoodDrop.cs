using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Hệ thống rơi Food của Enemy.
///
/// Chức năng:
/// - Mỗi Food có tỉ lệ rơi riêng.
/// - Mỗi Enemy chỉ rơi tối đa một Food.
/// - Sau khi một Enemy rơi Food, toàn bộ Enemy khác
///   phải chờ cooldown chung.
/// - Cooldown static được reset khi bắt đầu phiên chơi mới.
/// </summary>
public class EnemyFoodDrop : MonoBehaviour
{
    [System.Serializable]
    public class FoodDropEntry
    {
        [Tooltip("Prefab Food sẽ được sinh ra.")]
        public GameObject foodPrefab;

        [Tooltip("Tỉ lệ rơi từ 0 đến 1. Ví dụ 0.2 = 20%.")]
        [Range(0f, 1f)]
        public float dropChance = 0.1f;
    }

    // =========================================================
    // COOLDOWN CHUNG
    // =========================================================

    [Header("===== COOLDOWN RƠI FOOD =====")]

    [Tooltip(
        "Sau khi một Enemy rơi Food, toàn bộ Enemy khác " +
        "phải chờ thời gian này mới có thể rơi tiếp."
    )]
    [SerializeField, Min(0f)]
    private float globalDropCooldown = 30f;

    /*
     * Dùng chung cho tất cả EnemyFoodDrop.
     */
    private static float nextGlobalDropTime;

    // =========================================================
    // ENEMY
    // =========================================================

    [Header("===== ENEMY =====")]

    [Tooltip("EnemyBase nằm trên GameObject này.")]
    [SerializeField]
    private EnemyBase enemy;

    // =========================================================
    // DROP POINT
    // =========================================================

    [Header("===== DROP POINT =====")]

    [Tooltip(
        "Vị trí Food xuất hiện. " +
        "Nếu để trống sẽ dùng vị trí Enemy."
    )]
    [SerializeField]
    private Transform dropPoint;

    // =========================================================
    // FOOD DROP
    // =========================================================

    [Header("===== FOOD DROPS =====")]

    [SerializeField]
    private List<FoodDropEntry> foodDrops =
        new List<FoodDropEntry>();

    [Tooltip("Khoảng lệch ngẫu nhiên theo trục X.")]
    [SerializeField, Min(0f)]
    private float randomSpawnOffsetX = 0.25f;

    private bool hasDropped;

    // =========================================================
    // RESET STATIC KHI BẮT ĐẦU PLAY
    // =========================================================

    /*
     * Cực kỳ quan trọng:
     * Reset cooldown static mỗi lần bắt đầu phiên Play mới,
     * kể cả khi Unity tắt Domain Reload.
     */
    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.SubsystemRegistration
    )]
    private static void ResetGlobalCooldown()
    {
        nextGlobalDropTime = 0f;
    }

    private void Awake()
    {
        if (enemy == null)
        {
            enemy = GetComponent<EnemyBase>();
        }
    }

    private void Update()
    {
        if (hasDropped || enemy == null)
        {
            return;
        }

        if (enemy.IsDead())
        {
            DropFood();
        }
    }

    private void OnDisable()
    {
        /*
         * Nếu Enemy bị Disable ngay sau khi chết,
         * vẫn thử xử lý Drop trước khi object biến mất.
         */
        if (hasDropped ||
            enemy == null ||
            !gameObject.scene.isLoaded)
        {
            return;
        }

        if (enemy.IsDead())
        {
            DropFood();
        }
    }

    // =========================================================
    // DROP FOOD
    // =========================================================

    public void DropFood()
    {
        if (hasDropped)
        {
            return;
        }

        /*
         * Enemy chết chỉ được kiểm tra Drop đúng một lần.
         */
        hasDropped = true;

        if (foodDrops == null ||
            foodDrops.Count == 0)
        {
            Debug.LogWarning(
                $"{gameObject.name}: Chưa có Food trong danh sách.",
                gameObject
            );

            return;
        }

        /*
         * Kiểm tra cooldown chung.
         */
        if (Time.time < nextGlobalDropTime)
        {
            float remainingTime =
                nextGlobalDropTime - Time.time;

            Debug.Log(
                $"{gameObject.name} không rơi Food vì cooldown chung " +
                $"chưa kết thúc. Còn lại: {remainingTime:F1} giây."
            );

            return;
        }

        List<FoodDropEntry> validDrops =
            new List<FoodDropEntry>();

        foreach (FoodDropEntry entry in foodDrops)
        {
            if (entry == null ||
                entry.foodPrefab == null ||
                entry.dropChance <= 0f)
            {
                continue;
            }

            /*
             * Kiểm tra tỉ lệ của từng Food.
             */
            if (Random.value <= entry.dropChance)
            {
                validDrops.Add(entry);
            }
        }

        /*
         * Không Food nào vượt qua tỉ lệ.
         */
        if (validDrops.Count == 0)
        {
            Debug.Log(
                $"{gameObject.name} không trúng tỉ lệ rơi Food."
            );

            return;
        }

        /*
         * Chọn ngẫu nhiên một món trong các Food đã trúng tỉ lệ.
         *
         * Nếu cả 6 món đều để 100%, hệ thống vẫn chỉ chọn
         * ngẫu nhiên một món để tránh rơi cả 6 cùng lúc.
         */
        FoodDropEntry selectedDrop =
            validDrops[
                Random.Range(
                    0,
                    validDrops.Count
                )
            ];

        SpawnFood(
            selectedDrop.foodPrefab
        );

        /*
         * Chỉ bắt đầu cooldown khi Food thật sự được sinh ra.
         */
        nextGlobalDropTime =
            Time.time + globalDropCooldown;

        Debug.Log(
            $"{gameObject.name} đã rơi {selectedDrop.foodPrefab.name}. " +
            $"Food tiếp theo có thể rơi sau " +
            $"{globalDropCooldown:F1} giây."
        );
    }

    // =========================================================
    // SPAWN
    // =========================================================

    private void SpawnFood(
        GameObject foodPrefab)
    {
        Vector3 spawnPosition =
            dropPoint != null
                ? dropPoint.position
                : transform.position;

        spawnPosition.x +=
            Random.Range(
                -randomSpawnOffsetX,
                randomSpawnOffsetX
            );

        Instantiate(
            foodPrefab,
            spawnPosition,
            Quaternion.identity
        );
    }

    // =========================================================
    // HỖ TRỢ TEST
    // =========================================================

    [ContextMenu("Reset Global Food Cooldown")]
    private void ResetCooldownForTesting()
    {
        nextGlobalDropTime = 0f;

        Debug.Log(
            "Đã reset cooldown rơi Food chung."
        );
    }
}