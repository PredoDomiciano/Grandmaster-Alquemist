using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Loja do Wang Fu (ao norte da praça), com duas abas:
//  - Vender: o que a jogadora tem na mochila e quanto o lojista paga por cada
//    coisa, em Pedras Espirituais ("Vender 1" e "Vender tudo"). Ferramentas e
//    o tomo de cultivo não são vendidos.
//  - Comprar: sementes. As 5 básicas sempre; a baixa e a média de cada faixa da
//    mina ficam à venda depois que a jogadora chega ao 1º andar da faixa.
// Pausa o jogo enquanto aberta; Esc ou "Sair" fecham.
public class LojaUI : MonoBehaviour
{
    private const int LinhasPorPagina = 6;

    // Sementes básicas (CropData pelo nome do asset).
    private static readonly string[] PlantasBasicas = { "Crop_ArrozJade", "Crop_Ginseng", "Crop_ErvaLua", "Crop_LingzhiPurpura", "Crop_LotusCarmesim" };

    private static LojaUI aberta;
    public static bool Aberta => aberta != null;

    // Preço de venda (unidade) pelo nome do asset do item.
    private static readonly Dictionary<string, int> Precos = new Dictionary<string, int>
    {
        { "Stone", 1 }, { "Wood", 2 }, { "Bambu", 2 }, { "Madeira_Antiga", 30 },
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
        // Peixes.
        { "Carpa_Prateada", 8 }, { "Bagre_Lodo", 12 }, { "Perca_Jade", 18 }, { "Enguia_Lago", 30 },
        { "Carpa_Arrozal", 14 }, { "Carpa_Dourada", 45 }, { "Peixe_Lua", 60 }, { "Koi_Espiritual", 200 },
        { "Nucleo de Fera 1 Grau", 20 }, { "Nucleo de Fera 2 Grau Maior", 120 },
        { "Cristal de Qi Celeste", 150 }, { "Cristal de Qi Celeste Maior", 400 },
        { "Item_ArrozJade", 5 }, { "Item_Ginseng", 9 }, { "Item_ErvaLua", 12 }, { "Item_LotusCarmesim", 15 }, { "Item_LingzhiPurpura", 12 },
    };
    private const int PrecoPadrao = 4;   // colheita, sementes e o que mais aparecer

    public static int Preco(ItemData item)
    {
        if (item == null || item is ItemFerramenta || item is ItemTomo) return 0;
        if (Precos.TryGetValue(item.name, out int p)) return p;
        // Colheita mutante (reino 2): vale 4x a comum.
        ItemData comum = Mutantes.ComumDe(item);
        if (comum != null) return Preco(comum) * Mutantes.MultiplicadorPreco;
        return PrecoPadrao;
    }

    // Preço de compra das sementes (Wang Fu cobra; a venda delas segue a tabela acima).
    // Básica: metade do preço da colheita. Faixa k da mina: baixa 20·2^(k-1), média x2,5.
    private static int PrecoBasica(CropData planta) => Mathf.Max(2, Preco(planta.HarvestedItem) / 2);
    private static int PrecoFaixa(int faixa, bool media)
    {
        int baixa = 20 * (1 << Mathf.Clamp(faixa - 1, 0, 8));
        return media ? Mathf.RoundToInt(baixa * 2.5f) : baixa;
    }

    private class Oferta
    {
        public ItemData Item;
        public int Preco;
        public int AndarExigido;   // 0 = sempre à venda
    }

    private static List<Oferta> Ofertas()
    {
        var ofertas = new List<Oferta>();
        foreach (string nome in PlantasBasicas)
        {
            CropData planta = RegistroItens.Planta(nome);
            if (planta != null && planta.SeedItem != null)
                ofertas.Add(new Oferta { Item = planta.SeedItem, Preco = PrecoBasica(planta) });
        }

        TabelaRompimento tabela = TabelaRompimento.Carregar();
        if (tabela != null && tabela.conjuntos != null)
        {
            foreach (TabelaRompimento.Conjunto c in tabela.conjuntos)
            {
                if (c == null || c.sementes == null) continue;
                int faixa = c.reinoDestino - 1;
                for (int cat = 0; cat <= (int)CategoriaMaterial.Medio && cat < c.sementes.Length; cat++)
                {
                    if (c.sementes[cat] == null) continue;
                    // O 1º rompimento usa plantas básicas (ginseng, lingzhi): não repetir.
                    if (ofertas.Exists(o => o.Item == c.sementes[cat])) continue;
                    ofertas.Add(new Oferta { Item = c.sementes[cat], Preco = PrecoFaixa(faixa, cat == (int)CategoriaMaterial.Medio), AndarExigido = c.PrimeiroAndar });
                }
            }
        }
        return ofertas;
    }

