using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Caixa de diálogo dos moradores: janela na parte de baixo da tela, placa com
// nome e título, texto aparecendo letra por letra. E, Espaço ou clique
// avançam (no meio do texto, completam a frase); Esc fecha. A jogadora fica
// parada enquanto conversa.
public class DialogoNpc : MonoBehaviour
{
    private const float LetrasPorSegundo = 50f;

    private static DialogoNpc aberto;
    private static int quadroFechado = -1;

    // Aberto, ou fechado neste mesmo quadro (o E que fecha não reabre).
    public static bool Aberto => aberto != null || Time.frameCount <= quadroFechado + 1;

    private List<string> falas;
    private int indice;
    private Action aoFechar;
    private TextMeshProUGUI texto;
    private TextMeshProUGUI dica;
    private float letras;
    private float liberadoEm;
    private Player jogador;

    public static void Abrir(string nome, string titulo, List<string> falas, Action aoFechar)
    {
        if (Aberto || falas == null || falas.Count == 0) return;
        aberto = Criar(nome, titulo);
        aberto.falas = falas;
        aberto.aoFechar = aoFechar;
        aberto.liberadoEm = Time.unscaledTime + 0.15f;   // o E que abriu não avança
        aberto.jogador = FindAnyObjectByType<Player>();
        if (aberto.jogador != null) aberto.jogador.DesativarControles();
        aberto.Mostrar(0);
    }

    private void Mostrar(int i)
    {
        indice = i;
        texto.text = falas[i];
        texto.maxVisibleCharacters = 0;
        letras = 0f;
    }

    private void Update()
    {
        int total = texto.text.Length;
        if (texto.maxVisibleCharacters < total)
        {
            letras += LetrasPorSegundo * Time.unscaledDeltaTime;
            texto.maxVisibleCharacters = Mathf.Min(total, Mathf.FloorToInt(letras));
        }
        bool completo = texto.maxVisibleCharacters >= total;
        dica.alpha = completo ? 0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 5f) : 0f;
        dica.text = indice < falas.Count - 1 ? "[E] continuar" : "[E] fechar";

        if (Time.unscaledTime < liberadoEm) return;
        Keyboard k = Keyboard.current;
        if (k != null && k.escapeKey.wasPressedThisFrame)
        {
            Fechar();
            return;
        }
        bool avancar = (k != null && (k.eKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame)) ||
                       (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame);
        if (!avancar) return;

        if (!completo) texto.maxVisibleCharacters = total;
        else if (indice < falas.Count - 1) Mostrar(indice + 1);
        else Fechar();
    }

    private void Fechar()
    {
        aberto = null;
        quadroFechado = Time.frameCount;
        if (jogador != null) jogador.AtivarControles();
        Destroy(gameObject);
        aoFechar?.Invoke();
    }

    private void OnDestroy()
    {
        if (aberto == this) aberto = null;
    }

    private static DialogoNpc Criar(string nome, string titulo)
    {
        Canvas canvas = TemaUI.CriarCanvas("Dialogo NPC", 470);
        var d = canvas.gameObject.AddComponent<DialogoNpc>();

        // Bloqueia cliques no mundo (senão o clique para avançar viraria golpe).
        Image bloqueio = TemaUI.CriarImagem("Bloqueio", canvas.transform, null, new Color(0f, 0f, 0f, 0f), Vector2.zero, false);
        TemaUI.Esticar((RectTransform)bloqueio.transform);

        var ancora = new GameObject("Caixa", typeof(RectTransform));
        ancora.transform.SetParent(canvas.transform, false);
        var rt = (RectTransform)ancora.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, 170f);
        rt.sizeDelta = new Vector2(1300f, 230f);

        RectTransform janela = TemaUI.CriarJanela(ancora.transform, new Vector2(1300f, 230f));

        // Placa do nome em cima, à esquerda.
        Image placa = TemaUI.CriarImagem("Placa Nome", janela, TemaUI.PlacaPequena, Color.white, new Vector2(420f, 70f), true);
        var rtPlaca = (RectTransform)placa.transform;
        rtPlaca.anchorMin = rtPlaca.anchorMax = new Vector2(0f, 1f);
        rtPlaca.anchoredPosition = new Vector2(250f, 18f);
        TextMeshProUGUI tNome = TemaUI.CriarTexto("Nome", placa.transform, 30, TemaUI.Ouro, new Vector2(390f, 36f), new Vector2(0f, 10f));
        tNome.text = nome;
        tNome.fontStyle = FontStyles.Bold;
        TextMeshProUGUI tTitulo = TemaUI.CriarTexto("Titulo", placa.transform, 18, TemaUI.CremeApagado, new Vector2(390f, 24f), new Vector2(0f, -17f));
        tTitulo.text = titulo;

        d.texto = TemaUI.CriarTexto("Fala", janela, 30, TemaUI.Creme, new Vector2(1180f, 140f), new Vector2(0f, -8f));
        d.texto.alignment = TextAlignmentOptions.TopLeft;
        d.dica = TemaUI.CriarTexto("Dica", janela, 22, TemaUI.Ouro, new Vector2(220f, 30f), new Vector2(520f, -86f));
        d.dica.alignment = TextAlignmentOptions.Right;
        return d;
    }
}
