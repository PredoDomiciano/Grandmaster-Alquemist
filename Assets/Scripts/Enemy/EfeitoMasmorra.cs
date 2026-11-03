using System.Collections;
using UnityEngine;

// Efeitos visuais rápidos dos inimigos: anel de onda que se expande e some
// (grito do morcego, tremor do pangolim).
public class EfeitoMasmorra : MonoBehaviour
{
    // Diâmetro do sprite do anel em unidades (60 px a 16 px por unidade).
    private const float DiametroSprite = 60f / 16f;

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
}
