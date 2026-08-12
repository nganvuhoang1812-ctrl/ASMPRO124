using UnityEngine;

public class ParallaxLayer : MonoBehaviour
{
    [Header("Cấu hình Parallax")]
    public Transform cameraTransform;
    [Tooltip("0 = Nền đứng yên theo màn hình, 1 = Nền di chuyển y hệt nhân vật")]
    [Range(0f, 1f)]
    public float parallaxEffectX = 0.5f;
    [Range(0f, 1f)]
    public float parallaxEffectY = 0.5f;

    private Vector3 lastCameraPosition;
    void Start()
    {
        if (cameraTransform == null)
        {
            cameraTransform = Camera.main.transform;
        }
        lastCameraPosition = cameraTransform.position;
    }

    void Update()
    {
        Vector3 deltaMovement = cameraTransform.position - lastCameraPosition;
        transform.position += new Vector3(deltaMovement.x * parallaxEffectX, deltaMovement.y * parallaxEffectY, 0);
        lastCameraPosition = cameraTransform.position;
    }
}
