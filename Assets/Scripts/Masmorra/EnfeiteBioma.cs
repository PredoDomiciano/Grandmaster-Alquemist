using UnityEngine;

// Movimento leve dos enfeites dos biomas (BiomaMasmorra):
//  - Flutuar: o cristal do céu sobe e desce devagar sobre a sombra dele;
//  - Derivar: a névoa tóxica passeia um pouco em volta do ponto onde nasceu
//    e pulsa a transparência.
public class EnfeiteBioma : MonoBehaviour
{
    public enum Modo { Flutuar, Derivar }
    public Modo modo;

    private Transform desenho;
    private SpriteRenderer sr;
    private Vector3 origem;
    private float fase;

    private void Start()
    {
        sr = GetComponentInChildren<SpriteRenderer>();
        desenho = sr != null ? sr.transform : transform;
        origem = desenho.localPosition;
        fase = (transform.position.x * 0.37f + transform.position.y * 0.61f) % 6.28f;
    }

    private void Update()
    {
        float t = Time.time + fase;
        if (modo == Modo.Flutuar)
        {
            // Passos de 1 pixel (1/16), para não borrar a pixel art.
            float y = Mathf.Round((Mathf.Sin(t * 1.6f) * 0.1f + 0.15f) * 16f) / 16f;
            desenho.localPosition = origem + new Vector3(0f, y, 0f);
        }
        else
        {
            desenho.localPosition = origem + new Vector3(Mathf.Sin(t * 0.25f) * 0.8f, Mathf.Sin(t * 0.18f + 1f) * 0.4f, 0f);
            if (sr != null)
            {
                Color c = sr.color;
                c.a = 0.75f + 0.25f * Mathf.Sin(t * 0.5f);
                sr.color = c;
            }
        }
    }
}