    private InventoryManager inventario;
    private RectTransform lista;
    private TextMeshProUGUI textoPedras;
    private TextMeshProUGUI textoPagina;
    private BotaoDialogo botaoAnterior, botaoProxima, abaVender, abaComprar;
    private float escalaDeTempoAnterior;
    private bool comprando;
    private int pagina;

    public static void Abrir(string lojista)
    {
        if (aberta != null) return;
        if (Tutorial.Antes("loja", () => Abrir(lojista))) return;   // 1ª vez: explica a loja antes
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

    private void TrocarAba(bool comprar)
    {
        comprando = comprar;
        pagina = 0;
        Atualizar();
    }

    private void Vender(ItemData item, int quantidade)
    {
        if (inventario == null) return;
        int vendidos = inventario.Remover(item, quantidade);
        if (vendidos > 0) Dinheiro.Adicionar(vendidos * Preco(item));
        Atualizar();
    }

    // Compra uma por uma: para quando faltar dinheiro ou espaço na mochila.
    private void Comprar(Oferta oferta, int quantidade)
    {
        if (inventario == null) return;
        int compradas = 0;
        for (int i = 0; i < quantidade; i++)
        {
            if (!Dinheiro.Gastar(oferta.Preco))
            {
                if (compradas == 0) AvisoTela.Mostrar("Pedras insuficientes", $"{oferta.Item.itemName} custa {oferta.Preco}.", TemaUI.VermelhoAviso, 1.6f);
                break;
            }
            if (!inventario.AddItem(oferta.Item, 1))
            {
                Dinheiro.Adicionar(oferta.Preco);
                AvisoTela.Mostrar("Mochila cheia", "Abra espaço antes de comprar mais.", TemaUI.VermelhoAviso, 1.6f);
                break;
            }
            compradas++;
        }
        Atualizar();
    }

    // Refaz as linhas da aba aberta.
    private void Atualizar()
    {
        textoPedras.text = $"Suas Pedras Espirituais: <color=#78D2A0>{Dinheiro.Pedras}</color>";
        foreach (Transform filho in lista) Destroy(filho.gameObject);
        // A aba aberta fica entre setinhas (o destaque do botão é do mouse).
        abaVender.Rotulo = comprando ? "Vender" : "> Vender <";
        abaComprar.Rotulo = comprando ? "> Comprar <" : "Comprar";

        int total = comprando ? MontarCompra() : MontarVenda();
        int paginas = Mathf.Max(1, Mathf.CeilToInt(total / (float)LinhasPorPagina));
        textoPagina.text = paginas > 1 ? $"Página {pagina + 1} de {paginas}" : "";
        botaoAnterior.gameObject.SetActive(pagina > 0);
        botaoProxima.gameObject.SetActive(pagina < paginas - 1);
    }

    private int InicioDaPagina(int total)
    {
        int paginas = Mathf.Max(1, Mathf.CeilToInt(total / (float)LinhasPorPagina));
        pagina = Mathf.Clamp(pagina, 0, paginas - 1);
        return pagina * LinhasPorPagina;
    }

    private int MontarVenda()
    {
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
            return 0;
        }

        int inicio = InicioDaPagina(itens.Count);
        for (int i = 0; i < LinhasPorPagina && inicio + i < itens.Count; i++)
        {
            ItemData item = itens[inicio + i];
            int qtd = inventario.Contar(item);
            Image faixa = Linha(item, i, $"{item.itemName}  <color=#BEAA8C>x{qtd}</color>", $"{Preco(item)} cada", TemaUI.Jade);

            BotaoDialogo um = TemaUI.CriarBotao("Vender 1", faixa.transform, new Vector2(150f, 50f), new Vector2(185f, 0f));
            um.Rotulo = "Vender 1";
            um.GetComponent<Button>().onClick.AddListener(() => Vender(item, 1));

            BotaoDialogo tudo = TemaUI.CriarBotao("Vender tudo", faixa.transform, new Vector2(170f, 50f), new Vector2(350f, 0f));
            tudo.Rotulo = "Vender tudo";
            tudo.GetComponent<Button>().onClick.AddListener(() => Vender(item, qtd));
        }
        return itens.Count;
    }

