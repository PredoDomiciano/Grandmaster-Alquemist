using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Abas da mochila: "Mochila" (os slots, como sempre), "Criar" (PaginaCriar) e "Atributos" (tela
// própria com reino, camada, progresso do cultivo e os números do
// personagem). Fica no painel FundoMochila: na aba Atributos o painel e os
// slots somem e aparece uma janela no estilo das outras do jogo. O reino
// também aparece ao lado das abas.
//
// Tudo é montado na primeira vez que a mochila abre: o TextMeshPro quebra ao
// receber contorno num painel desativado.
public class AbaAtributos : MonoBehaviour
{
    // Altura das abas acima do topo do painel da mochila.
    private const float AlturaAbas = 40f;

    private static readonly Color Faixa = new Color(0.05f, 0.02f, 0.02f, 0.45f);

    private bool montado;
    private enum Aba { Mochila, Atributos, Criar }

    private Aba abaAtual;

    private Image fundoMochila;
    private readonly List<GameObject> conteudoMochila = new List<GameObject>();

    private Image abaMochila;
    private Image abaAtributos;
    private Image abaCriar;
    private PaginaCriar paginaCriar;
    private TextMeshProUGUI reinoAoLado;
    private GameObject pagina;

    private TextMeshProUGUI titulo;
    private TextMeshProUGUI subtitulo;
    private Image barraProgresso;
    private TextMeshProUGUI textoProgresso;
    private TextMeshProUGUI tituloRodape;
    private TextMeshProUGUI rodape;
    private TextMeshProUGUI[] valores;
    private GameObject botaoRomper;

    private static readonly string[] Rotulos =
    {
        "Vida", "Dano da espada",
        "Qi", "Poder do cultivo",
        "Estamina", "Absorção de Qi",
        "Toxicidade", "Andar mais fundo",
    };

    private PlayerHealth vida;
    private PlayerCombat combate;

    private void OnEnable()
    {
        if (!montado) Montar();
        // Toda vez que a mochila abre, começa na aba Mochila.
        Mostrar(Aba.Mochila);
    }

    private void Update()
    {
        if (reinoAoLado != null) reinoAoLado.text = Cultivo.DescricaoNivel();
        if (abaAtual == Aba.Atributos) AtualizarPagina();
        if (abaAtual == Aba.Criar) paginaCriar.Atualizar();
    }

    private void Mostrar(Aba aba)
    {
        abaAtual = aba;
        if (!montado) return;

        bool slots = aba == Aba.Mochila;
        bool atributos = aba == Aba.Atributos;
        if (fundoMochila != null) fundoMochila.enabled = slots;
        foreach (GameObject go in conteudoMochila)
        {
            if (go != null) go.SetActive(slots);
        }
        pagina.SetActive(atributos);
        paginaCriar.gameObject.SetActive(aba == Aba.Criar);

        Color apagada = new Color(0.62f, 0.62f, 0.62f);
        abaMochila.color = slots ? Color.white : apagada;
        abaAtributos.color = atributos ? Color.white : apagada;
        abaCriar.color = aba == Aba.Criar ? Color.white : apagada;
        if (atributos) AtualizarPagina();
    }

    // Com um baú aberto só a página da mochila aparece, sem as abas.
    public void ModoBau(bool bau)
    {
        abaMochila.gameObject.SetActive(!bau);
        abaAtributos.gameObject.SetActive(!bau);
        abaCriar.gameObject.SetActive(!bau);
        reinoAoLado.gameObject.SetActive(!bau);
    }

    private void AtualizarPagina()
    {
        if (vida == null) vida = FindAnyObjectByType<PlayerHealth>();
        if (combate == null) combate = FindAnyObjectByType<PlayerCombat>();

        titulo.text = Cultivo.NomeReino;
        titulo.color = Cultivo.CorReino;
        barraProgresso.color = Cultivo.CorReino;

        if (!Cultivo.Cultivador)
        {
            subtitulo.text = "Você ainda não sabe cultivar";
            barraProgresso.fillAmount = 0f;
            textoProgresso.text = "";
            tituloRodape.text = "Como começar";
            rodape.text = "Os inimigos da masmorra podem guardar um Tomo de Cultivo.";
        }
        else if (Cultivo.NoMaximo)
        {
            subtitulo.text = "9ª camada (auge)";
            barraProgresso.fillAmount = 1f;
            textoProgresso.text = "100%";
            tituloRodape.text = "Auge";
            rodape.text = "Auge do Houtian: o Xiantian ainda não se abre.";
        }
        else
        {
            subtitulo.text = $"{Cultivo.Camada}ª camada";
            barraProgresso.fillAmount = Cultivo.Progresso;
            textoProgresso.text = $"{Mathf.FloorToInt(Cultivo.Progresso * 100f)}%";
            string qi = $"{Mathf.FloorToInt(Cultivo.Qi)} / {Cultivo.QiNecessario:0} Qi";
            tituloRodape.text = (Cultivo.ProximoEhRompimento ? "Romper de reino" : "Próxima camada") + "  ·  " + qi;
            if (Cultivo.ProximoEhRompimento)
            {
                string cor = Cultivo.RequisitoCumprido ? "#78D2A0" : "#F06E5A";
                rodape.text = $"<color={cor}>{Cultivo.DescricaoRequisito}</color>";
            }
            else
            {
                rodape.text = "Aperte M para meditar";
            }
        }

        if (botaoRomper != null) botaoRomper.SetActive(Cultivo.ProntoParaRomper);
        if (Cultivo.Cultivador && Fundacao.Entradas.Count > 0)
        {
            string celestial = Fundacao.TemCelestial ? "  ·  <color=#ECC468>Celestial</color>" : "";
            subtitulo.richText = true;
            subtitulo.enableAutoSizing = true;
            subtitulo.fontSizeMin = 18;
            subtitulo.fontSizeMax = 30;
            subtitulo.text += $"  ·  Fundação: corpo x{Fundacao.MultCorpo:0.00}, Qi x{Fundacao.MultQi:0.00}{celestial}";
        }

        string Par(int atual, int max) => $"{atual} / {max}";
        valores[0].text = vida != null ? Par(vida.CurrentHealth, vida.MaxHealth) : "-";
        valores[1].text = combate != null ? combate.DanoAtual.ToString() : "-";
        valores[2].text = vida != null ? Par(vida.CurrentQi, vida.MaxQi) : "-";
        valores[3].text = $"x{Cultivo.MultiplicadorAtaqueTotal:0.00}";
        valores[4].text = vida != null ? Par(vida.CurrentStamina, vida.MaxStamina) : "-";
        valores[5].text = Cultivo.Cultivador ? $"{Cultivo.TaxaMeditacao(vida):0.0} Qi/s" : "-";
        valores[6].text = vida != null ? $"{vida.Toxicity:0}%" : "-";
        int fundo = PersistenciaMasmorra.Dados.andarMaisFundo;
        valores[7].text = fundo > 0 ? fundo.ToString() : "-";
    }

    // ------------------------------------------------------------------
    // Montagem
    // ------------------------------------------------------------------

    private void Montar()
    {
        montado = true;
        fundoMochila = GetComponent<Image>();
        Vector2 tamanho = ((RectTransform)transform).rect.size;   // 860x700 com a HudNova
        float topo = tamanho.y * 0.5f;

        // Título "Mochila" (com o divisor que o CriarTitulo põe embaixo).
        TemaUI.CriarTitulo(transform, 600f, topo - 72f).text = "Mochila";

        // Tudo o que existe agora (slots e título) some na aba Atributos.
        foreach (Transform filho in transform) conteudoMochila.Add(filho.gameObject);

        // Tela de atributos: janela do jogo (laca e moldura dourada).
        pagina = new GameObject("Tela Atributos", typeof(RectTransform));
        pagina.transform.SetParent(transform, false);
        ((RectTransform)pagina.transform).sizeDelta = tamanho;
        RectTransform janela = TemaUI.CriarJanela(pagina.transform, tamanho);

        titulo = TemaUI.CriarTexto("Reino", janela, 54, TemaUI.Ouro, new Vector2(760f, 66f), new Vector2(0f, 270f));
        titulo.fontStyle = FontStyles.Bold;
        titulo.outlineWidth = 0.2f;
        titulo.outlineColor = new Color32(40, 14, 10, 255);
        subtitulo = Texto("Camada", janela, 30, TemaUI.Creme, new Vector2(760f, 40f), new Vector2(0f, 216f));

        Image fundoBarra = TemaUI.CriarImagem("Barra Fundo", janela, ArteCultivo.Branco, new Color32(30, 18, 14, 255), new Vector2(560f, 26f), false);
        ((RectTransform)fundoBarra.transform).anchoredPosition = new Vector2(-30f, 168f);
        barraProgresso = TemaUI.CriarImagem("Barra", fundoBarra.transform, ArteCultivo.Branco, Color.white, new Vector2(552f, 18f), false);
        barraProgresso.type = Image.Type.Filled;
        barraProgresso.fillMethod = Image.FillMethod.Horizontal;
        textoProgresso = Texto("Porcentagem", janela, 28, TemaUI.Creme, new Vector2(90f, 36f), new Vector2(305f, 168f));
        textoProgresso.alignment = TextAlignmentOptions.Left;

        Image divisor = TemaUI.CriarImagem("Divisor", janela, TemaUI.Divisor, Color.white,
            new Vector2(TemaUI.Divisor.rect.width, TemaUI.Divisor.rect.height) * TemaUI.EscalaPixel, false);
        ((RectTransform)divisor.transform).anchoredPosition = new Vector2(0f, 128f);

        // Atributos em faixas, duas colunas.
        valores = new TextMeshProUGUI[Rotulos.Length];
        for (int i = 0; i < Rotulos.Length; i++)
        {
            float x = i % 2 == 0 ? -194f : 194f;
            float y = 76f - (i / 2) * 64f;

            Image faixa = TemaUI.CriarImagem("Faixa " + Rotulos[i], janela, ArteCultivo.Branco, Faixa, new Vector2(372f, 54f), false);
            ((RectTransform)faixa.transform).anchoredPosition = new Vector2(x, y);

            TextMeshProUGUI rotulo = Texto("Rotulo", faixa.transform, 26, TemaUI.CremeApagado, new Vector2(340f, 40f), Vector2.zero);
            rotulo.alignment = TextAlignmentOptions.Left;
            rotulo.text = Rotulos[i];

            valores[i] = Texto("Valor", faixa.transform, 28, TemaUI.Creme, new Vector2(340f, 40f), Vector2.zero);
            valores[i].alignment = TextAlignmentOptions.Right;
            valores[i].fontStyle = FontStyles.Bold;
        }

        // Rodapé: o que falta para o próximo avanço.
        Image caixa = TemaUI.CriarImagem("Proximo Avanco", janela, ArteCultivo.Branco, Faixa, new Vector2(760f, 96f), false);
        ((RectTransform)caixa.transform).anchoredPosition = new Vector2(0f, -232f);
        tituloRodape = Texto("Titulo", caixa.transform, 26, TemaUI.Ouro, new Vector2(730f, 36f), new Vector2(0f, 20f));
        tituloRodape.fontStyle = FontStyles.Bold;
        rodape = Texto("Texto", caixa.transform, 24, TemaUI.Creme, new Vector2(730f, 34f), new Vector2(0f, -18f));
        rodape.richText = true;

        // Botão de romper, embaixo do rodapé (só aparece pronto para romper).
        BotaoDialogo romper = TemaUI.CriarBotao("Romper", janela, new Vector2(260f, 56f), new Vector2(0f, -312f));
        romper.Rotulo = "Romper reino";
        romper.GetComponent<Button>().onClick.AddListener(() => JanelaRompimento.Abrir());
        botaoRomper = romper.gameObject;
        botaoRomper.SetActive(false);

        // Abas em cima do papel, e o reino à direita delas.
        paginaCriar = PaginaCriar.Criar(transform, tamanho);
        abaMochila = CriarAba("Mochila", new Vector2(-320f, topo + AlturaAbas), () => Mostrar(Aba.Mochila));
        abaAtributos = CriarAba("Atributos", new Vector2(-90f, topo + AlturaAbas), () => Mostrar(Aba.Atributos));
        abaCriar = CriarAba("Criar", new Vector2(140f, topo + AlturaAbas), () => Mostrar(Aba.Criar));
        reinoAoLado = TemaUI.CriarTexto("Reino Ao Lado", transform, 24, TemaUI.Ouro, new Vector2(170f, 50f), new Vector2(345f, topo + AlturaAbas));
        reinoAoLado.alignment = TextAlignmentOptions.Right;
        reinoAoLado.fontStyle = FontStyles.Bold;
        reinoAoLado.outlineWidth = 0.22f;
        reinoAoLado.outlineColor = new Color32(40, 14, 10, 255);
    }

    private static TextMeshProUGUI Texto(string nome, Transform pai, float tamanho, Color cor, Vector2 caixa, Vector2 posicao)
    {
        TextMeshProUGUI t = TemaUI.CriarTexto(nome, pai, tamanho, cor, caixa, posicao);
        t.textWrappingMode = TextWrappingModes.NoWrap;
        return t;
    }

    private Image CriarAba(string nome, Vector2 posicao, UnityEngine.Events.UnityAction aoClicar)
    {
        BotaoDialogo botao = TemaUI.CriarBotao("Aba " + nome, transform, new Vector2(220f, 62f), posicao);
        botao.Rotulo = nome;
        botao.GetComponent<Button>().onClick.AddListener(aoClicar);
        return botao.GetComponent<Image>();
    }
}
