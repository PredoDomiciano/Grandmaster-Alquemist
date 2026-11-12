using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Janela do rompimento de reino. Com a barra cheia e o guardião da faixa
// vencido, a jogadora escolhe como romper:
//   Crus   -> 1 minério e 1 planta da faixa (podem ser de categorias
//             diferentes). Minério = vida e estamina; planta = Qi.
//   Pílula -> uma pílula de avanço daquele reino: os dois bônus + dano.
// O que for escolhido fica gravado na Fundação para sempre.
// Abre pela aba Atributos (botão Romper), pelo M na barreira ou usando a
// pílula. Fecha com E ou Esc (o Esc passa pelo PauseMenuController).
public class JanelaRompimento : MonoBehaviour
{
    private static readonly Color Faixa = new Color(0.05f, 0.02f, 0.02f, 0.45f);
    private static readonly Color FaixaEscolhida = new Color(0.55f, 0.38f, 0.08f, 0.55f);

    private static JanelaRompimento aberta;

    private InventoryManager mochila;
    private TabelaRompimento.Conjunto conjunto;
    private RectTransform janela;
    private readonly List<GameObject> conteudo = new List<GameObject>();
    private int quadroAbriu;
    private bool modoPilula;
    private int minerioEscolhido = -1;
    private int plantaEscolhida = -1;
    private ItemPilulaAvanco pilulaEscolhida;

    public static bool Aberta => aberta != null;

