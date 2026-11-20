using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Janela do caldeirão: lista as receitas, com o que cada uma gasta e quanto a
// jogadora tem. "Refinar" gasta os ingredientes e abre o MinigameAlquimia.
// Fecha com E ou Esc (o Esc passa pelo PauseMenuController).
public class JanelaCaldeirao : MonoBehaviour
{
    private static readonly Color Faixa = new Color(0.05f, 0.02f, 0.02f, 0.45f);

    private static JanelaCaldeirao aberta;

    private InventoryManager mochila;
    private int quadroAbriu;
    private int pagina;
    private RectTransform janela;
    private readonly List<GameObject> linhas = new List<GameObject>();

    private const int PorPagina = 4;

    public static bool Aberta => aberta != null;

    public static void Abrir()
    {
        if (aberta != null) return;
        if (Tutorial.Antes("caldeirao", Abrir)) return;   // 1ª vez: explica a alquimia antes

        GameObject jogadora = GameObject.FindGameObjectWithTag("Player");
        if (jogadora == null) return;

        Canvas canvas = TemaUI.CriarCanvas("Janela do Caldeirao", 470);
        aberta = canvas.gameObject.AddComponent<JanelaCaldeirao>();
        aberta.mochila = jogadora.GetComponent<InventoryManager>();
        aberta.quadroAbriu = Time.frameCount;
        aberta.Montar(canvas.transform);
        Time.timeScale = 0f;
    }

    public static void Fechar()
    {
        if (aberta == null) return;
        Destroy(aberta.gameObject);
        aberta = null;
        Time.timeScale = 1f;
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame && Time.frameCount != quadroAbriu)
        {
            Fechar();
        }
    }

    private void Montar(Transform raiz)
    {
        Image fundo = TemaUI.CriarImagem("Escurecer", raiz, null, new Color(0f, 0f, 0f, 0.5f), Vector2.zero, false);
        TemaUI.Esticar((RectTransform)fundo.transform);

        var tamanho = new Vector2(920f, 760f);
        RectTransform janela = TemaUI.CriarJanela(raiz, tamanho);
        TemaUI.CriarTitulo(janela, 700f, tamanho.y * 0.5f - 72f).text = "Caldeirão";
        this.janela = janela;
        MostrarPagina();
    }

    // Só as receitas conhecidas, 4 por página (as de avanço vão entrando
    // conforme o Mestre ensina ou um pergaminho é lido).
    private void MostrarPagina()
    {
        foreach (GameObject g in linhas) Destroy(g);
        linhas.Clear();

        var receitas = new List<ReceitaPilula>();
        foreach (ReceitaPilula r in ReceitaPilula.Todas()) if (r.Conhecida) receitas.Add(r);
        int paginas = Mathf.Max(1, Mathf.CeilToInt(receitas.Count / (float)PorPagina));
        pagina = Mathf.Clamp(pagina, 0, paginas - 1);

        for (int i = 0; i < PorPagina; i++)
        {
            int indice = pagina * PorPagina + i;
            if (indice >= receitas.Count) break;
            CriarLinha(janela, receitas[indice], 150f - i * 116f);
        }

        if (paginas > 1)
        {
            TextMeshProUGUI numero = Texto(janela, "Pagina", 24, TemaUI.CremeApagado, -300f, $"Página {pagina + 1} de {paginas}");
            numero.alignment = TextAlignmentOptions.Center;
            ((RectTransform)numero.transform).anchoredPosition = new Vector2(0f, -300f);
            linhas.Add(numero.gameObject);
            if (pagina > 0) linhas.Add(BotaoPagina("Anterior", -300f, -1));
            if (pagina < paginas - 1) linhas.Add(BotaoPagina("Próxima", 300f, +1));
        }
    }

    private GameObject BotaoPagina(string rotulo, float x, int passo)
    {
        BotaoDialogo botao = TemaUI.CriarBotao(rotulo, janela, new Vector2(190f, 56f), new Vector2(x, -300f));
        botao.Rotulo = rotulo;
        botao.GetComponent<Button>().onClick.AddListener(() => { pagina += passo; MostrarPagina(); });
        return botao.gameObject;
    }

    private void CriarLinha(Transform janela, ReceitaPilula receita, float y)
    {
        Image faixa = TemaUI.CriarImagem("Receita " + receita.nome, janela, ArteCultivo.Branco, Faixa, new Vector2(820f, 106f), false);
        linhas.Add(faixa.gameObject);
        ((RectTransform)faixa.transform).anchoredPosition = new Vector2(0f, y);

        Image icone = TemaUI.CriarImagem("Icone", faixa.transform, receita.pilulas[(int)QualidadePilula.Comum].icon, Color.white, new Vector2(72f, 72f), false);
        icone.preserveAspect = true;
        icone.raycastTarget = false;
        ((RectTransform)icone.transform).anchoredPosition = new Vector2(-360f, 0f);

        Texto(faixa.transform, "Nome", 28, TemaUI.Creme, 32f, receita.nome).fontStyle = FontStyles.Bold;
        Texto(faixa.transform, "Efeito", 22, TemaUI.CremeApagado, 2f, receita.efeito);

        bool pode = receita.PodeFazer(mochila);
        Texto(faixa.transform, "Custo", 22, pode ? TemaUI.Jade : TemaUI.VermelhoAviso, -30f, DescreverCusto(receita));

        BotaoDialogo botao = TemaUI.CriarBotao("Refinar", faixa.transform, new Vector2(170f, 60f), new Vector2(305f, 0f));
        botao.Rotulo = "Refinar";
        botao.GetComponent<Button>().interactable = pode;
        botao.GetComponent<Button>().onClick.AddListener(() => Refinar(receita));
    }

    private static TextMeshProUGUI Texto(Transform pai, string nome, float tamanho, Color cor, float y, string conteudo)
    {
        TextMeshProUGUI t = TemaUI.CriarTexto(nome, pai, tamanho, cor, new Vector2(490f, 32f), new Vector2(-65f, y));
        t.alignment = TextAlignmentOptions.Left;
        TemaUI.CaberNumaLinha(t, 14f);   // termina antes do botão Refinar (x 220)
        t.text = conteudo;
        return t;
    }

    private string DescreverCusto(ReceitaPilula receita)
    {
        var partes = new List<string>();
        foreach (KeyValuePair<ItemData, int> custo in receita.Custos())
        {
            partes.Add($"{custo.Key.itemName}: {Mutantes.Contar(mochila, custo.Key)}/{custo.Value}");
        }
        return string.Join("  ·  ", partes);
    }

    private void Refinar(ReceitaPilula receita)
    {
        if (!receita.PodeFazer(mochila)) return;

        InventoryManager inventario = mochila;
        Fechar();
        // As mutantes vão primeiro: cada uma dá pureza extra no refino.
        int mutantes = 0;
        foreach (KeyValuePair<ItemData, int> custo in receita.Custos()) mutantes += Mutantes.Remover(inventario, custo.Key, custo.Value, true);
        float bonus = Mathf.Min(Mutantes.PurezaMaxima, mutantes * Mutantes.PurezaPorMutante);
        MinigameAlquimia.Abrir(receita, inventario, bonus);
    }
}
