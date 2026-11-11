using UnityEngine;

// Talismã arrancado da testa do Jiangshi: voa num arquinho, cai girando ao
// lado dele e apaga. Só enfeite (quem o cria destrói em 3 s).
public class TalismaCaindo : MonoBehaviour
{
    private Vector2 de, ate;
    private float t;
    private SpriteRenderer sr;

    public void Comecar(Vector2 inicio, Vector2 fim)
    {
        de = inicio;
        ate = fim;
        t = 0f;
        sr = GetComponent<SpriteRenderer>();
        transform.position = de;
    }

    private void Update()
    {
        t += Time.deltaTime;
        float k = Mathf.Clamp01(t / 0.5f);
        Vector2 p = Vector2.Lerp(de, ate, k) + new Vector2(0f, Mathf.Sin(k * Mathf.PI) * 0.6f);
        transform.position = p;
        transform.rotation = Quaternion.Euler(0f, 0f, k * 200f);
        // Fica no chão e apaga no último segundo.
        if (sr != null && t > 2f) sr.color = new Color(1f, 1f, 1f, Mathf.Clamp01(3f - t));
    }
}
