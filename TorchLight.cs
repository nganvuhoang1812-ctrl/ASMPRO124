using UnityEngine;
using UnityEngine.Rendering.Universal;

public class TorchFlicker : MonoBehaviour
{
    public Light2D light2D;

    public float min = 0.75f;
    public float max = 0.95f;
    public float speed = 8f;

    void Update()
    {
        float t = Mathf.PerlinNoise(Time.time * speed, 0);
        light2D.intensity = Mathf.Lerp(min, max, t);
    }
}