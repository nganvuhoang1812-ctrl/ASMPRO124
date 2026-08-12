using UnityEngine;

/// <summary>
/// Tự đặt hiệu ứng Skill sát mặt đất khi được tạo.
///
/// Gắn script này vào GameObject gốc của Prefab Dark-Bolt.
/// </summary>
[DefaultExecutionOrder(-1000)]
public class SkillGroundSnap : MonoBehaviour
{
    [Header("===== MẶT ĐẤT =====")]

    [Tooltip("Chọn Layer Ground.")]
    [SerializeField] private LayerMask groundLayer;

    [Tooltip(
        "Điểm dưới cùng của hiệu ứng. " +
        "Nên tạo Empty con tên GroundPoint."
    )]
    [SerializeField] private Transform groundPoint;

    [Header("===== RAYCAST =====")]

    [Tooltip("Độ cao bắt đầu bắn Raycast xuống.")]
    [SerializeField] private float rayStartHeight = 5f;

    [Tooltip("Khoảng cách tối đa tìm mặt đất.")]
    [SerializeField] private float rayDistance = 15f;

    [Tooltip(
        "Khoảng cách giữa đáy Skill và mặt đất. " +
        "Có thể đặt 0.02 để tránh hình bị chìm."
    )]
    [SerializeField] private float groundOffset = 0.02f;

    [Header("===== AN TOÀN =====")]

    [Tooltip(
        "Nếu không gắn GroundPoint, " +
        "script sẽ tự lấy đáy SpriteRenderer."
    )]
    [SerializeField] private bool useRendererBottomAsFallback = true;

    private void OnEnable()
    {
        SnapToGround();
    }

    /// <summary>
    /// Tìm mặt đất phía dưới và kéo hiệu ứng xuống.
    /// </summary>
    public void SnapToGround()
    {
        if (groundLayer.value == 0)
        {
            Debug.LogWarning(
                "SkillGroundSnap: Chưa chọn Ground Layer.",
                gameObject
            );

            return;
        }

        Vector2 rayOrigin = new Vector2(
            transform.position.x,
            transform.position.y + rayStartHeight
        );

        RaycastHit2D groundHit =
            Physics2D.Raycast(
                rayOrigin,
                Vector2.down,
                rayDistance,
                groundLayer
            );

        if (groundHit.collider == null)
        {
            Debug.LogWarning(
                "SkillGroundSnap: Không tìm thấy mặt đất phía dưới Dark-Bolt.",
                gameObject
            );

            return;
        }

        float currentBottomY;

        if (groundPoint != null)
        {
            currentBottomY = groundPoint.position.y;
        }
        else if (useRendererBottomAsFallback &&
                 TryGetRendererBottom(out float rendererBottomY))
        {
            currentBottomY = rendererBottomY;
        }
        else
        {
            currentBottomY = transform.position.y;
        }

        float targetBottomY =
            groundHit.point.y + groundOffset;

        float moveAmount =
            targetBottomY - currentBottomY;

        transform.position +=
            Vector3.up * moveAmount;

        Physics2D.SyncTransforms();
    }

    /// <summary>
    /// Tự tìm điểm thấp nhất của toàn bộ SpriteRenderer.
    /// </summary>
    private bool TryGetRendererBottom(
        out float bottomY
    )
    {
        bottomY = float.PositiveInfinity;

        SpriteRenderer[] spriteRenderers =
            GetComponentsInChildren<SpriteRenderer>(true);

        bool foundRenderer = false;

        foreach (SpriteRenderer spriteRenderer in spriteRenderers)
        {
            if (spriteRenderer == null ||
                spriteRenderer.sprite == null)
            {
                continue;
            }

            foundRenderer = true;

            bottomY = Mathf.Min(
                bottomY,
                spriteRenderer.bounds.min.y
            );
        }

        return foundRenderer;
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 rayStart = new Vector3(
            transform.position.x,
            transform.position.y + rayStartHeight,
            transform.position.z
        );

        Gizmos.DrawLine(
            rayStart,
            rayStart + Vector3.down * rayDistance
        );
    }
}