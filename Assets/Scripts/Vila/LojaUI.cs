using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Loja do Wang Fu (ao norte da praça): mostra o que a jogadora tem na mochila
// e quanto o lojista paga por cada coisa, em Pedras Espirituais. "Vender 1" e
// "Vender tudo" por item. Ferramentas e o tomo de cultivo não são vendidos.
// Pausa o jogo enquanto aberta; Esc ou "Sair" fecham.
public class LojaUI : MonoBehaviour
{
    private const int LinhasMaximas = 7;

    private static LojaUI aberta;
    public static bool Aberta => aberta != null;

    // Preço de venda (unidade) pelo nome do asset do item.
    private static readonly Dictionary<string, int> Precos = new Dictionary<string, int>
    {
        { "Stone", 1 }, { "Wood", 2 }, { "Bambu", 2 },
        { "Carvao", 3 }, { "Cobre_Azul", 6 }, { "Seixo_Jade", 10 }, { "Lasca_Cristal", 15 },
        // Minérios por faixa da mina (quanto mais fundo, mais valem) e as gemas espirituais.
        { "Ferro_Estelar", 12 }, { "Prata_Lunar", 25 }, { "Rubi_Jade", 32 }, { "Ouro_Espiritual", 55 },
        { "Bloco_Jade", 45 }, { "Cristal_Roxo", 85 }, { "Meteorito_Celeste", 110 },
        { "Gema_Baixo", 30 }, { "Gema_Medio", 80 }, { "Gema_Alto", 180 }, { "Gema_Superior", 400 }, { "Gema_Celestial", 900 },
        // Materiais dos bichos.
        { "Pele_Lebre", 5 }, { "Chifre_Cervo", 12 }, { "Presa_Javali", 8 }, { "Asa_Morcego", 6 },
        { "Escama_Bronze", 90 }, { "Pelo_Nevoa", 18 }, { "Essencia de Sangue", 16 }, { "Ferrao_Jade", 220 },
        { "Coracao_Jade", 30 }, { "Muco_Cristal", 22 }, { "Garra_Tigre", 320 },
        { "Foice_Louva", 40 }, { "Asa_Vespa", 24 }, { "Placa_Casco", 420 },
        { "Escama_Salamandra", 48 }, { "Cauda_Brasa", 28 }, { "Chifre_Taotie", 520 },
        { "Pinca_Obsidiana", 56 }, { "Centelha_Chama", 32 }, { "Pena_Vermelhao", 620 },
        { "Pele_Sapo", 64 }, { "Seda_Pantano", 38 }, { "Mandibula_Centopeia", 720 },
        { "Alga_Afogado", 70 }, { "Essencia_Fatuo", 42 }, { "Presa_Serpente", 820 },
        { "Cauda_Raposa", 80 }, { "Pena_Trovao", 46 }, { "Chifre_Qilin", 950 },
        { "Pena_Grou", 90 }, { "Talisma_Jiangshi", 52 }, { "Escama_Dragao", 1500 },
        { "Nucleo de Fera 1 Grau", 20 }, { "Nucleo de Fera 2 Grau Maior", 120 },
        { "Cristal de Qi Celeste", 150 }, { "Cristal de Qi Celeste Maior", 400 },
        { "Item_ArrozJade", 5 }, { "Item_Ginseng", 9 }, { "Item_ErvaLua", 12 }, { "Item_LotusCarmesim", 15 }, { "Item_LingzhiPurpura", 12 },
    };
    private const int PrecoPadrao = 4;   // colheita, sementes e o que mais aparecer

    public static int Preco(ItemData item)
    {
        if (item == null || item is ItemFerramenta || item is ItemTomo) return 0;
        return Precos.TryGetValue(item.name, out int p) ? p : PrecoPadrao;
    }

    private InventoryManager inventario;
    private RectTransform lista;
    private TextMeshProUGUI textoPedras;
    private float escalaDeTempoAnterior;

    public static void Abrir(string lojista)
    {
        if (aberta != null) return;
        aberta = Criar(lojista);
        aberta.inventario = FindAnyObjectByType<InventoryManager>();
        aberta.escalaDeTempoAnterior = Time.timeScale > 0f ? Time.timeScale : 1f;
        Time.timeScale = 0f;
        aberta.Atualizar();
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Fechar();
    }

    private void Fechar()
    {
        Time.timeScale = escalaDeTempoAnterior;
        aberta = null;
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (aberta == this)
        {
            aberta = null;
            Time.timeScale = escalaDeTempoAnterior;
        }
    }