    private int MontarCompra()
    {
        List<Oferta> ofertas = Ofertas();
        int maisFundo = PersistenciaMasmorra.Dados.andarMaisFundo;
        int inicio = InicioDaPagina(ofertas.Count);
        for (int i = 0; i < LinhasPorPagina && inicio + i < ofertas.Count; i++)
        {
            Oferta oferta = ofertas[inicio + i];
            bool liberada = maisFundo >= oferta.AndarExigido;
            int tem = inventario != null ? inventario.Contar(oferta.Item) : 0;
            string nome = tem > 0 ? $"{oferta.Item.itemName}  <color=#BEAA8C>x{tem}</color>" : oferta.Item.itemName;
            Image faixa = Linha(oferta.Item, i, nome, $"{oferta.Preco} cada", liberada ? TemaUI.Ouro : TemaUI.CremeApagado);

            if (!liberada)
            {
                faixa.transform.Find("Icone").GetComponent<Image>().color = new Color(0.35f, 0.35f, 0.35f, 1f);
                TextMeshProUGUI aviso = TemaUI.CriarTexto("Trancada", faixa.transform, 20, TemaUI.CremeApagado, new Vector2(320f, 50f), new Vector2(265f, 0f));
                aviso.text = $"Chegue ao andar {oferta.AndarExigido} da mina";
                continue;
            }

            BotaoDialogo um = TemaUI.CriarBotao("Comprar 1", faixa.transform, new Vector2(150f, 50f), new Vector2(185f, 0f));
            um.Rotulo = "Comprar 1";
            um.GetComponent<Button>().onClick.AddListener(() => Comprar(oferta, 1));

            BotaoDialogo cinco = TemaUI.CriarBotao("Comprar 5", faixa.transform, new Vector2(170f, 50f), new Vector2(350f, 0f));
            cinco.Rotulo = "Comprar 5";
            cinco.GetComponent<Button>().onClick.AddListener(() => Comprar(oferta, 5));
        }
        return ofertas.Count;
    }

    // Faixa escura com ícone, nome e preço; os botões vão por cima dela.
    private Image Linha(ItemData item, int i, string nomeTexto, string precoTexto, Color corPreco)
    {
        float y = 178f - i * 68f;
        Image faixa = TemaUI.CriarImagem("Linha " + item.itemName, lista, ArteCultivo.Branco, new Color(0.05f, 0.02f, 0.02f, 0.45f), new Vector2(860f, 62f), false);
        ((RectTransform)faixa.transform).anchoredPosition = new Vector2(0f, y);

        Image icone = TemaUI.CriarImagem("Icone", faixa.transform, item.icon, Color.white, new Vector2(48f, 48f), false);
        icone.preserveAspect = true;
        ((RectTransform)icone.transform).anchoredPosition = new Vector2(-400f, 0f);

        TextMeshProUGUI nome = TemaUI.CriarTexto("Nome", faixa.transform, 24, TemaUI.Creme, new Vector2(300f, 50f), new Vector2(-210f, 0f));
        nome.alignment = TextAlignmentOptions.Left;
        nome.text = nomeTexto;
        nome.textWrappingMode = TextWrappingModes.NoWrap;
        nome.overflowMode = TextOverflowModes.Ellipsis;

        TextMeshProUGUI preco = TemaUI.CriarTexto("Preco", faixa.transform, 22, corPreco, new Vector2(120f, 50f), new Vector2(20f, 0f));
        preco.text = precoTexto;
        return faixa;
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

        // Páginas (aparecem quando a lista não cabe).
        loja.textoPagina = TemaUI.CriarTexto("Pagina", janela, 22, TemaUI.CremeApagado, new Vector2(260f, 34f), new Vector2(0f, -238f));
        loja.botaoAnterior = TemaUI.CriarBotao("Anterior", janela, new Vector2(170f, 46f), new Vector2(-270f, -238f));
        loja.botaoAnterior.Rotulo = "Anterior";
        loja.botaoAnterior.GetComponent<Button>().onClick.AddListener(() => { loja.pagina--; loja.Atualizar(); });
        loja.botaoProxima = TemaUI.CriarBotao("Proxima", janela, new Vector2(170f, 46f), new Vector2(270f, -238f));
        loja.botaoProxima.Rotulo = "Próxima";
        loja.botaoProxima.GetComponent<Button>().onClick.AddListener(() => { loja.pagina++; loja.Atualizar(); });

        // Abas e saída, embaixo.
        loja.abaVender = TemaUI.CriarBotao("Vender", janela, new Vector2(200f, 60f), new Vector2(-300f, -320f));
        loja.abaVender.Rotulo = "Vender";
        loja.abaVender.GetComponent<Button>().onClick.AddListener(() => loja.TrocarAba(false));
        loja.abaComprar = TemaUI.CriarBotao("Comprar", janela, new Vector2(200f, 60f), new Vector2(-80f, -320f));
        loja.abaComprar.Rotulo = "Comprar";
        loja.abaComprar.GetComponent<Button>().onClick.AddListener(() => loja.TrocarAba(true));

        BotaoDialogo sair = TemaUI.CriarBotao("Sair", janela, new Vector2(220f, 60f), new Vector2(290f, -320f));
        sair.Rotulo = "Sair";
        sair.GetComponent<Button>().onClick.AddListener(loja.Fechar);
        return loja;
    }
}
