using System.Collections;
using UnityEngine;

// Efeitos visuais rápidos dos inimigos: anel de onda que se expande e some
// (grito do morcego, tremor do pangolim), marca de aviso no chão (salto do
// slime, ferrão do escorpião) e espinho que brota do chão.
public class EfeitoMasmorra : MonoBehaviour
{
    // Diâmetro do sprite do anel em unidades (60 px a 16 px por unidade).
    private const float DiametroSprite = 60f / 16f;

    // Ordem de desenho dos avisos: logo acima do chão da masmorra (-1),
    // abaixo dos bichos e da jogadora.
    private const int OrdemChao = 0;

    private static Sprite disco;

    public static void Anel(Vector3 posicao, Color cor, float raioFinal, float duracao)
    {
        var go = new GameObject("Efeito Anel");
        go.transform.position = posicao;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = ArteCultivo.Circulo;
        sr.color = cor;
        sr.sortingOrder = 20;
        go.AddComponent<EfeitoMasmorra>().StartCoroutine(Expandir(go, sr, cor, raioFinal, duracao));
    }

    private static IEnumerator Expandir(GameObject go, SpriteRenderer sr, Color cor, float raioFinal, float duracao)
    {
        for (float t = 0f; t < 1f; t += Time.deltaTime / duracao)
        {
            float escala = Mathf.Lerp(0.1f, raioFinal * 2f / DiametroSprite, 1f - (1f - t) * (1f - t));
            go.transform.localScale = new Vector3(escala, escala * 0.6f, 1f);   // achatado: está no chão
            sr.color = new Color(cor.r, cor.g, cor.b, cor.a * (1f - t));
            yield return null;
        }
        Destroy(go);
    }

    // Aviso no chão: contorno do tamanho do golpe e um disco que vai enchendo
    // até a hora do golpe (quando ele chega na borda, sai de baixo).
    public static void Marca(Vector3 posicao, Color cor, float raio, float duracao)
    {
        var go = new GameObject("Aviso no Chao");
        go.transform.position = posicao;
        go.transform.localScale = new Vector3(1f, 0.6f, 1f);

        var borda = new GameObject("Borda").AddComponent<SpriteRenderer>();
        borda.transform.SetParent(go.transform, false);
        borda.sprite = ArteCultivo.Circulo;
        borda.transform.localScale = Vector3.one * (raio * 2f / DiametroSprite);
        borda.color = new Color(cor.r, cor.g, cor.b, 0.85f);
        borda.sortingOrder = OrdemChao;

        var miolo = new GameObject("Miolo").AddComponent<SpriteRenderer>();
        miolo.transform.SetParent(go.transform, false);
        miolo.sprite = Disco;
        miolo.color = new Color(cor.r, cor.g, cor.b, 0.35f);
        miolo.sortingOrder = OrdemChao;

        go.AddComponent<EfeitoMasmorra>().StartCoroutine(Encher(go, miolo.transform, borda, raio, duracao));
    }

    private static IEnumerator Encher(GameObject go, Transform miolo, SpriteRenderer borda, float raio, float duracao)
    {
        Color c = borda.color;
        for (float t = 0f; t < 1f; t += Time.deltaTime / duracao)
        {
            miolo.localScale = Vector3.one * (raio * t);   // o disco tem 2 unidades de diâmetro
            float pisca = 0.6f + 0.4f * Mathf.Abs(Mathf.Sin(t * duracao * 10f));
            borda.color = new Color(c.r, c.g, c.b, c.a * pisca);
            yield return null;
        }
        Destroy(go);
    }

    // Sprite que brota do chão, fica um pouco e afunda de volta (espinhos de jade).
    public static void Brotar(Vector3 posicao, Sprite sprite, float duracao, Material material)
    {
        if (sprite == null) return;
        var go = new GameObject("Efeito Brotar");
        go.transform.position = posicao;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = 5;   // mesma ordem dos bichos: ordena pela base
        if (material != null) sr.sharedMaterial = material;
        go.AddComponent<EfeitoMasmorra>().StartCoroutine(Subir(go, sr, duracao));
    }

    private static IEnumerator Subir(GameObject go, SpriteRenderer sr, float duracao)
    {
        for (float t = 0f; t < 1f; t += Time.deltaTime / duracao)
        {
            // Sobe rápido (15% do tempo), fica, e afunda no fim.
            float altura = t < 0.15f ? t / 0.15f : t > 0.75f ? 1f - (t - 0.75f) / 0.25f : 1f;
            go.transform.localScale = new Vector3(1f, Mathf.Max(0.05f, altura), 1f);
            yield return null;
        }
        Destroy(go);
    }

    // Disco branco cheio de 32 px (2 unidades de diâmetro).
    private static Sprite Disco
    {
        get
        {
            if (disco != null) return disco;
            const int lado = 32;
            var tex = new Texture2D(lado, lado, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            for (int y = 0; y < lado; y++)
                for (int x = 0; x < lado; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(lado / 2f, lado / 2f));
                    tex.SetPixel(x, y, d <= lado / 2f ? Color.white : Color.clear);
                }
            tex.Apply();
            disco = Sprite.Create(tex, new Rect(0, 0, lado, lado), new Vector2(0.5f, 0.5f), 16f);
            return disco;
        }
    }
}
