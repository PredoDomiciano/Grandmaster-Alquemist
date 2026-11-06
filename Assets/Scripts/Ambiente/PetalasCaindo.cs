using UnityEngine;

// Pétalas caindo de uma árvore rosa: nascem na copa, descem balançando e
// girando com o vento, pousam no chão, ficam um pouco e somem. Cada árvore
// tem poucas pétalas reaproveitadas, e só solta enquanto está na tela.
[RequireComponent(typeof(SpriteRenderer))]
public class PetalasCaindo : MonoBehaviour
{
    private const int Total = 7;
    private const float VidaNoChao = 2.5f;

    private struct Petala
    {
        public SpriteRenderer Desenho;
        public Vector2 Pos;
        public float Chao, Tempo, Fase, Queda;
        public bool Pousou;
    }

    private static readonly Color32[] Tons =
    {
        new Color32(255, 226, 234, 255), new Color32(246, 174, 194, 255), new Color32(226, 124, 154, 255),
    };
    private static Sprite[] sprites;

    private readonly Petala[] petalas = new Petala[Total];
    private SpriteRenderer arvore;
    private float proxima;

    private void Start()
    {
        arvore = GetComponent<SpriteRenderer>();
        proxima = Time.time + Random.Range(0f, 3f);
        for (int i = 0; i < Total; i++)
        {
            var go = new GameObject("Petala");
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sharedMaterial = arvore.sharedMaterial;
            sr.sortingOrder = 8;
            sr.enabled = false;
            petalas[i].Desenho = sr;
        }
    }

    private void Update()
    {
        float rajada = BalancoRosa.Rajada;
        if (arvore.isVisible && Time.time >= proxima)
        {
            // Brisa: uma a cada ~1,6 s. Rajada: várias de uma vez.
            proxima = Time.time + Random.Range(0.8f, 2.4f) * (1f - rajada * 0.8f);
            Soltar();
        }

        for (int i = 0; i < Total; i++)
        {
            if (!petalas[i].Desenho.enabled) continue;
            Atualizar(ref petalas[i], rajada);
        }
    }

    private void Soltar()
    {
        for (int i = 0; i < Total; i++)
        {
            if (petalas[i].Desenho.enabled) continue;

            Bounds b = arvore.bounds;
            ref Petala p = ref petalas[i];
            p.Pos = new Vector2(Random.Range(b.min.x + 0.3f, b.max.x - 0.3f), Random.Range(b.center.y, b.max.y - 0.4f));
            p.Chao = b.min.y + Random.Range(-1.2f, 1f);
            p.Queda = Random.Range(0.55f, 0.95f);
            p.Fase = Random.value * 6.28f;
            p.Tempo = 0f;
            p.Pousou = false;
            p.Desenho.sprite = Sorteada();
            p.Desenho.color = Color.white;
            p.Desenho.sortingOrder = 8;
            p.Desenho.enabled = true;
            return;
        }
    }

    private static void Atualizar(ref Petala p, float rajada)
    {
        p.Tempo += Time.deltaTime;
        Transform t = p.Desenho.transform;

        if (p.Pousou)
        {
            float resto = 1f - p.Tempo / VidaNoChao;
            p.Desenho.color = new Color(1f, 1f, 1f, Mathf.Clamp01(resto * 2f));
            if (resto <= 0f) p.Desenho.enabled = false;
            return;
        }

        // Desce balançando de um lado para o outro; o vento leva para a direita.
        float balanco = Mathf.Sin(p.Tempo * 2.3f + p.Fase);
        p.Pos += new Vector2((0.3f + rajada * 1.1f + balanco * 0.55f), -p.Queda * (1f - 0.3f * Mathf.Abs(balanco))) * Time.deltaTime;
        t.position = new Vector3(p.Pos.x, p.Pos.y, 0f);
        // "Vira" no ar: a pétala afina e engorda, como se girasse.
        t.localScale = new Vector3(1f, 0.45f + 0.55f * Mathf.Abs(Mathf.Cos(p.Tempo * 3.1f + p.Fase)), 1f);

        if (p.Pos.y <= p.Chao)
        {
            p.Pousou = true;
            p.Tempo = 0f;
            t.localScale = new Vector3(1f, 0.6f, 1f);
            p.Desenho.sortingOrder = 1;   // no chão, atrás de quem passa
        }
    }

    private static Sprite Sorteada()
    {
        if (sprites == null || sprites[0] == null)
        {
            sprites = new Sprite[Tons.Length];
            for (int i = 0; i < Tons.Length; i++) sprites[i] = CriarPetala(Tons[i], Tons[Mathf.Min(i + 1, Tons.Length - 1)]);
        }
        return sprites[Random.Range(0, sprites.Length)];
    }

    // Pétala de 3x2 px.
    private static Sprite CriarPetala(Color32 cor, Color32 sombra)
    {
        var tex = new Texture2D(3, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        tex.SetPixels32(new[] { sombra, cor, new Color32(0, 0, 0, 0), new Color32(0, 0, 0, 0), cor, cor });
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 3, 2), new Vector2(0.5f, 0.5f), 16f);
    }
}
