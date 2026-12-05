using UnityEngine;

public class RotarCubo : MonoBehaviour
{
    [SerializeField] private float rotationSpeed = 90f;

    private float maxFrameTime;
    private float timer;

    void Update()
    {
        transform.Rotate(rotationSpeed * Time.deltaTime, rotationSpeed * Time.deltaTime, 0);

        // Peor frame de cada segundo: si sube de ~50 ms, hay un bloqueo visible
        maxFrameTime = Mathf.Max(maxFrameTime, Time.unscaledDeltaTime);
        timer += Time.unscaledDeltaTime;
        if (timer >= 1f)
        {
            Debug.Log($"Peor frame del último segundo: {maxFrameTime * 1000f:F1} ms");
            maxFrameTime = 0f;
            timer = 0f;
        }
    }
}