    public static void Abrir(ItemPilulaAvanco pilula = null)
    {
        if (aberta != null) return;
        if (!Cultivo.ProntoParaRomper)
        {
            AvisoTela.Mostrar("Rompimento", Cultivo.ProximoEhRompimento
                ? Cultivo.DescricaoRequisito + "." : "Encha a barra de cultivo até a 9ª camada primeiro.", TemaUI.CremeApagado, 2.6f);
            return;
        }

        GameObject jogadora = GameObject.FindGameObjectWithTag("Player");
        if (jogadora == null) return;
        InventoryInputController.FecharSeAberta();

        Canvas canvas = TemaUI.CriarCanvas("Janela do Rompimento", 470);
        aberta = canvas.gameObject.AddComponent<JanelaRompimento>();
        aberta.mochila = jogadora.GetComponent<InventoryManager>();
        TabelaRompimento tabela = TabelaRompimento.Carregar();
        aberta.conjunto = tabela != null ? tabela.DoReino(Cultivo.ReinoDestino) : null;
        aberta.quadroAbriu = Time.frameCount;
        aberta.pilulaEscolhida = pilula;
        aberta.modoPilula = pilula != null;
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

    // ------------------------------------------------------------------
    // Montagem
    // ------------------------------------------------------------------

    private void Montar(Transform raiz)
    {
        Image fundo = TemaUI.CriarImagem("Escurecer", raiz, null, new Color(0f, 0f, 0f, 0.55f), Vector2.zero, false);
        TemaUI.Esticar((RectTransform)fundo.transform);

        var tamanho = new Vector2(1060f, 820f);
        janela = TemaUI.CriarJanela(raiz, tamanho);
        TemaUI.CriarTitulo(janela, 800f, tamanho.y * 0.5f - 72f).text = "Rompimento";

        int destino = Cultivo.ReinoDestino;
        TextMeshProUGUI sub = Texto(janela, "Destino", 28, Cultivo.CoresReinos[destino], new Vector2(900f, 40f), new Vector2(0f, 276f),
            $"Para a {Cultivo.NomesReinos[destino]}");
        sub.fontStyle = FontStyles.Bold;

        CriarBotaoAba("Crus", new Vector2(-130f, 222f), false);
        CriarBotaoAba("Pílula", new Vector2(130f, 222f), true);

        MostrarConteudo();
    }

    private void CriarBotaoAba(string rotulo, Vector2 posicao, bool pilula)
    {
        BotaoDialogo botao = TemaUI.CriarBotao("Aba " + rotulo, janela, new Vector2(220f, 56f), posicao);
        botao.Rotulo = rotulo;
        botao.GetComponent<Button>().onClick.AddListener(() =>
        {
            modoPilula = pilula;
            MostrarConteudo();
        });
    }

    private void MostrarConteudo()
    {
        foreach (GameObject g in conteudo) Destroy(g);
        conteudo.Clear();

        if (conjunto == null)
        {
            // Sem os assets gerados (menu Ferramentas/Cultivo/Criar Rompimentos):
            // deixa romper com fundação baixa para ninguém ficar travado.
            Adicionar(Texto(janela, "Sem Tabela", 26, TemaUI.VermelhoAviso, new Vector2(900f, 120f), new Vector2(0f, 60f),
                "Os materiais de rompimento ainda não foram criados (menu Ferramentas/Cultivo/Criar Rompimentos).").gameObject);
            Adicionar(BotaoRomper("Romper (fundação baixa)", true, () => Concluir(CategoriaMaterial.Baixo, CategoriaMaterial.Baixo, 0f, null)));
            return;
        }

        if (modoPilula) MostrarPilulas();
        else MostrarCrus();
    }

    // --- Crus -----------------------------------------------------------

    private void MostrarCrus()
    {
        Adicionar(Texto(janela, "Cabeca Minerio", 26, TemaUI.Ouro, new Vector2(460f, 36f), new Vector2(-250f, 168f), "Minério: vida e estamina").gameObject);
        Adicionar(Texto(janela, "Cabeca Planta", 26, TemaUI.Ouro, new Vector2(460f, 36f), new Vector2(250f, 168f), "Planta: Qi").gameObject);

        for (int c = 3; c >= 0; c--)
        {
            float y = 112f - (3 - c) * 82f;
            CriarOpcao(conjunto.minerios[c], c, new Vector2(-250f, y), true);
            CriarOpcao(conjunto.plantas[c], c, new Vector2(250f, y), false);
        }

        string previa;
        Color corPrevia = TemaUI.Creme;
        if (minerioEscolhido < 0 || plantaEscolhida < 0)
        {
            previa = "Escolha um minério e uma planta.";
            corPrevia = TemaUI.CremeApagado;
        }
        else
        {
            previa = $"Vida e estamina x{Fundacao.Fator(minerioEscolhido):0.00}  ·  Qi x{Fundacao.Fator(plantaEscolhida):0.00}";
            if (minerioEscolhido == 3 && plantaEscolhida == 3)
            {
                previa += $"\nFundação Celestial: +{Mathf.RoundToInt((Fundacao.BonusCelestial - 1f) * 100f)}% em tudo!";
                corPrevia = TemaUI.Ouro;
            }
        }
        Adicionar(Texto(janela, "Previa", 26, corPrevia, new Vector2(940f, 70f), new Vector2(0f, -222f), previa).gameObject);
        Adicionar(Texto(janela, "Aviso", 22, TemaUI.VermelhoAviso, new Vector2(940f, 30f), new Vector2(0f, -268f),
            "A fundação fica gravada para sempre: escolha com calma.").gameObject);

        bool pode = minerioEscolhido >= 0 && plantaEscolhida >= 0;
        Adicionar(BotaoRomper("Romper", pode, () =>
        {
            int m = minerioEscolhido, p = plantaEscolhida;
            if (!Tem(conjunto.minerios[m], m) || !Tem(conjunto.plantas[p], p)) return;
            mochila.Remover(conjunto.minerios[m], Fundacao.QuantidadePedida[m]);
            Mutantes.Remover(mochila, conjunto.plantas[p], Fundacao.QuantidadePedida[p], false);
            Concluir((CategoriaMaterial)m, (CategoriaMaterial)p, 0f, null);
        }));
    }

    private void CriarOpcao(ItemData item, int categoria, Vector2 posicao, bool ehMinerio)
    {
        bool escolhida = ehMinerio ? minerioEscolhido == categoria : plantaEscolhida == categoria;
        Image faixa = TemaUI.CriarImagem("Opcao", janela, ArteCultivo.Branco, escolhida ? FaixaEscolhida : Faixa, new Vector2(470f, 74f), false);
        ((RectTransform)faixa.transform).anchoredPosition = posicao;
        Adicionar(faixa.gameObject);

        int pedido = Fundacao.QuantidadePedida[categoria];
        int tem = Mutantes.Contar(mochila, item);   // a mutante conta como a planta comum
        bool basta = item != null && tem >= pedido;

        if (item != null && item.icon != null)
        {
            Image icone = TemaUI.CriarImagem("Icone", faixa.transform, item.icon, basta ? Color.white : new Color(1f, 1f, 1f, 0.4f), new Vector2(56f, 56f), false);
            icone.preserveAspect = true;
            icone.raycastTarget = false;
            ((RectTransform)icone.transform).anchoredPosition = new Vector2(-196f, 0f);
        }

        TextMeshProUGUI nome = Texto(faixa.transform, "Nome", 22, Fundacao.CoresCategoria[categoria], new Vector2(380f, 30f), new Vector2(30f, 14f),
            $"{Fundacao.NomeCategoria(categoria)}: {(item != null ? item.itemName : "?")}");
        nome.alignment = TextAlignmentOptions.Left;
        nome.fontStyle = FontStyles.Bold;
        TemaUI.CaberNumaLinha(nome, 14f);
        TextMeshProUGUI qtd = Texto(faixa.transform, "Quantidade", 20, basta ? TemaUI.Jade : TemaUI.VermelhoAviso, new Vector2(380f, 28f), new Vector2(30f, -16f),
            $"{tem}/{pedido}  ·  x{Fundacao.Fator(categoria):0.00}");
        qtd.alignment = TextAlignmentOptions.Left;
        TemaUI.CaberNumaLinha(qtd, 14f);

        if (!basta) return;
        faixa.raycastTarget = true;
        Button botao = faixa.gameObject.AddComponent<Button>();
        botao.transition = Selectable.Transition.None;
        botao.onClick.AddListener(() =>
        {
            if (ehMinerio) minerioEscolhido = categoria;
            else plantaEscolhida = categoria;
            MostrarConteudo();
        });
    }

    private bool Tem(ItemData item, int categoria) =>
        item != null && Mutantes.Contar(mochila, item) >= Fundacao.QuantidadePedida[categoria];

    // --- Pílula ---------------------------------------------------------

    private void MostrarPilulas()
    {
        var pilulas = new List<ItemPilulaAvanco>();
        foreach (InventorySlot slot in mochila.slots)
        {
            if (slot != null && slot.item is ItemPilulaAvanco p && slot.amount > 0 &&
                p.reinoDestino == Cultivo.ReinoDestino && !pilulas.Contains(p))
            {
                pilulas.Add(p);
            }
        }
        pilulas.Sort((a, b) => (b.PoderExtra).CompareTo(a.PoderExtra));

        if (pilulas.Count == 0)
        {
            Adicionar(Texto(janela, "Sem Pilula", 26, TemaUI.CremeApagado, new Vector2(900f, 140f), new Vector2(0f, 40f),
                "Você não tem pílula de avanço deste reino.\nRefine uma no caldeirão: um minério e uma planta da mesma categoria.").gameObject);
            return;
        }

        if (pilulaEscolhida == null || !pilulas.Contains(pilulaEscolhida)) pilulaEscolhida = pilulas[0];

        for (int i = 0; i < pilulas.Count && i < 5; i++)
        {
            ItemPilulaAvanco p = pilulas[i];
            float y = 150f - i * 78f;
            Image faixa = TemaUI.CriarImagem("Pilula", janela, ArteCultivo.Branco, p == pilulaEscolhida ? FaixaEscolhida : Faixa, new Vector2(940f, 70f), false);
            ((RectTransform)faixa.transform).anchoredPosition = new Vector2(0f, y);
            Adicionar(faixa.gameObject);
            if (p.icon != null)
            {
                Image icone = TemaUI.CriarImagem("Icone", faixa.transform, p.icon, Color.white, new Vector2(54f, 54f), false);
                icone.preserveAspect = true;
                icone.raycastTarget = false;
                ((RectTransform)icone.transform).anchoredPosition = new Vector2(-430f, 0f);
            }
            int c = (int)p.categoria;
            TextMeshProUGUI t = Texto(faixa.transform, "Texto", 22, Fundacao.CoresCategoria[c], new Vector2(820f, 60f), new Vector2(40f, 0f),
                $"<b>{p.itemName}</b>  ({mochila.Contar(p)})\n<color=#F0E4C8>Vida e estamina x{Fundacao.Fator(c):0.00}  ·  Qi x{Fundacao.Fator(c):0.00}  ·  dano +{Mathf.RoundToInt(p.PoderExtra * 100f)}%</color>");
            t.alignment = TextAlignmentOptions.Left;
            t.richText = true;

            faixa.raycastTarget = true;
            Button botao = faixa.gameObject.AddComponent<Button>();
            botao.transition = Selectable.Transition.None;
            botao.onClick.AddListener(() => { pilulaEscolhida = p; MostrarConteudo(); });
        }

        string previa = pilulaEscolhida.categoria == CategoriaMaterial.Supremo
            ? "Pílula suprema: Fundação Celestial!" : "A fundação fica gravada para sempre.";
        Adicionar(Texto(janela, "Previa", 24, pilulaEscolhida.categoria == CategoriaMaterial.Supremo ? TemaUI.Ouro : TemaUI.VermelhoAviso,
            new Vector2(940f, 40f), new Vector2(0f, -250f), previa).gameObject);

        Adicionar(BotaoRomper("Tomar e romper", true, () =>
        {
            ItemPilulaAvanco p = pilulaEscolhida;
            if (p == null || mochila.Contar(p) <= 0) return;
            mochila.Remover(p, 1);
            Concluir(p.categoria, p.categoria, p.PoderExtra, p);
        }));
    }

    // --- Comum ----------------------------------------------------------

    private GameObject BotaoRomper(string rotulo, bool ativo, UnityEngine.Events.UnityAction acao)
    {
        BotaoDialogo botao = TemaUI.CriarBotao("Romper", janela, new Vector2(340f, 66f), new Vector2(0f, -332f));
        botao.Rotulo = rotulo;
        Button b = botao.GetComponent<Button>();
        b.interactable = ativo;
        b.onClick.AddListener(acao);
        return botao.gameObject;
    }

    private void Concluir(CategoriaMaterial minerio, CategoriaMaterial planta, float poder, ItemPilulaAvanco pilula)
    {
        Fechar();
        if (pilula != null && pilula.toxina > 0f)
        {
            PlayerHealth corpo = FindAnyObjectByType<PlayerHealth>();
            if (corpo != null) corpo.AddToxicity(pilula.toxina);
        }
        Cultivo.Romper(minerio, planta, poder);
    }

    private void Adicionar(GameObject g) => conteudo.Add(g);

    private static TextMeshProUGUI Texto(Transform pai, string nome, float tamanho, Color cor, Vector2 caixa, Vector2 posicao, string conteudo)
    {
        TextMeshProUGUI t = TemaUI.CriarTexto(nome, pai, tamanho, cor, caixa, posicao);
        t.text = conteudo;
        return t;
    }
}
