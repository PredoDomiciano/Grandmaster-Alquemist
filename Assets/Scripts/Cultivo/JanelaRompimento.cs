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
// Com os materiais escolhidos abre o MinigameRompimento (quebrar o portão do reino): vencendo, gasta os materiais
// e rompe; perdendo, os materiais ficam e 10% do Qi da barreira se dispersa.
// Desenho: mesma madeira e placas dos minijogos (ArteMinijogo) com a cena do corpo em lótus no meio (CenaCultivo).
// Abre pela aba Atributos (botão Romper), pelo M na barreira ou usando a
// pílula. Fecha com E ou Esc (o Esc passa pelo PauseMenuController).
public class JanelaRompimento : MonoBehaviour
{
    private const float PerdaAoFalhar = 0.10f;

    private static JanelaRompimento aberta;

    private InventoryManager mochila;
    private TabelaRompimento.Conjunto conjunto;
    private RectTransform janela;
    private readonly List<GameObject> conteudo = new List<GameObject>();
    private int quadroAbriu;
    private CenaCultivo cena;
    private Image ofertaMinerio, ofertaPlanta;
    private Button abaCrus, abaPilula;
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

        RectTransform tela = ArteMenu.CriarTela("Janela do Rompimento", 470, out Canvas canvas);
        aberta = canvas.gameObject.AddComponent<JanelaRompimento>();
        aberta.janela = tela;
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
            return;
        }
        if (cena == null) return;
        cena.Progresso = (minerioEscolhido >= 0 ? 0.5f : 0f) + (plantaEscolhida >= 0 ? 0.5f : 0f);
        if (modoPilula) cena.Progresso = pilulaEscolhida != null ? 1f : 0f;
        cena.Atualizar(Time.unscaledDeltaTime);
        // As oferendas flutuam dos dois lados do corpo.
        float sobe = Mathf.Round(2f * Mathf.Sin(Time.unscaledTime * 2.2f)), desce = Mathf.Round(2f * Mathf.Sin(Time.unscaledTime * 2.2f + 1.6f));
        ofertaMinerio.rectTransform.anchoredPosition = new Vector2(20f, 100f + sobe) * ArteMinijogo.E;
        ofertaPlanta.rectTransform.anchoredPosition = new Vector2(108f, 100f + desce) * ArteMinijogo.E;
    }

    // ------------------------------------------------------------------
    // Montagem
    // ------------------------------------------------------------------

    private void Montar(Transform raiz)
    {
        int destino = Cultivo.ReinoDestino;
        Color cor = Cultivo.CoresReinos[destino];
        ArteMenu.Veu(raiz, new Color(0f, 0f, 0f, 0.6f));
        ArteMinijogo.Imagem("Painel", janela, ArteMinijogo.S("Alq_Painel"), 16f, 14f);
        ArteMinijogo.Imagem("Placa", janela, ArteMinijogo.S("Alq_Placa"), 130f, 4f);
        ArteMinijogo.Texto("Titulo", janela, "Rompimento", 140f, 6f, 200f, 19f, 46f, ArteMenu.OuroTexto, TextAlignmentOptions.Center, true, ArteMenu.ContornoTitulo);
        ArteMinijogo.Texto("Destino", janela, $"Para a {Cultivo.NomesReinos[destino]}", 130f, 30f, 220f, 14f, 32f, cor);

        // No meio, a noite da plataforma com o corpo em lótus: acende conforme a escolha.
        RectTransform quadro = ArteMinijogo.Janela("Cena", janela, 176f, 50f, 128f, 132f);
        ArteMinijogo.Imagem("Noite", quadro, ArteMinijogo.S("Romp_Fundo"), -176f, -104f);
        cena = new CenaCultivo(quadro, new Vector2(64f, 66f), cor, false);
        ofertaMinerio = ArteMinijogo.Solta("Oferta minerio", quadro, null, 20f, 100f);
        ofertaPlanta = ArteMinijogo.Solta("Oferta planta", quadro, null, 108f, 100f);
        ofertaMinerio.rectTransform.sizeDelta = ofertaPlanta.rectTransform.sizeDelta = new Vector2(16f, 16f) * ArteMinijogo.E;
        foreach ((float x, float y, float w, float h) in new[] { (174f, 48f, 132f, 2f), (174f, 182f, 132f, 2f), (174f, 50f, 2f, 132f), (304f, 50f, 2f, 132f) })
            ArteMenu.Bloco("Moldura", janela, TemaUI.Ouro, x, y, w, h);

        abaCrus = BotaoAba("Crus", 32f, false);
        abaPilula = BotaoAba("Pílula", 378f, true);
        Button voltar = ArteMenu.Botao("Voltar", janela, "Voltar", 378f, 236f, 70, Fechar);
        voltar.navigation = new Navigation { mode = Navigation.Mode.None };

        MostrarConteudo();
    }

    private Button BotaoAba(string rotulo, float x, bool pilula)
    {
        Button b = ArteMenu.Botao("Aba " + rotulo, janela, rotulo, x, 29f, 70, () =>
        {
            modoPilula = pilula;
            ArteMinijogo.SoltarFoco();
            MostrarConteudo();
        });
        b.navigation = new Navigation { mode = Navigation.Mode.None };
        return b;
    }

    private static void Oferecer(Image onde, ItemData item)
    {
        onde.sprite = item != null ? item.icon : null;
        onde.preserveAspect = true;
        onde.color = onde.sprite != null ? Color.white : Color.clear;
    }

    private void MostrarConteudo()
    {
        foreach (GameObject g in conteudo) Destroy(g);
        conteudo.Clear();
        ((Image)abaCrus.targetGraphic).color = modoPilula ? new Color(0.6f, 0.56f, 0.54f) : Color.white;
        ((Image)abaPilula.targetGraphic).color = modoPilula ? Color.white : new Color(0.6f, 0.56f, 0.54f);

        if (conjunto == null)
        {
            // Sem os assets gerados (menu Ferramentas/Cultivo/Criar Rompimentos):
            // deixa romper com fundação baixa para ninguém ficar travado.
            Aviso("Os materiais de rompimento ainda não foram criados (menu Ferramentas/Cultivo/Criar Rompimentos).", TemaUI.VermelhoAviso, 196f);
            Adicionar(BotaoRomper("Romper (fundação baixa)", true, () => Desafiar(CategoriaMaterial.Baixo, CategoriaMaterial.Baixo, 0f, null, null)));
            return;
        }

        if (modoPilula) MostrarPilulas();
        else MostrarCrus();
    }

    // --- Crus -----------------------------------------------------------

    private void MostrarCrus()
    {
        Rotulo("Minério: vida e estamina", 34f);
        Rotulo("Planta: Qi", 310f);
        for (int c = 3; c >= 0; c--)
        {
            float y = 66f + (3 - c) * 29f;
            CriarOpcao(conjunto.minerios[c], c, 34f, y, true);
            CriarOpcao(conjunto.plantas[c], c, 310f, y, false);
        }
        Oferecer(ofertaMinerio, minerioEscolhido >= 0 ? conjunto.minerios[minerioEscolhido] : null);
        Oferecer(ofertaPlanta, plantaEscolhida >= 0 ? conjunto.plantas[plantaEscolhida] : null);

        bool pode = minerioEscolhido >= 0 && plantaEscolhida >= 0;
        if (!pode) Aviso("Escolha um minério e uma planta.", ArteMenu.Dica, 189f);
        else if (minerioEscolhido == 3 && plantaEscolhida == 3)
            Aviso($"Fundação Celestial: +{Mathf.RoundToInt((Fundacao.BonusCelestial - 1f) * 100f)}% em tudo!", ArteMenu.OuroTexto, 189f);
        else Aviso($"Vida e estamina x{Fundacao.Fator(minerioEscolhido):0.00}  ·  Qi x{Fundacao.Fator(plantaEscolhida):0.00}", ArteMenu.CremeTexto, 189f);
        Lembretes();

        Adicionar(BotaoRomper("Romper", pode, () =>
        {
            int m = minerioEscolhido, p = plantaEscolhida;
            if (!Tem(conjunto.minerios[m], m) || !Tem(conjunto.plantas[p], p)) return;
            InventoryManager bolsa = mochila;
            ItemData minerio = conjunto.minerios[m], planta = conjunto.plantas[p];
            Desafiar((CategoriaMaterial)m, (CategoriaMaterial)p, 0f, null, () =>
            {
                bolsa.Remover(minerio, Fundacao.QuantidadePedida[m]);
                Mutantes.Remover(bolsa, planta, Fundacao.QuantidadePedida[p], false);
            });
        }));
    }

    private void CriarOpcao(ItemData item, int categoria, float x, float y, bool ehMinerio)
    {
        int pedido = Fundacao.QuantidadePedida[categoria];
        int tem = Mutantes.Contar(mochila, item);   // a mutante conta como a planta comum
        bool basta = item != null && tem >= pedido;
        Image linha = Linha(item, x, y, (ehMinerio ? minerioEscolhido : plantaEscolhida) == categoria, basta,
            $"{Idioma.T(Fundacao.NomeCategoria(categoria))}: {(item != null ? Idioma.T(item.itemName) : "?")}", Fundacao.CoresCategoria[categoria],
            $"{tem}/{pedido}  ·  x{Fundacao.Fator(categoria):0.00}", basta ? TemaUI.Jade : TemaUI.VermelhoAviso);
        if (!basta) return;
        Clicavel(linha, () =>
        {
            if (ehMinerio) minerioEscolhido = categoria;
            else plantaEscolhida = categoria;
        });
    }

    // Uma plaquinha com o desenho do item e duas linhas de texto.
    private Image Linha(ItemData item, float x, float y, bool escolhida, bool basta, string nome, Color corNome, string detalhe, Color corDetalhe)
    {
        Image linha = ArteMinijogo.Imagem("Opcao", janela, ArteMinijogo.S(escolhida ? "Alq_Passo_Atual" : "Alq_Passo_Espera"), x, y);
        Adicionar(linha.gameObject);
        if (item != null && item.icon != null)
        {
            Image icone = ArteMinijogo.Solta("Icone", linha.transform, item.icon, 13f, 13f);
            icone.preserveAspect = true;
            icone.rectTransform.sizeDelta = new Vector2(16f, 16f) * ArteMinijogo.E;
            if (!basta) icone.color = new Color(1f, 1f, 1f, 0.4f);
        }
        if (escolhida) { corNome = Color.Lerp(corNome, Color.white, 0.6f); corDetalhe = Color.Lerp(corDetalhe, Color.white, 0.7f); }
        ArteMinijogo.Texto("Nome", linha.transform, nome, 27f, 2f, 105f, 12f, 23f, corNome, TextAlignmentOptions.MidlineLeft);
        ArteMinijogo.Texto("Detalhe", linha.transform, detalhe, 27f, 12.5f, 105f, 11f, 21f, corDetalhe, TextAlignmentOptions.MidlineLeft);
        return linha;
    }

    private void Clicavel(Image linha, System.Action escolher)
    {
        linha.raycastTarget = true;
        Button botao = linha.gameObject.AddComponent<Button>();
        botao.targetGraphic = linha;
        botao.navigation = new Navigation { mode = Navigation.Mode.None };
        botao.onClick.AddListener(() => { escolher(); MostrarConteudo(); });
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

        Rotulo("Pílulas de avanço", 34f);
        Rotulo("O que ela dá", 310f);
        if (pilulas.Count == 0)
        {
            pilulaEscolhida = null;
            Oferecer(ofertaMinerio, null);
            Oferecer(ofertaPlanta, null);
            Aviso("Você não tem pílula de avanço deste reino.", ArteMenu.CremeTexto, 189f);
            Aviso("Refine uma no caldeirão: um minério e uma planta da mesma categoria.", ArteMenu.Dica, 202f);
            return;
        }

        if (pilulaEscolhida == null || !pilulas.Contains(pilulaEscolhida)) pilulaEscolhida = pilulas[0];
        for (int i = 0; i < pilulas.Count && i < 4; i++)
        {
            ItemPilulaAvanco p = pilulas[i];
            Image linha = Linha(p, 34f, 66f + i * 29f, p == pilulaEscolhida, true, Idioma.T(p.itemName), Fundacao.CoresCategoria[(int)p.categoria],
                $"Você tem: {mochila.Contar(p)}", ArteMenu.Dica);
            Clicavel(linha, () => pilulaEscolhida = p);
        }

        int c = (int)pilulaEscolhida.categoria;
        Oferecer(ofertaMinerio, pilulaEscolhida);
        Oferecer(ofertaPlanta, null);
        Ganho($"Vida e estamina x{Fundacao.Fator(c):0.00}", 0);
        Ganho($"Qi x{Fundacao.Fator(c):0.00}", 1);
        Ganho($"Dano +{Mathf.RoundToInt(pilulaEscolhida.PoderExtra * 100f)}%", 2);
        Ganho("Mais uma pétala no rompimento", 3);
        if (pilulaEscolhida.categoria == CategoriaMaterial.Supremo) Aviso("Pílula suprema: Fundação Celestial!", ArteMenu.OuroTexto, 189f);
        else Aviso(pilulaEscolhida.itemName, Fundacao.CoresCategoria[c], 189f);
        Lembretes();

        Adicionar(BotaoRomper("Tomar e romper", true, () =>
        {
            ItemPilulaAvanco p = pilulaEscolhida;
            InventoryManager bolsa = mochila;
            if (p == null || bolsa.Contar(p) <= 0) return;
            Desafiar(p.categoria, p.categoria, p.PoderExtra, p, () => bolsa.Remover(p, 1));
        }));
    }

    private void Ganho(string texto, int i) => Adicionar(ArteMinijogo.Texto("Ganho " + i, janela, texto, 312f, 70f + i * 20f, 132f, 16f, 27f,
        ArteMenu.CremeTexto, TextAlignmentOptions.MidlineLeft).gameObject);

    // --- Comum ----------------------------------------------------------

    private void Rotulo(string texto, float x) =>
        Adicionar(ArteMinijogo.Texto("Cabeca", janela, texto, x, 51f, 136f, 13f, 27f, ArteMenu.OuroTexto).gameObject);

    private void Aviso(string texto, Color cor, float y) =>
        Adicionar(ArteMinijogo.Texto("Aviso", janela, texto, 40f, y, 400f, 14f, 30f, cor).gameObject);

    private void Lembretes()
    {
        Adicionar(ArteMinijogo.Texto("Lembrete 1", janela, "A fundação fica gravada para sempre: escolha com calma.", 40f, 204f, 400f, 12f, 24f, TemaUI.VermelhoAviso).gameObject);
        Adicionar(ArteMinijogo.Texto("Lembrete 2", janela, "Os materiais só são gastos se o portão do reino se abrir.", 40f, 216f, 400f, 12f, 24f, ArteMenu.Dica).gameObject);
    }

    private GameObject BotaoRomper(string rotulo, bool ativo, System.Action acao)
    {
        Button b = ArteMenu.Botao("Romper", janela, rotulo, 190f, 234f, 100, acao);
        b.navigation = new Navigation { mode = Navigation.Mode.None };
        b.interactable = ativo;
        return b.gameObject;
    }

    // Abre o minijogo do portão; só gasta os materiais (e toma a pílula) se ele cair.
    private static void Desafiar(CategoriaMaterial minerio, CategoriaMaterial planta, float poder, ItemPilulaAvanco pilula, System.Action gastar)
    {
        Fechar();
        MinigameRompimento.Abrir(Cultivo.ReinoDestino, pilula != null, venceu =>
        {
            if (!venceu)
            {
                Cultivo.PerderQi(PerdaAoFalhar);
                AvisoTela.Mostrar("O portão resistiu", "Parte do Qi se dispersou, mas os materiais continuam com você. Medite e tente de novo.", TemaUI.CremeApagado, 3.4f);
                return;
            }
            gastar?.Invoke();
            if (pilula != null && pilula.toxina > 0f)
            {
                PlayerHealth corpo = FindAnyObjectByType<PlayerHealth>();
                if (corpo != null) corpo.AddToxicity(pilula.toxina);
            }
            Cultivo.Romper(minerio, planta, poder);
        });
    }

    private void Adicionar(GameObject g) => conteudo.Add(g);
}
