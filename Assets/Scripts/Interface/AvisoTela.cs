using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Faixa de aviso no terço de cima da tela ("Checkpoint conquistado!",
// "Andar de desafio", "Desafio vencido!"): entra deslizando e clareando,
// fica alguns segundos e some. Não pausa o jogo.
public class AvisoTela : MonoBehaviour
{
    private static AvisoTela instancia;

    private CanvasGroup grupo;
    private RectTransform faixa;
    private TextMeshProUGUI titulo;
    private TextMeshProUGUI linha;
    private Coroutine rodando;

    public static void Mostrar(string tituloTexto, string linhaTexto, Color corTitulo, float duracao = 2.6f)
    {
        if (instancia == null) instancia = Criar();
        if (instancia.rodando != null) instancia.StopCoroutine(instancia.rodando);
        instancia.titulo.text = tituloTexto;
        instancia.titulo.color = corTitulo;
        instancia.linha.text = linhaTexto;
        instancia.rodando = instancia.StartCoroutine(instancia.Rodar(duracao));
    }

    private IEnumerator Rodar(float duracao)
    {
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.35f)
        {
            float k = 1f - (1f - t) * (1f - t);
            grupo.alpha = k;
            faixa.anchoredPosition = new Vector2(0f, Mathf.Lerp(250f, 220f, k));
            yield return null;
        }
        grupo.alpha = 1f;
        yield return new WaitForSecondsRealtime(duracao);
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.5f)
        {
            grupo.alpha = 1f - t;
            yield return null;
        }
        grupo.alpha = 0f;
        rodando = null;
    }

    private void OnDestroy()
    {
        if (instancia == this) instancia = null;
    }

    private static AvisoTela Criar()
    {
        Canvas canvas = TemaUI.CriarCanvas("Aviso na Tela", 450);
        var aviso = canvas.gameObject.AddComponent<AvisoTela>();
        aviso.grupo = canvas.gameObject.AddComponent<CanvasGroup>();
        aviso.grupo.alpha = 0f;
        aviso.grupo.blocksRaycasts = false;
        aviso.grupo.interactable = false;

        RectTransform moldura = TemaUI.CriarJanela(canvas.transform, new Vector2(760f, 170f));
        // A sombra é irmã da moldura: move as duas juntas por um pai.
        var pai = new GameObject("Faixa", typeof(RectTransform));
        pai.transform.SetParent(canvas.transform, false);
        foreach (Transform t in new[] { moldura.parent.Find("Sombra"), (Transform)moldura })
        {
            if (t != null) t.SetParent(pai.transform, true);
        }
        aviso.faixa = (RectTransform)pai.transform;
        aviso.faixa.anchoredPosition = new Vector2(0f, 220f);

        aviso.titulo = TemaUI.CriarTexto("Titulo", moldura, 46, TemaUI.Ouro, new Vector2(700f, 60f), new Vector2(0f, 28f));
        aviso.titulo.fontStyle = FontStyles.Bold;
        aviso.titulo.outlineWidth = 0.18f;
        aviso.titulo.outlineColor = new Color32(40, 14, 10, 255);
        TemaUI.CaberNumaLinha(aviso.titulo, 24f);   // nomes longos de pílula não cobrem a linha de baixo
        aviso.linha = TemaUI.CriarTexto("Linha", moldura, 28, TemaUI.Creme, new Vector2(700f, 50f), new Vector2(0f, -30f));
        aviso.linha.enableAutoSizing = true;
        aviso.linha.fontSizeMin = 18f;
        aviso.linha.fontSizeMax = 28f;
        return aviso;
    }
}
