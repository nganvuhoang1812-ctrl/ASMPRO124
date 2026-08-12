using System.Collections;
using UnityEngine;

public class ArrowTrapShooter : MonoBehaviour
{
    [Header("Prefab mũi tên")]
    [SerializeField] private GameObject arrowPrefab;

    [Header("3 vị trí bắn tương ứng 3 lỗ")]
    [SerializeField] private Transform shootPoint1;
    [SerializeField] private Transform shootPoint2;
    [SerializeField] private Transform shootPoint3;

    [Header("Hướng bắn")]
    [SerializeField] private Vector2 shootDirection = Vector2.right;

    [Header("Thời gian giữa mỗi lần bắn")]
    [SerializeField] private float shootInterval = 1f;

    [Header("Animation bẫy")]
    [SerializeField] private Animator animator;

    private int currentShootPointIndex;

    private static readonly int ShootHash =
        Animator.StringToHash("Shoot");

    private void Awake()
    {
        if (animator == null)
        {
            animator = GetComponent<Animator>();
        }
    }

    private void Start()
    {
        StartCoroutine(ShootLoop());
    }

    private IEnumerator ShootLoop()
    {
        while (true)
        {
            PlayShootAnimation();

            yield return new WaitForSeconds(shootInterval);
        }
    }

    private void PlayShootAnimation()
    {
        if (animator == null)
        {
            ShootOneArrow();
            return;
        }

        animator.ResetTrigger(ShootHash);
        animator.SetTrigger(ShootHash);
    }

    /*
     * Gắn hàm này vào Animation Event
     * tại đúng frame trap bắn mũi tên.
     */
    public void AnimationEvent_ShootOneArrow()
    {
        ShootOneArrow();
    }

    private void ShootOneArrow()
    {
        if (arrowPrefab == null)
        {
            Debug.LogWarning("Chưa gắn Arrow Prefab cho bẫy!");
            return;
        }

        Vector2 direction = shootDirection.normalized;

        if (direction == Vector2.zero)
        {
            direction = Vector2.right;
        }

        Transform selectedShootPoint =
            GetCurrentShootPoint();

        if (selectedShootPoint == null)
        {
            Debug.LogWarning("Chưa gắn đủ Shoot Point cho bẫy!");
            return;
        }

        SpawnArrow(selectedShootPoint, direction);

        ChangeToNextShootPoint();
    }

    private Transform GetCurrentShootPoint()
    {
        if (currentShootPointIndex == 0)
        {
            return shootPoint1;
        }

        if (currentShootPointIndex == 1)
        {
            return shootPoint2;
        }

        return shootPoint3;
    }

    private void ChangeToNextShootPoint()
    {
        currentShootPointIndex++;

        if (currentShootPointIndex > 2)
        {
            currentShootPointIndex = 0;
        }
    }

    private void SpawnArrow(
        Transform shootPoint,
        Vector2 direction)
    {
        GameObject arrowObject = Instantiate(
            arrowPrefab,
            shootPoint.position,
            Quaternion.identity
        );

        TrapArrow arrow =
            arrowObject.GetComponent<TrapArrow>();

        if (arrow != null)
        {
            arrow.SetDirection(direction);
        }
    }
}