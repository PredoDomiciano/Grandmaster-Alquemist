using UnityEngine;

// Planta ao vento (árvores, arbustos, capim, flores). Em vez de cada uma
// balançar no seu ritmo, a fase
// vem da posição no mundo: uma onda de vento atravessa o mapa, passando de
// planta em planta. A força varia devagar, com rajadas (Rajada), que também
// fazem cair mais pétalas (PetalasCaindo).
[RequireComponent(typeof(SpriteRenderer))]
public class BalancoRosa : MonoBehaviour
{
    public Sprite[] quadros;
    [Min(0.05f)] public float velocidade = 0.42f;   // voltas da animação por segundo

    private SpriteRenderer desenho;
    private float fase;

    // 0 = brisa, 1 = rajada. Igual para todas as árvores da cena.
    public static float Rajada => Mathf.Clamp01(Mathf.PerlinNoise(Time.time * 0.12f, 3.7f) * 2.2f - 0.7f);

    private void Awake()
    {
        desenho = GetComponent<SpriteRenderer>();
        Vector3 p = transform.position;
        fase = p.x * 0.045f + p.y * 0.02f;   // a onda anda na direção do vento
    }

    private void Update()
    {
        if (quadros == null || quadros.Length == 0 || !desenho.isVisible) return;
        // Na rajada a copa balança mais depressa.
        fase += Time.deltaTime * velocidade * (1f + Rajada * 0.9f);
        int indice = Mathf.FloorToInt(Mathf.Repeat(fase, 1f) * quadros.Length);
        desenho.sprite = quadros[Mathf.Min(indice, quadros.Length - 1)];
    }
}
