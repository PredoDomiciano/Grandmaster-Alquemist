using TMPro;
using UnityEngine;

// Número de dano que sobe e some em cima do inimigo atingido ("-40"), para o
// jogador ver que o golpe pegou e quanto tirou.
public class NumeroDano : MonoBehaviour
{
    private float duracao = 0.7f;

    private TextMeshPro texto;
    private float tempo;
    private Vector3 inicio;

    public static void Mostrar(Vector3 posicao, int quanto, Color cor)
    {
        var go = new GameObject("Dano " + quanto);
        go.transform.position = posicao + new Vector3(Random.Range(-0.2f, 0.2f), 0f, 0f);
        var numero = go.AddComponent<NumeroDano>();
        numero.inicio = go.transform.position;
        numero.texto = go.AddComponent<TextMeshPro>();
        numero.texto.font = TemaUI.Fonte;
        numero.texto.text = quanto.ToString();
        numero.texto.fontSize = 5f;
        numero.texto.fontStyle = FontStyles.Bold;
        numero.texto.alignment = TextAlignmentOptions.Center;
        numero.texto.color = cor;
        numero.texto.outlineWidth = 0.25f;
        numero.texto.outlineColor = new Color32(24, 10, 8, 255);
        numero.texto.rectTransform.sizeDelta = new Vector2(3f, 1f);
        numero.texto.sortingOrder = 40;
    }

    // Mesmo efeito com uma frase curta (dicas em cima da jogadora: "precisa de
    // água de Qi", "falta Qi para empunhar"...). Fica mais tempo e é menor.
    public static void MostrarTexto(Vector3 posicao, string frase, Color cor, float duracao = 1.8f)
    {
        var go = new GameObject("Dica");
        go.transform.position = posicao;
        var numero = go.AddComponent<NumeroDano>();
        numero.inicio = posicao;
        numero.duracao = duracao;
        numero.texto = go.AddComponent<TextMeshPro>();
        numero.texto.font = TemaUI.Fonte;
        numero.texto.text = frase;
        numero.texto.fontSize = 3f;
        numero.texto.alignment = TextAlignmentOptions.Center;
        numero.texto.color = cor;
        numero.texto.outlineWidth = 0.25f;
        numero.texto.outlineColor = new Color32(24, 10, 8, 255);
        numero.texto.rectTransform.sizeDelta = new Vector2(8f, 1f);
        numero.texto.sortingOrder = 40;
    }

    // Dica em cima da cabeça da jogadora (sem repetir a mesma frase sem parar).
    private static string ultimaDica;
    private static float tempoUltimaDica;
    public static void DicaJogadora(string frase, Color cor)
    {
        if (frase == ultimaDica && Time.time < tempoUltimaDica + 2f) return;
        ultimaDica = frase;
        tempoUltimaDica = Time.time;
        var p = Object.FindAnyObjectByType<Player>();
        if (p != null) MostrarTexto(p.transform.position + new Vector3(0f, 1.6f, 0f), frase, cor);
    }

    private void Update()
    {
        tempo += Time.deltaTime;
        float t = tempo / duracao;
        transform.position = inicio + new Vector3(0f, 0.9f * (1f - (1f - t) * (1f - t)), 0f);
        texto.alpha = t < 0.6f ? 1f : 1f - (t - 0.6f) / 0.4f;
        if (t >= 1f) Destroy(gameObject);
    }
}
