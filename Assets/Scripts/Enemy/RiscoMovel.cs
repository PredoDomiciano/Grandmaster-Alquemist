using UnityEngine;

// Enfeite que corre de um ponto a outro e some (o ar sendo sugado pelo
// Inspirar Devorador do Taotie). Some sozinho no fim, mesmo se o bicho morrer.
public class RiscoMovel : MonoBehaviour
{
    private Vector2 de, ate;
    private float duracao, tempo;
    private SpriteRenderer sr;
    private Color cor;

    public void Iniciar(Vector2 origem, Vector2 destino, float segundos)
    {
        de = origem;
        ate = destino;
        duracao = Mathf.Max(0.05f, segundos);
        sr = GetComponent<SpriteRenderer>();
        if (sr != null) cor = sr.color;
    }

    private void Update()
    {
        tempo += Time.deltaTime;
        float t = Mathf.Clamp01(tempo / duracao);
        transform.position = Vector2.Lerp(de, ate, t * t);   // acelera chegando na boca
        if (sr != null) sr.color = new Color(cor.r, cor.g, cor.b, cor.a * (1f - t * t));
        if (t >= 1f) Destroy(gameObject);
    }
}