    private void Vender(ItemData item, int quantidade)
    {
        if (inventario == null) return;
        int vendidos = inventario.Remover(item, quantidade);
        if (vendidos > 0) Dinheiro.Adicionar(vendidos * Preco(item));
        Atualizar();
    }

    // Refaz as linhas com o que está na mochila agora.
    private void Atualizar()
    {
        textoPedras.text = $"Suas Pedras Espirituais: <color=#78D2A0>{Dinheiro.Pedras}</color>";
        foreach (Transform filho in lista) Destroy(filho.gameObject);

        var itens = new List<ItemData>();
        if (inventario != null)
        {
            foreach (InventorySlot s in inventario.slots)
            {
                if (s != null && s.item != null && s.amount > 0 && Preco(s.item) > 0 && !itens.Contains(s.item)) itens.Add(s.item);
            }
        }

        if (itens.Count == 0)
        {
            TextMeshProUGUI vazio = TemaUI.CriarTexto("Vazio", lista, 26, TemaUI.CremeApagado, new Vector2(820f, 120f), new Vector2(0f, 80f));
            vazio.text = "Você não tem nada para vender.\nTraga minérios, núcleos e cristais da mina!";
            return;
        }

        for (int i = 0; i < itens.Count && i < LinhasMaximas; i++)
        {
            ItemData item = itens[i];
            int qtd = inventario.Contar(item);
            float y = 178f - i * 68f;

            Image faixa = TemaUI.CriarImagem("Linha " + item.itemName, lista, ArteCultivo.Branco, new Color(0.05f, 0.02f, 0.02f, 0.45f), new Vector2(860f, 62f), false);
            ((RectTransform)faixa.transform).anchoredPosition = new Vector2(0f, y);

            Image icone = TemaUI.CriarImagem("Icone", faixa.transform, item.icon, Color.white, new Vector2(48f, 48f), false);
            icone.preserveAspect = true;
            ((RectTransform)icone.transform).anchoredPosition = new Vector2(-400f, 0f);

            TextMeshProUGUI nome = TemaUI.CriarTexto("Nome", faixa.transform, 24, TemaUI.Creme, new Vector2(300f, 50f), new Vector2(-210f, 0f));
            nome.alignment = TextAlignmentOptions.Left;
            nome.text = $"{item.itemName}  <color=#BEAA8C>x{qtd}</color>";
            nome.textWrappingMode = TextWrappingModes.NoWrap;
            nome.overflowMode = TextOverflowModes.Ellipsis;

            TextMeshProUGUI preco = TemaUI.CriarTexto("Preco", faixa.transform, 22, TemaUI.Jade, new Vector2(120f, 50f), new Vector2(20f, 0f));
            preco.text = $"{Preco(item)} cada";

            BotaoDialogo um = TemaUI.CriarBotao("Vender 1", faixa.transform, new Vector2(150f, 50f), new Vector2(185f, 0f));
            um.Rotulo = "Vender 1";
            um.GetComponent<Button>().onClick.AddListener(() => Vender(item, 1));

            BotaoDialogo tudo = TemaUI.CriarBotao("Vender tudo", faixa.transform, new Vector2(170f, 50f), new Vector2(350f, 0f));
            tudo.Rotulo = "Vender tudo";
            tudo.GetComponent<Button>().onClick.AddListener(() => Vender(item, qtd));
        }
    }

    private static LojaUI Criar(string lojista)
    {
        Canvas canvas = TemaUI.CriarCanvas("Loja", 475);
        var loja = canvas.gameObject.AddComponent<LojaUI>();

        Image fundo = TemaUI.CriarImagem("Escurecer", canvas.transform, null, new Color(0f, 0f, 0f, 0.55f), Vector2.zero, false);
        TemaUI.Esticar((RectTransform)fundo.transform);

        RectTransform janela = TemaUI.CriarJanela(canvas.transform, new Vector2(980f, 760f));
        TemaUI.CriarTitulo(janela, 880f, 320f).text = $"Loja de {lojista}";

        loja.textoPedras = TemaUI.CriarTexto("Pedras", janela, 26, TemaUI.Creme, new Vector2(860f, 36f), new Vector2(0f, 236f));
        loja.textoPedras.richText = true;

        var area = new GameObject("Itens", typeof(RectTransform));
        area.transform.SetParent(janela, false);
        loja.lista = (RectTransform)area.transform;
        loja.lista.sizeDelta = new Vector2(880f, 500f);

        BotaoDialogo sair = TemaUI.CriarBotao("Sair", janela, new Vector2(220f, 60f), new Vector2(0f, -320f));
        sair.Rotulo = "Sair";
        sair.GetComponent<Button>().onClick.AddListener(loja.Fechar);
        return loja;
    }
}
