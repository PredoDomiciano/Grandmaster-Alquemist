using UnityEngine;
using UnityEngine.Rendering.Universal;

// Tremulação suave para lanternas e cristais.
[RequireComponent(typeof(Light2D))]
public class LuzTremula : MonoBehaviour
{
    public float Intensidade = 1f;
    public float Forca = 0.12f;

    private Light2D luz;
    private float semente;

    private void Awake()
    {
        luz = GetComponent<Light2D>();
        semente = Random.Range(0f, 100f);
    }

    private void Update()
    {
        float ruido = Mathf.PerlinNoise(semente, Time.time * 2.5f) - 0.5f;
        luz.intensity = Intensidade * (1f + ruido * 2f * Forca);
    }
}
