#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// Tudo o que o rompimento de reino do Houtian usa (ver Cultivo/TabelaRompimento):
//  - 4 minérios supremos (um por faixa de 20 andares): Cristal do Coração da
//    Terra, Jade Imperial, Pérola da Lua Gelada e Âmbar do Sol Dourado. Ícone,
//    bloco de rocha, drop e entrada rara na TabelaMinerios (só nos 3 últimos
//    andares da faixa);
//  - 13 plantas novas (Ginseng de Mil Anos e as 4 de cada faixa 21-80), com
//    semente, cova, jovem, madura e colheita; as supremas crescem bem devagar;
//  - 16 receitas de pílula de avanço (4 reinos x 4 categorias) com as 4
//    qualidades de cada pílula, e o pergaminho que ensina cada receita;
//  - o asset Resources/TabelaRompimento.
// Menus: Ferramentas/Cultivo/Previa dos Rompimentos (só desenha as folhas de
// prévia em Prints/, sem criar nada) e Ferramentas/Cultivo/Criar Rompimentos.
// Rodar o Criar Rompimentos de novo depois do Criar Minérios das Faixas (que
// refaz a TabelaMinerios sem os supremos).
public static partial class ArteInimigos
{
    private const string PastaArteRomp = "Assets/Tiles/Art/Rompimento";
    private const string PastaPilulasAvanco = "Assets/Items/Pilulas/Avanco";
    private const string PastaPergaminhos = "Assets/Items/Pergaminhos";
    private const string PastaReceitasRomp = "Assets/Resources/Receitas";
    private const string CaminhoTabelaRomp = "Assets/Resources/TabelaRompimento.asset";
    private const string PastaPrints = "Prints";
    private const float DescidaPlanta = 13f;   // igual ao ArteSementes: a planta desce até a terra

    // Paletas de 5 tons, do escuro ao claro.
    private static readonly Color32[] PFolha = { C(26, 58, 44), C(40, 86, 58), C(62, 118, 72), C(98, 154, 88), C(146, 192, 116) };
    private static readonly Color32[] POuro = { C(132, 88, 22), C(186, 132, 34), C(230, 180, 60), C(248, 214, 110), C(255, 240, 180) };
    private static readonly Color32[] PVermelho = { C(104, 18, 24), C(160, 30, 34), C(212, 52, 46), C(244, 100, 80), C(255, 180, 150) };
    private static readonly Color32[] PTerra = { C(58, 38, 26), C(84, 56, 38), C(112, 78, 52), C(140, 102, 70), C(170, 130, 94) };
    private static readonly Color32[] PRaiz = { C(112, 74, 40), C(156, 110, 66), C(196, 150, 98), C(226, 190, 140), C(246, 224, 184) };
    private static readonly Color32[] PMadeira = { C(44, 24, 22), C(74, 42, 34), C(104, 64, 48), C(134, 90, 66), C(164, 120, 90) };
    private static readonly Color32[] PSeda = { C(70, 90, 84), C(120, 146, 136), C(176, 200, 188), C(220, 236, 226), C(250, 255, 250) };
    private static readonly Color32[] PJade = { C(30, 88, 74), C(48, 128, 104), C(80, 170, 136), C(130, 210, 170), C(196, 240, 210) };
    private static readonly Color32[] PJadeBranco = { C(60, 120, 100), C(100, 170, 140), C(150, 214, 184), C(200, 240, 220), C(240, 255, 248) };
    private static readonly Color32[] PTigre = { C(120, 52, 12), C(184, 90, 24), C(232, 140, 40), C(250, 190, 90), C(255, 232, 170) };
    private static readonly Color32[] PDragao = { C(60, 14, 30), C(100, 24, 44), C(150, 40, 56), C(200, 70, 70), C(240, 130, 110) };
    private static readonly Color32[] PPedra = { C(56, 54, 58), C(88, 86, 92), C(124, 122, 128), C(166, 164, 168), C(210, 208, 212) };
    private static readonly Color32[] PMarfim = { C(120, 110, 90), C(170, 160, 136), C(214, 206, 184), C(240, 234, 216), C(255, 252, 240) };
    private static readonly Color32[] POsso = { C(110, 80, 40), C(170, 130, 70), C(220, 190, 120), C(245, 226, 170), C(255, 248, 220) };
    private static readonly Color32[] PRio = { C(24, 60, 100), C(40, 96, 150), C(70, 140, 200), C(120, 186, 236), C(196, 228, 255) };
    private static readonly Color32[] PVeias = { C(40, 30, 90), C(70, 56, 150), C(110, 96, 210), C(160, 150, 240), C(220, 214, 255) };
    private static readonly Color32[] PCeleste = { C(30, 80, 110), C(50, 130, 170), C(90, 180, 220), C(150, 220, 245), C(220, 248, 255) };
    private static readonly Color32[] PNeve = { C(100, 120, 150), C(150, 170, 200), C(200, 214, 236), C(232, 240, 252), C(255, 255, 255) };
    // Conjunto 5 (faixa 81-100, guardado para o Xiantian).
    private static readonly Color32[] PPessego = { C(150, 50, 70), C(210, 90, 100), C(244, 140, 140), C(255, 190, 176), C(255, 230, 214) };
    private static readonly Color32[] PAmeixa = { C(50, 24, 80), C(84, 44, 130), C(124, 76, 180), C(170, 130, 224), C(220, 200, 250) };
    private static readonly Color32[] POrigem = { C(120, 110, 150), C(176, 170, 210), C(220, 216, 245), C(244, 240, 255), C(255, 255, 255) };
    private static readonly Color32[] PDao = { C(40, 40, 60), C(90, 80, 120), C(200, 170, 90), C(244, 220, 140), C(255, 250, 220) };

    // Cor de cada categoria (fita do pergaminho, marca da pílula): baixo, médio, alto, supremo.
    private static readonly Color32[][] PCategoria =
    {
        new[] { C(110, 100, 86), C(170, 160, 140), C(220, 210, 190) },
        new[] { C(40, 120, 90), C(90, 190, 150), C(170, 236, 206) },
        new[] { C(40, 70, 160), C(90, 140, 236), C(180, 210, 255) },
        new[] { C(150, 96, 20), C(240, 184, 60), C(255, 236, 160) },
    };

    private static readonly string[] SufixoCategoria = { "Baixo", "Medio", "Alto", "Supremo" };
    private static readonly string[] NomeCategoriaR = { "baixa", "média", "alta", "suprema" };
    private static readonly string[] QualidadesR = { "Inferior", "Comum", "Superior", "Perfeita" };
    private static readonly float[] ToxinaCategoria = { 8f, 6f, 4f, 2f };
    private static readonly float[] ToxinaQualidade = { 1.5f, 1f, 0.7f, 0.4f };

    // ------------------------------------------------------------------
    // O que existe: minérios supremos, plantas, pílulas
    // ------------------------------------------------------------------

    private class Supremo
    {
        public string Arquivo, Id, Nome;
        public System.Func<Tela> Rocha, Icone;
        public Color Luz;
    }

    private static readonly Supremo[] Supremos =
    {
        new Supremo { Arquivo = "Coracao_Terra", Id = "coracao_terra", Nome = "Cristal do Coração da Terra", Rocha = () => RochaSuprema(0), Icone = IconeCoracaoTerra, Luz = new Color(1f, 0.5f, 0.35f) },
        new Supremo { Arquivo = "Jade_Imperial", Id = "jade_imperial", Nome = "Jade Imperial", Rocha = () => RochaSuprema(1), Icone = IconeJadeImperial, Luz = new Color(0.4f, 1f, 0.6f) },
        new Supremo { Arquivo = "Perola_Lua", Id = "perola_lua", Nome = "Pérola da Lua Gelada", Rocha = () => RochaSuprema(2), Icone = IconePerolaLua, Luz = new Color(0.75f, 0.9f, 1f) },
        new Supremo { Arquivo = "Ambar_Sol", Id = "ambar_sol", Nome = "Âmbar do Sol Dourado", Rocha = () => RochaSuprema(3), Icone = IconeAmbarSol, Luz = new Color(1f, 0.8f, 0.35f) },
        new Supremo { Arquivo = "Nucleo_Trovao", Id = "nucleo_trovao", Nome = "Núcleo do Trovão Celeste", Rocha = () => RochaSuprema(4), Icone = IconeNucleoTrovao, Luz = new Color(0.55f, 0.75f, 1f) },
    };

    private enum Forma { Raiz, Vinha, Bambu, Flor, Cogumelo, Junco, Lotus }

    private class PlantaRomp
    {
        public string Pasta, Nome, NomeSemente;
        public Forma Forma;
        public Color32[] Folhas, Corpo, Destaque;
        public int Categoria, Petalas = 5;
        public bool Manchas;
        public string Item => $"Item_{Pasta}";
        public string Semente => $"seed_{Pasta.ToLowerInvariant()}";
        public bool Suprema => Categoria == 3;
    }

    private static readonly PlantaRomp[] PlantasRomp =
    {
        // Faixa 1 (rompimento para a Condensação de Sangue): só a suprema é nova.
        new PlantaRomp { Pasta = "GinsengMilAnos", Nome = "Ginseng de Mil Anos", NomeSemente = "Semente de Ginseng de Mil Anos", Forma = Forma.Raiz, Folhas = PFolha, Corpo = POuro, Destaque = PVermelho, Categoria = 3 },
        // Faixa 2 (Transformação de Tendões).
        new PlantaRomp { Pasta = "CipoSeda", Nome = "Cipó Corda-de-Seda", NomeSemente = "Semente de Cipó Corda-de-Seda", Forma = Forma.Vinha, Folhas = PJadeBranco, Corpo = PSeda, Destaque = PSeda, Categoria = 0 },
        new PlantaRomp { Pasta = "BambuTendao", Nome = "Bambu Tendão-de-Dragão", NomeSemente = "Broto de Bambu Tendão-de-Dragão", Forma = Forma.Bambu, Folhas = PFolha, Corpo = PJade, Destaque = POuro, Categoria = 1 },
        new PlantaRomp { Pasta = "OrquideaTigre", Nome = "Orquídea Garra-de-Tigre", NomeSemente = "Semente de Orquídea Garra-de-Tigre", Forma = Forma.Flor, Folhas = PFolha, Corpo = PFolha, Destaque = PTigre, Categoria = 2, Petalas = 5, Manchas = true },
        new PlantaRomp { Pasta = "VideiraDragao", Nome = "Videira do Dragão Ancestral", NomeSemente = "Semente da Videira do Dragão Ancestral", Forma = Forma.Vinha, Folhas = PDragao, Corpo = PDragao, Destaque = POuro, Categoria = 3 },
        // Faixa 3 (Forjamento de Ossos).
        new PlantaRomp { Pasta = "CogumeloPedra", Nome = "Cogumelo Osso-de-Pedra", NomeSemente = "Esporos de Cogumelo Osso-de-Pedra", Forma = Forma.Cogumelo, Folhas = PFolha, Corpo = PMarfim, Destaque = PPedra, Categoria = 0 },
        new PlantaRomp { Pasta = "RaizMarfim", Nome = "Raiz de Marfim Branco", NomeSemente = "Semente de Raiz de Marfim Branco", Forma = Forma.Raiz, Folhas = PFolha, Corpo = PMarfim, Destaque = PMarfim, Categoria = 1 },
        new PlantaRomp { Pasta = "FlorMedula", Nome = "Flor Medula-de-Jade", NomeSemente = "Semente da Flor Medula-de-Jade", Forma = Forma.Flor, Folhas = PFolha, Corpo = PFolha, Destaque = PJadeBranco, Categoria = 2, Petalas = 6 },
        new PlantaRomp { Pasta = "FlorOssoDragao", Nome = "Flor Osso-de-Dragão", NomeSemente = "Semente da Flor Osso-de-Dragão", Forma = Forma.Flor, Folhas = PFolha, Corpo = PFolha, Destaque = POsso, Categoria = 3, Petalas = 8 },
        // Faixa 4 (Abertura de Meridianos).
        new PlantaRomp { Pasta = "JuncoRio", Nome = "Junco Rio-Corrente", NomeSemente = "Semente de Junco Rio-Corrente", Forma = Forma.Junco, Folhas = PJade, Corpo = PJade, Destaque = PRaiz, Categoria = 0 },
        new PlantaRomp { Pasta = "LirioNoveVeias", Nome = "Lírio das Nove Veias", NomeSemente = "Bulbo do Lírio das Nove Veias", Forma = Forma.Flor, Folhas = PFolha, Corpo = PFolha, Destaque = PVeias, Categoria = 1, Petalas = 6, Manchas = true },
        new PlantaRomp { Pasta = "LotusFluxo", Nome = "Lótus do Fluxo Celeste", NomeSemente = "Semente de Lótus do Fluxo Celeste", Forma = Forma.Lotus, Folhas = PFolha, Corpo = PFolha, Destaque = PCeleste, Categoria = 2 },
        new PlantaRomp { Pasta = "LotusNeve", Nome = "Lótus da Neve Celeste", NomeSemente = "Semente de Lótus da Neve Celeste", Forma = Forma.Lotus, Folhas = PFolha, Corpo = PFolha, Destaque = PNeve, Categoria = 3 },
        // Faixa 5 (andares 81-100): o conjunto do Xiantian. Por enquanto só se
        // coleta e planta; o rompimento para o Xiantian vem depois.
        new PlantaRomp { Pasta = "PessegoLongevidade", Nome = "Pêssego da Longevidade", NomeSemente = "Caroço do Pêssego da Longevidade", Forma = Forma.Vinha, Folhas = PFolha, Corpo = PMadeira, Destaque = PPessego, Categoria = 0 },
        new PlantaRomp { Pasta = "AmeixaCeu", Nome = "Ameixa do Céu Anterior", NomeSemente = "Caroço da Ameixa do Céu Anterior", Forma = Forma.Vinha, Folhas = PJade, Corpo = PMadeira, Destaque = PAmeixa, Categoria = 1 },
        new PlantaRomp { Pasta = "FlorOrigem", Nome = "Flor da Origem Primordial", NomeSemente = "Semente da Flor da Origem Primordial", Forma = Forma.Flor, Folhas = PFolha, Corpo = PFolha, Destaque = POrigem, Categoria = 2, Petalas = 7 },
        new PlantaRomp { Pasta = "FrutoDao", Nome = "Fruto do Dao Primordial", NomeSemente = "Semente do Fruto do Dao Primordial", Forma = Forma.Lotus, Folhas = PJadeBranco, Corpo = PFolha, Destaque = PDao, Categoria = 3 },
    };

    // Dias regados até jovem / até madura e colheita mínima / máxima, por categoria.
    private static readonly int[] DiasJovemCat = { 1, 2, 2, 4 };
    private static readonly int[] DiasTotalCat = { 3, 4, 5, 8 };
    private static readonly int[] ColheitaMinCat = { 2, 1, 1, 1 };
    private static readonly int[] ColheitaMaxCat = { 4, 3, 2, 1 };

    // Por reino de destino (2..5): itens da faixa (nomes dos assets), pílulas e paleta.
    private class ReinoRomp
    {
        public int Reino;
        public string[] Minerios;     // Assets/Items/Masmorra/<nome>.asset
        public string[] Plantas;      // caminho do ItemData da colheita
        public string[] Sementes;     // caminho do ItemData da semente
        public string[] Pilulas;      // nome de cada categoria ("Pílula do Sangue Desperto")
        public string[] Arquivos;     // parte do nome do arquivo
        public Color32[] Cor;
    }

    private static string Crop(string pasta, string arquivo) => $"Assets/Crops/{pasta}/{arquivo}.asset";
    private static string CropNova(int i) => Crop(PlantasRomp[i].Pasta, PlantasRomp[i].Item);
    private static string SementeNova(int i) => Crop(PlantasRomp[i].Pasta, PlantasRomp[i].Semente);

    private static ReinoRomp[] Reinos() => new[]
    {
        new ReinoRomp { Reino = 2, Cor = PVermelho,
            Minerios = new[] { "Carvao", "Cobre_Azul", "Gema_Baixo", "Coracao_Terra" },
            Plantas = new[] { Crop("Ginseng", "Item_Ginseng"), Crop("LingzhiPurpura", "Item_LingzhiPurpura"), Crop("LotusCarmesim", "Item_LotusCarmesim"), CropNova(0) },
            Sementes = new[] { Crop("Ginseng", "seed_ginseng"), Crop("LingzhiPurpura", "seed_lingzhi_purpura"), Crop("LotusCarmesim", "seed_lotus_carmesim"), SementeNova(0) },
            Pilulas = new[] { "Pílula do Sangue Desperto", "Pílula do Sangue Fervente", "Pílula do Sangue Carmesim", "Pílula do Sangue de Mil Anos" },
            Arquivos = new[] { "SangueDesperto", "SangueFervente", "SangueCarmesim", "SangueMilAnos" } },
        new ReinoRomp { Reino = 3, Cor = PTigre,
            Minerios = new[] { "Ferro_Estelar", "Seixo_Jade", "Gema_Medio", "Jade_Imperial" },
            Plantas = new[] { CropNova(1), CropNova(2), CropNova(3), CropNova(4) },
            Sementes = new[] { SementeNova(1), SementeNova(2), SementeNova(3), SementeNova(4) },
            Pilulas = new[] { "Pílula do Tendão de Seda", "Pílula do Tendão de Dragão", "Pílula da Garra do Tigre", "Pílula do Dragão Ancestral" },
            Arquivos = new[] { "TendaoSeda", "TendaoDragao", "GarraTigre", "DragaoAncestral" } },
        new ReinoRomp { Reino = 4, Cor = PMarfim,
            Minerios = new[] { "Prata_Lunar", "Rubi_Jade", "Gema_Alto", "Perola_Lua" },
            Plantas = new[] { CropNova(5), CropNova(6), CropNova(7), CropNova(8) },
            Sementes = new[] { SementeNova(5), SementeNova(6), SementeNova(7), SementeNova(8) },
            Pilulas = new[] { "Pílula do Osso de Pedra", "Pílula do Osso de Marfim", "Pílula da Medula de Jade", "Pílula do Osso de Dragão" },
            Arquivos = new[] { "OssoPedra", "OssoMarfim", "MedulaJade", "OssoDragao" } },
        new ReinoRomp { Reino = 5, Cor = PCeleste,
            Minerios = new[] { "Ouro_Espiritual", "Bloco_Jade", "Gema_Superior", "Ambar_Sol" },
            Plantas = new[] { CropNova(9), CropNova(10), CropNova(11), CropNova(12) },
            Sementes = new[] { SementeNova(9), SementeNova(10), SementeNova(11), SementeNova(12) },
            Pilulas = new[] { "Pílula do Rio Corrente", "Pílula das Nove Veias", "Pílula do Fluxo Celeste", "Pílula da Neve Celeste" },
            Arquivos = new[] { "RioCorrente", "NoveVeias", "FluxoCeleste", "NeveCeleste" } },
        // Reino 6 = Xiantian (andares 81-100). As pílulas ficam guardadas: o
        // rompimento para o Xiantian (com a tribulação) ainda não existe.
        new ReinoRomp { Reino = 6, Cor = PVeias,
            Minerios = new[] { "Meteorito_Celeste", "Cristal_Roxo", "Gema_Celestial", "Nucleo_Trovao" },
            Plantas = new[] { CropNova(13), CropNova(14), CropNova(15), CropNova(16) },
            Sementes = new[] { SementeNova(13), SementeNova(14), SementeNova(15), SementeNova(16) },
            Pilulas = new[] { "Pílula da Longevidade", "Pílula do Céu Anterior", "Pílula da Origem Primordial", "Pílula do Dao Primordial" },
            Arquivos = new[] { "Longevidade", "CeuAnterior", "OrigemPrimordial", "DaoPrimordial" } },
    };

    private static string NomeReinoRomp(int reino) =>
        reino < Cultivo.NomesReinos.Length ? Cultivo.NomesReinos[reino] : "Xiantian";

    // ------------------------------------------------------------------
    // Menus
    // ------------------------------------------------------------------

    [MenuItem("Ferramentas/Cultivo/Previa dos Rompimentos")]
    public static void PreviaRompimentos()
    {
        SalvarPreviasRompimento();
        Debug.Log($"[Rompimento] Prévias salvas em {PastaPrints}/previa_rompimento_*.png (nada foi criado no projeto).");
    }

    [MenuItem("Ferramentas/Cultivo/Criar Rompimentos")]
    public static void CriarRompimentos()
    {
        Pasta("Assets/Tiles/Art", "Rompimento");
        Pasta(PastaArteRomp, "Plantas");
        Pasta(PastaArteRomp, "Icones");
        Pasta("Assets/Tiles/Art/Mina Xianxia/Minerios", "Faixas");
        Pasta("Assets/Items", "Masmorra");
        Pasta("Assets/Items", "Pilulas");
        Pasta("Assets/Items/Pilulas", "Avanco");
        Pasta("Assets/Items", "Pergaminhos");
        Pasta("Assets/Resources", "Drops");
        Pasta("Assets/Resources", "Receitas");

        CriarSupremos();
        AssetDatabase.SaveAssets();
        CriarPlantasRomp();
        AssetDatabase.SaveAssets();

        var tabela = Garantir<TabelaRompimento>(CaminhoTabelaRomp);
        var conjuntos = new List<TabelaRompimento.Conjunto>();
        foreach (ReinoRomp r in Reinos()) conjuntos.Add(CriarConjunto(r));
        tabela.conjuntos = conjuntos.ToArray();
        EditorUtility.SetDirty(tabela);

        AssetDatabase.SaveAssets();
        ConstruirRegistroItens.Construir();
        SalvarPreviasRompimento();
        Debug.Log($"[Rompimento] {Supremos.Length} minérios supremos, {PlantasRomp.Length} plantas espirituais, {Reinos().Length * 4} receitas ({Reinos().Length * 16} pílulas) e pergaminhos criados. Tabela em Resources/TabelaRompimento.");
    }

    // ------------------------------------------------------------------
    // Criação dos assets
    // ------------------------------------------------------------------

    private static T Garantir<T>(string caminho) where T : ScriptableObject
    {
        T asset = AssetDatabase.LoadAssetAtPath<T>(caminho);
        if (asset != null) return asset;
        asset = ScriptableObject.CreateInstance<T>();
        AssetDatabase.CreateAsset(asset, caminho);
        return asset;
    }

    private static void CriarSupremos()
    {
        var tabela = AssetDatabase.LoadAssetAtPath<TabelaMinerios>("Assets/Resources/TabelaMinerios.asset");
        for (int i = 0; i < Supremos.Length; i++)
        {
            Supremo s = Supremos[i];
            Sprite rocha = SalvarEm(PastaRochas, $"Minerio_{s.Arquivo}", s.Rocha(), 0.5f, 0f);
            Sprite icone = SalvarEm(PastaIconesMina, s.Arquivo, s.Icone(), 0.5f, 0.5f);
            GameObject drop = DropMina(s.Arquivo, s.Id, s.Nome, icone);

            // Rocha rara só nos 3 últimos andares da faixa (18-20, 38-40...).
            if (tabela == null || tabela.faixas == null || i >= tabela.faixas.Length) continue;
            TabelaMinerios.Faixa faixa = tabela.faixas[i];
            var lista = new List<TabelaMinerios.Minerio>(faixa.minerios ?? new TabelaMinerios.Minerio[0]);
            lista.RemoveAll(m => m != null && m.nome == s.Arquivo);
            lista.Add(new TabelaMinerios.Minerio
            {
                nome = s.Arquivo, sprites = new[] { rocha }, drop = drop, peso = 4,
                brilha = true, luz = s.Luz, aPartirDoAndar = faixa.ateAndar - 2,
            });
            faixa.minerios = lista.ToArray();
        }
        if (tabela != null) EditorUtility.SetDirty(tabela);
        else Debug.LogWarning("[Rompimento] TabelaMinerios não encontrada: rode Ferramentas/Masmorra/Criar Minérios das Faixas e depois este menu de novo.");
    }

    private static ItemData ItemComum(string caminho, string id, string nome, Sprite icone)
    {
        ItemData item = Garantir<ItemData>(caminho);
        item.id = id;
        item.itemName = nome;
        item.icon = icone;
        item.isStackable = true;
        item.maxStack = 99;
        EditorUtility.SetDirty(item);
        return item;
    }

    private static void CriarPlantasRomp()
    {
        string pastaPlantas = $"{PastaArteRomp}/Plantas";
        string pastaIcones = $"{PastaArteRomp}/Icones";
        foreach (PlantaRomp p in PlantasRomp)
        {
            Pasta("Assets/Crops", p.Pasta);
            Tela cova = CovaR(p), jovem = JovemR(p), madura = MaduraR(p);
            Sprite sCova = SalvarEm(pastaPlantas, $"{p.Pasta}_Cova", cova, 0.5f, DescidaPlanta / cova.A);
            Sprite sJovem = SalvarEm(pastaPlantas, $"{p.Pasta}_Jovem", jovem, 0.5f, DescidaPlanta / jovem.A);
            Sprite sMadura = SalvarEm(pastaPlantas, $"{p.Pasta}_Madura", madura, 0.5f, DescidaPlanta / madura.A);
            Sprite iconeSemente = SalvarEm(pastaIcones, $"{p.Pasta}_Icone_Semente", SacoR(p), 0.5f, 0.5f);
            Sprite iconeColheita = SalvarEm(pastaIcones, $"{p.Pasta}_Icone_Colheita", ColheitaR(p), 0.5f, 0.5f);

            ItemData semente = ItemComum(Crop(p.Pasta, p.Semente), p.Semente, p.NomeSemente, iconeSemente);
            ItemData colheita = ItemComum(Crop(p.Pasta, p.Item), p.Item.ToLowerInvariant(), p.Nome, iconeColheita);

            CropData cultura = Garantir<CropData>(Crop(p.Pasta, $"Crop_{p.Pasta}"));
            var so = new SerializedObject(cultura);
            so.FindProperty("cropName").stringValue = p.Nome;
            so.FindProperty("seedItem").objectReferenceValue = semente;
            so.FindProperty("harvestedItem").objectReferenceValue = colheita;
            so.FindProperty("seedSprite").objectReferenceValue = sCova;
            so.FindProperty("youngSprite").objectReferenceValue = sJovem;
            so.FindProperty("matureSprite").objectReferenceValue = sMadura;
            so.FindProperty("wateredDaysToYoung").intValue = DiasJovemCat[p.Categoria];
            so.FindProperty("wateredDaysToMature").intValue = DiasTotalCat[p.Categoria];
            so.FindProperty("minimumHarvestAmount").intValue = ColheitaMinCat[p.Categoria];
            so.FindProperty("maximumHarvestAmount").intValue = ColheitaMaxCat[p.Categoria];
            so.FindProperty("espiritual").boolValue = true;   // só crescem com água de Qi (reino 1)
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private static TabelaRompimento.Conjunto CriarConjunto(ReinoRomp r)
    {
        var c = new TabelaRompimento.Conjunto { reinoDestino = r.Reino };
        string reino = NomeReinoRomp(r.Reino);
        string pastaIcones = $"{PastaArteRomp}/Icones";

        for (int cat = 0; cat < 4; cat++)
        {
            ItemData minerio = AssetDatabase.LoadAssetAtPath<ItemData>($"{PastaItensMina}/{r.Minerios[cat]}.asset");
            ItemData planta = AssetDatabase.LoadAssetAtPath<ItemData>(r.Plantas[cat]);
            ItemData semente = AssetDatabase.LoadAssetAtPath<ItemData>(r.Sementes[cat]);
            if (minerio == null) Debug.LogWarning($"[Rompimento] Minério não encontrado: {r.Minerios[cat]} (rode Criar Minérios das Faixas).");
            if (planta == null) Debug.LogWarning($"[Rompimento] Planta não encontrada: {r.Plantas[cat]} (rode Criar Sementes e Plantas).");
            c.minerios[cat] = minerio;
            c.plantas[cat] = planta;
            c.sementes[cat] = semente;

            // As 4 qualidades da pílula.
            string arquivoBase = $"Avanco_{r.Reino}_{cat}_{r.Arquivos[cat]}";
            var pilulas = new ItemPilula[QualidadesR.Length];
            for (int q = 0; q < QualidadesR.Length; q++)
            {
                string arquivo = $"Pilula_{r.Arquivos[cat]}_{QualidadesR[q]}";
                Sprite icone = SalvarEm(pastaIcones, arquivo, IconePilulaAvanco(r.Cor, cat, q), 0.5f, 0.5f);
                var item = Garantir<ItemPilulaAvanco>($"{PastaPilulasAvanco}/{arquivo}.asset");
                item.id = arquivo.ToLowerInvariant();
                item.itemName = $"{r.Pilulas[cat]} {QualidadesR[q]}";
                item.icon = icone;
                item.isStackable = true;
                item.maxStack = 20;
                item.qualidade = (QualidadePilula)q;
                item.cura = 0;
                item.vigor = 0;
                item.qi = 0;
                item.purifica = 0f;
                item.toxina = ToxinaCategoria[cat] * ToxinaQualidade[q];
                item.reinoDestino = r.Reino;
                item.categoria = (CategoriaMaterial)cat;
                EditorUtility.SetDirty(item);
                pilulas[q] = item;
            }

            // Receita: baixo [p, m, p, m] x10 = 20 de cada; médio x5 = 10;
            // alto [p, m, p, m, p, m] x1 = 3; supremo [m, p] x1 = 1.
            var receita = Garantir<ReceitaPilula>($"{PastaReceitasRomp}/{arquivoBase}.asset");
            receita.nome = r.Pilulas[cat];
            receita.efeito = $"Rompe para a {reino} (fundação {NomeCategoriaR[cat]})";
            receita.pilulas = pilulas;
            receita.ordem = cat == 3 ? new[] { minerio, planta }
                : cat == 2 ? new[] { planta, minerio, planta, minerio, planta, minerio }
                : new[] { planta, minerio, planta, minerio };
            receita.lote = cat == 0 ? 10 : cat == 1 ? 5 : 1;
            receita.sempreConhecida = false;
            receita.semExplosao = cat == 3;
            receita.reinoDestino = r.Reino;
            receita.categoria = (CategoriaMaterial)cat;
            EditorUtility.SetDirty(receita);
            c.receitas[cat] = receita;

            // Pergaminho que ensina a receita.
            string arquivoPerg = $"Pergaminho_{r.Arquivos[cat]}";
            Sprite iconePerg = SalvarEm(pastaIcones, arquivoPerg, IconePergaminho(cat), 0.5f, 0.5f);
            var pergaminho = Garantir<ItemPergaminho>($"{PastaPergaminhos}/{arquivoPerg}.asset");
            pergaminho.id = arquivoPerg.ToLowerInvariant();
            pergaminho.itemName = $"Pergaminho: {r.Pilulas[cat]}";
            pergaminho.icon = iconePerg;
            pergaminho.isStackable = true;
            pergaminho.maxStack = 5;
            pergaminho.receita = receita;
            EditorUtility.SetDirty(pergaminho);
            c.pergaminhos[cat] = pergaminho;
        }
        return c;
    }

    // ------------------------------------------------------------------
    // Prévias (Prints/previa_rompimento_*.png)
    // ------------------------------------------------------------------

    private static void SalvarPreviasRompimento()
    {
        var minerios = new List<Tela[]>();
        foreach (Supremo s in Supremos) minerios.Add(new[] { s.Icone(), s.Rocha() });
        FolhaPrevia("previa_rompimento_minerios.png", minerios, 36, 6);

        var plantas = new List<Tela[]>();
        foreach (PlantaRomp p in PlantasRomp) plantas.Add(new[] { SacoR(p), CovaR(p), JovemR(p), MaduraR(p), ColheitaR(p) });
        FolhaPrevia("previa_rompimento_plantas.png", plantas, 34, 5);

        var pilulas = new List<Tela[]>();
        foreach (ReinoRomp r in Reinos())
        {
            for (int cat = 0; cat < 4; cat++)
            {
                pilulas.Add(new[]
                {
                    IconePilulaAvanco(r.Cor, cat, 0), IconePilulaAvanco(r.Cor, cat, 1),
                    IconePilulaAvanco(r.Cor, cat, 2), IconePilulaAvanco(r.Cor, cat, 3), IconePergaminho(cat),
                });
            }
        }
        FolhaPrevia("previa_rompimento_pilulas.png", pilulas, 20, 6);
    }

    // Cada linha é um item; as colunas são os desenhos dele, ampliados.
    private static void FolhaPrevia(string arquivo, List<Tela[]> linhas, int celula, int zoom)
    {
        int colunas = 0;
        foreach (Tela[] l in linhas) colunas = Mathf.Max(colunas, l.Length);
        int largura = celula * colunas * zoom, altura = celula * linhas.Count * zoom;
        var px = new Color32[largura * altura];
        for (int y = 0; y < altura; y++)
        {
            bool par = (y / (celula * zoom)) % 2 == 0;
            for (int x = 0; x < largura; x++) px[y * largura + x] = par ? C(96, 140, 74) : C(88, 130, 68);
        }

        for (int linha = 0; linha < linhas.Count; linha++)
        {
            for (int coluna = 0; coluna < linhas[linha].Length; coluna++)
            {
                Tela t = linhas[linha][coluna];
                int x0 = (coluna * celula + (celula - t.L) / 2) * zoom;
                int y0 = ((linhas.Count - 1 - linha) * celula + Mathf.Max(0, (celula - t.A) / 2)) * zoom;
                for (int x = 0; x < t.L * zoom; x++)
                {
                    for (int y = 0; y < t.A * zoom; y++)
                    {
                        int gx = x0 + x, gy = y0 + y;
                        if (gx < 0 || gy < 0 || gx >= largura || gy >= altura) continue;
                        Color32 c = t.Ler(x / zoom, y / zoom);
                        if (c.a == 0) continue;
                        int i = gy * largura + gx;
                        px[i] = Color32.Lerp(px[i], new Color32(c.r, c.g, c.b, 255), c.a / 255f);
                    }
                }
            }
        }

        Directory.CreateDirectory(PastaPrints);
        var tex = new Texture2D(largura, altura, TextureFormat.RGBA32, false);
        tex.SetPixels32(px);
        tex.Apply();
        File.WriteAllBytes($"{PastaPrints}/{arquivo}", tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }

    // ------------------------------------------------------------------
    // Peças de desenho
    // ------------------------------------------------------------------

    // Contorno de 1 px na cor escura do próprio objeto (o vizinho mais escuro).
    private static void ContornoProprio(Tela t)
    {
        var copia = (Color32[])t.Px.Clone();
        for (int x = 0; x < t.L; x++)
        {
            for (int y = 0; y < t.A; y++)
            {
                if (copia[y * t.L + x].a > 128) continue;
                Color32? escolhido = null;
                int menor = int.MaxValue;
                foreach (var (vx, vy) in new[] { (x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1) })
                {
                    if (vx < 0 || vy < 0 || vx >= t.L || vy >= t.A) continue;
                    Color32 v = copia[vy * t.L + vx];
                    if (v.a <= 128) continue;
                    int brilho = v.r + v.g + v.b;
                    if (brilho < menor) { menor = brilho; escolhido = v; }
                }
                if (escolhido is Color32 c)
                {
                    t.P(x, y, new Color32((byte)(c.r * 0.32f + 6), (byte)(c.g * 0.32f + 6), (byte)(c.b * 0.34f + 10), 255));
                }
            }
        }
    }

    // Folha ou pétala pontuda: sai de (cx, cy) no ângulo dado e afina na ponta.
    private static void Lamina(Tela t, float cx, float cy, float graus, float comprimento, float largura, Color32[] cor, int tom)
    {
        float a = graus * Mathf.Deg2Rad;
        var ao = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
        var lado = new Vector2(-ao.y, ao.x);
        for (float s = 0f; s <= comprimento; s += 0.5f)
        {
            float meia = largura * Mathf.Sin(s / comprimento * Mathf.PI);
            for (float w = -meia; w <= meia; w += 0.5f)
            {
                Vector2 p = new Vector2(cx, cy) + ao * s + lado * w;
                int claro = w * lado.y + s * 0.1f > 0f ? 1 : 0;   // metade de cima/esquerda mais clara
                t.P(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y), cor[Mathf.Min(tom + claro, cor.Length - 1)]);
            }
        }
    }

    private static void CauleR(Tela t, int x0, int y0, int x1, int y1, Color32[] cor)
    {
        t.Linha(x0 + 1, y0, x1 + 1, y1, cor[1]);
        t.Linha(x0, y0, x1, y1, cor[3]);
    }

    private static void PalmaR(Tela t, int cx, int cy, float escala, Color32[] cor)
    {
        foreach (float graus in new[] { 18f, 54f, 90f, 126f, 162f })
            Lamina(t, cx, cy, graus, 6f * escala, 1.8f * escala, cor, graus == 90f ? 3 : 2);
    }

    private static void BagaR(Tela t, int x, int y, Color32[] cor)
    {
        t.P(x, y, cor[1]); t.P(x + 1, y, cor[1]);
        t.P(x, y + 1, cor[3]); t.P(x + 1, y + 1, cor[2]);
    }

    private static void VolumeP(Tela t, float cx, float cy, float rx, float ry, Color32[] cor) =>
        t.Volume(cx, cy, rx, ry, cor[3], cor[2], cor[1]);

    // Brilhos soltos em volta das supremas (depois do contorno).
    private static void Brilhos(Tela t, params (int x, int y)[] pontos)
    {
        foreach (var (x, y) in pontos)
        {
            if (t.Opaco(x, y)) continue;
            t.P(x, y, C(255, 246, 190));
        }
    }

    // Flor de pétalas em roda, com o miolo dourado.
    private static void FlorR(Tela t, float cx, float cy, int petalas, float comprimento, PlantaRomp p)
    {
        for (int i = 0; i < petalas; i++)
        {
            float graus = 90f + i * 360f / petalas;
            Lamina(t, cx, cy, graus, comprimento, comprimento * 0.38f, p.Destaque, graus > 180f && graus < 360f ? 1 : 2);
        }
        if (p.Manchas)
        {
            for (int x = (int)(cx - comprimento); x <= cx + comprimento; x++)
                for (int y = (int)(cy - comprimento); y <= cy + comprimento; y++)
                    if (t.Ler(x, y).Equals(p.Destaque[2]) && (x * 7 + y * 3) % 5 == 0) t.P(x, y, p.Destaque[0]);
        }
        t.Volume(cx + 0.5f, cy + 0.5f, 1.6f, 1.6f, POuro[4], POuro[3], POuro[1]);
    }

    // ------------------------------------------------------------------
    // Plantas: semente (saquinho), cova, jovem, madura e colheita
    // ------------------------------------------------------------------

    private static Tela SacoR(PlantaRomp p)
    {
        var t = new Tela(16, 16);
        Color32[] pano = p.Suprema ? POuro : p.Destaque;
        VolumeP(t, 8f, 6.5f, 6f, 5.5f, pano);
        t.Ret(6, 10, 10, 11, pano[1]);
        for (int x = 5; x <= 11; x++) t.P(x, 13, pano[3]);
        t.Ret(5, 12, 11, 12, p.Suprema ? PVermelho[2] : POuro[2]);
        t.P(11, 12, POuro[0]);
        ContornoProprio(t);
        t.P(7, 14, p.Corpo[3]); t.P(9, 14, p.Corpo[3]); t.P(8, 15, p.Corpo[4]);
        t.P(5, 7, pano[4]); t.P(4, 6, pano[4]);
        if (p.Suprema) Brilhos(t, (1, 13), (14, 9), (2, 3));
        return t;
    }

    private static Tela CovaR(PlantaRomp p)
    {
        var t = new Tela(16, 10);
        VolumeP(t, 8f, 3.5f, 6f, 3f, PTerra);
        t.P(5, 4, PTerra[4]); t.P(11, 3, PTerra[1]); t.P(9, 5, PTerra[3]);
        ContornoProprio(t);
        Color32 semente = p.Suprema ? POuro[3] : p.Corpo[3];
        t.P(7, 4, semente); t.P(8, 4, semente); t.P(8, 5, semente);
        t.P(8, 6, PFolha[3]); t.P(9, 7, PFolha[4]);
        t.Sombra(8f, 1f, 7f, 1.2f);
        return t;
    }

    private static Tela JovemR(PlantaRomp p)
    {
        var t = new Tela(20, 18);
        switch (p.Forma)
        {
            case Forma.Raiz:
                VolumeP(t, 10f, 2.5f, 3f, 2f, p.Corpo);
                CauleR(t, 10, 3, 10, 8, PFolha);
                PalmaR(t, 10, 8, 0.9f, p.Folhas);
                break;
            case Forma.Bambu:
                Colmo(t, 10, 2, 12, p.Corpo, p.Destaque);
                Lamina(t, 10, 13, 40f, 5f, 1.4f, p.Folhas, 2);
                Lamina(t, 10, 12, 150f, 5f, 1.4f, p.Folhas, 2);
                break;
            case Forma.Vinha:
                t.Ret(9, 1, 10, 13, PMadeira[2]);
                t.Ret(9, 1, 9, 13, PMadeira[3]);
                for (int y = 2; y <= 12; y++) t.P(10 + Mathf.RoundToInt(Mathf.Sin(y * 0.7f) * 2.5f), y, p.Corpo[2]);
                Lamina(t, 12, 6, 20f, 4f, 1.5f, p.Folhas, 2);
                Lamina(t, 8, 10, 160f, 4f, 1.5f, p.Folhas, 2);
                break;
            case Forma.Cogumelo:
                Cogumelo(t, 8f, 2, 4, 3.2f, p);
                Cogumelo(t, 13f, 2, 3, 2.4f, p);
                break;
            case Forma.Junco:
                for (int i = 0; i < 4; i++) Haste(t, 5 + i * 3, 1, (i - 1) / 2, 8 + (i % 2) * 4, p.Corpo);
                break;
            default:   // Flor e lótus: folhas abertas e um botão
                CauleR(t, 10, 2, 10, 10, PFolha);
                Lamina(t, 10, 4, 35f, 6f, 1.8f, p.Folhas, 2);
                Lamina(t, 10, 5, 145f, 6f, 1.8f, p.Folhas, 2);
                t.Volume(10.5f, 11.5f, 1.6f, 2.2f, p.Destaque[3], p.Destaque[2], p.Destaque[1]);
                break;
        }
        ContornoProprio(t);
        t.Sombra(10f, 1f, 6f, 1.2f);
        return t;
    }

    private static Tela MaduraR(PlantaRomp p)
    {
        var t = new Tela(28, 30);
        switch (p.Forma)
        {
            case Forma.Raiz:
                VolumeP(t, 14f, 4f, 4.5f, 3.2f, p.Corpo);
                CauleR(t, 14, 6, 14, 21, PFolha);
                CauleR(t, 14, 11, 8, 15, PFolha);
                CauleR(t, 14, 11, 20, 15, PFolha);
                PalmaR(t, 7, 15, 1f, p.Folhas);
                PalmaR(t, 21, 15, 1f, p.Folhas);
                PalmaR(t, 14, 18, 0.85f, p.Folhas);
                foreach (var (x, y) in new[] { (13, 22), (15, 22), (11, 24), (14, 24), (17, 24), (13, 26) }) BagaR(t, x, y, p.Destaque);
                break;

            case Forma.Vinha:
                t.Ret(13, 2, 15, 26, PMadeira[2]);
                t.Ret(13, 2, 13, 26, PMadeira[3]);
                t.Ret(15, 2, 15, 26, PMadeira[1]);
                int grossura = p.Suprema ? 3 : 2;
                for (int y = 3; y <= 26; y++)
                {
                    int x = 14 + Mathf.RoundToInt(Mathf.Sin(y * 0.5f) * 5f);
                    for (int g = 0; g < grossura; g++) t.P(x + g, y, g == 0 ? p.Corpo[3] : p.Corpo[1]);
                }
                for (int y = 5; y <= 25; y += 4)
                {
                    float s = Mathf.Sin(y * 0.5f);
                    int x = 14 + Mathf.RoundToInt(s * 5f);
                    Lamina(t, x, y, s > 0f ? 25f : 155f, 5f, 1.7f, p.Folhas, 2);
                }
                foreach (var (x, y) in new[] { (9, 12), (19, 18), (10, 24), (18, 8) })
                    t.Volume(x + 0.5f, y + 0.5f, 1.5f, 1.5f, p.Destaque[4], p.Destaque[3], p.Destaque[1]);
                break;

            case Forma.Bambu:
                Colmo(t, 9, 2, 20, p.Corpo, p.Destaque);
                Colmo(t, 15, 2, 25, p.Corpo, p.Destaque);
                Colmo(t, 20, 2, 16, p.Corpo, p.Destaque);
                foreach (var (x, y, g) in new[] { (9, 21, 140f), (15, 26, 40f), (15, 25, 150f), (20, 17, 30f), (9, 14, 160f), (20, 11, 20f) })
                    Lamina(t, x, y, g, 7f, 1.6f, p.Folhas, 2);
                break;

            case Forma.Flor:
                foreach (float g in new[] { 30f, 60f, 120f, 150f }) Lamina(t, 14, 3, g, 10f, 2.2f, p.Folhas, 2);
                CauleR(t, 14, 3, 14, 19, PFolha);
                CauleR(t, 14, 10, 20, 15, PFolha);
                FlorR(t, 14f, 21f, p.Petalas, p.Suprema ? 7f : 6f, p);
                t.Volume(20.5f, 16.5f, 1.8f, 2.4f, p.Destaque[3], p.Destaque[2], p.Destaque[1]);
                break;

            case Forma.Cogumelo:
                foreach (var (x, y) in new[] { (6, 3), (22, 3), (13, 2) }) Lamina(t, x, y, 90f, 3f, 1.5f, p.Folhas, 2);
                Cogumelo(t, 8f, 2, 9, 5f, p);
                Cogumelo(t, 19f, 2, 7, 4.2f, p);
                Cogumelo(t, 14f, 2, 14, 6.2f, p);
                break;

            case Forma.Junco:
                VolumeP(t, 14f, 3f, 10f, 2.2f, PRio);
                for (int i = 0; i < 6; i++)
                {
                    int x = 5 + i * 3 + (i > 2 ? 1 : 0);
                    int h = 15 + (i * 5 % 3) * 3 + (i == 2 ? 5 : 0);
                    int curva = i < 2 ? -1 : i > 3 ? 1 : 0;
                    Haste(t, x, 3, curva, h, p.Corpo);
                    if (i % 2 == 0)
                    {
                        int topo = 3 + h - 1;
                        int cx = x + curva;
                        t.Ret(cx, topo - 4, cx + 1, topo, p.Destaque[1]);
                        t.Ret(cx, topo - 4, cx, topo, p.Destaque[3]);
                        t.P(cx, topo + 1, p.Corpo[2]);
                    }
                }
                t.P(9, 3, PRio[4]); t.P(18, 2, PRio[4]);
                break;

            case Forma.Lotus:
                VolumeP(t, 14f, 4f, 11f, 3.4f, p.Folhas);
                for (int x = 19; x <= 25; x++) t.P(x, 4, new Color32(0, 0, 0, 0));   // o corte da folha de lótus
                CauleR(t, 14, 5, 14, 12, PFolha);
                foreach (float g in new[] { 25f, 155f }) Lamina(t, 14, 12, g, 7f, 2.4f, p.Destaque, 1);
                foreach (float g in new[] { 50f, 130f, 70f, 110f, 90f }) Lamina(t, 14, 12, g, g == 90f ? 10f : 9f, 2.8f, p.Destaque, 2);
                t.Volume(14.5f, 14.5f, 1.6f, 1.2f, POuro[4], POuro[3], POuro[1]);
                break;
        }
        ContornoProprio(t);
        t.Sombra(14f, 1f, 11f, 1.6f);
        if (p.Suprema) Brilhos(t, (3, 22), (25, 26), (5, 12), (24, 14), (13, 29));
        return t;
    }

    // Haste fina de junco (2 px: claro à esquerda), inclinando "curva" px no topo.
    private static void Haste(Tela t, int x, int y0, int curva, int altura, Color32[] cor)
    {
        for (int k = 0; k < altura; k++)
        {
            int dx = Mathf.RoundToInt(curva * (k / (float)altura) * (k / (float)altura) * 2f);
            t.P(x + dx, y0 + k, cor[3]);
            if (k < altura - 2) t.P(x + dx + 1, y0 + k, cor[1]);
        }
    }

    // Colmo de bambu: cilindro com luz à esquerda e nós a cada 5 px.
    private static void Colmo(Tela t, int x, int y0, int altura, Color32[] cor, Color32[] no)
    {
        for (int y = y0; y < y0 + altura; y++)
        {
            t.P(x - 1, y, cor[3]);
            t.P(x, y, cor[2]);
            t.P(x + 1, y, cor[1]);
            if ((y - y0) % 5 == 4)
            {
                t.P(x - 1, y, no[3]); t.P(x, y, no[2]); t.P(x + 1, y, no[1]);
            }
        }
    }

    // Cogumelo: pé claro e chapéu em volume, com pintas.
    private static void Cogumelo(Tela t, float cx, int y0, int altura, float raio, PlantaRomp p)
    {
        int x = Mathf.RoundToInt(cx);
        for (int y = y0; y < y0 + altura; y++)
        {
            t.P(x - 1, y, p.Corpo[3]);
            t.P(x, y, p.Corpo[2]);
        }
        VolumeP(t, cx, y0 + altura + raio * 0.3f, raio, raio * 0.6f, p.Destaque);
        t.P(x - 1, y0 + altura + 1, p.Destaque[4]);
        t.P(x + 1, y0 + altura + 2, p.Destaque[4]);
    }

    private static Tela ColheitaR(PlantaRomp p)
    {
        var t = new Tela(16, 16);
        switch (p.Forma)
        {
            case Forma.Raiz:
                VolumeP(t, 8f, 8.5f, 3.8f, 4.2f, p.Corpo);
                t.Linha(6, 5, 4, 1, p.Corpo[1]); t.Linha(10, 5, 12, 1, p.Corpo[1]);   // pernas da raiz
                t.Linha(5, 9, 2, 7, p.Corpo[2]); t.Linha(11, 9, 14, 7, p.Corpo[2]);   // braços
                t.P(7, 11, p.Corpo[1]); t.P(8, 11, p.Corpo[1]);                       // anéis do pescoço
                BagaR(t, 6, 13, p.Destaque); BagaR(t, 9, 13, p.Destaque);
                break;
            case Forma.Vinha:
                t.Elipse(8f, 8f, 6f, 5f, p.Corpo[2]);
                t.Elipse(8f, 8f, 4f, 3f, new Color32(0, 0, 0, 0));
                for (int x = 2; x <= 7; x++) if (t.Opaco(x, 10)) t.P(x, 10, p.Corpo[3]);
                Lamina(t, 11, 11, 45f, 4f, 1.5f, p.Folhas, 2);
                t.Volume(4.5f, 4.5f, 1.6f, 1.6f, p.Destaque[4], p.Destaque[3], p.Destaque[1]);
                break;
            case Forma.Bambu:
                for (int k = 0; k <= 9; k++)
                {
                    int x = 4 + k, y = 3 + k;
                    t.P(x - 1, y, p.Corpo[3]); t.P(x, y, p.Corpo[2]); t.P(x + 1, y, p.Corpo[1]);
                    t.P(x - 1, y + 1, p.Corpo[3]); t.P(x, y + 1, p.Corpo[2]);
                }
                t.P(8, 7, p.Destaque[3]); t.P(9, 7, p.Destaque[2]); t.P(9, 8, p.Destaque[2]); t.P(10, 8, p.Destaque[1]);
                t.Elipse(13.5f, 13.5f, 1.2f, 1.2f, p.Corpo[4]);   // o corte do colmo
                Lamina(t, 7, 7, 150f, 4f, 1.2f, p.Folhas, 2);
                break;
            case Forma.Cogumelo:
                t.Ret(7, 2, 8, 8, p.Corpo[2]);
                t.Ret(7, 2, 7, 8, p.Corpo[3]);
                VolumeP(t, 8f, 10f, 6.5f, 3.8f, p.Destaque);
                t.P(5, 11, p.Destaque[4]); t.P(10, 12, p.Destaque[4]); t.P(8, 10, p.Destaque[4]);
                break;
            case Forma.Junco:
                for (int i = 0; i < 4; i++)
                {
                    int x = 5 + i * 2;
                    t.Linha(x, 1, x + (i - 1) / 2, 10, p.Corpo[2 + i % 2]);
                    t.Ret(x - 1 + (i - 1) / 2, 10, x + (i - 1) / 2, 14 - i % 2, p.Destaque[2]);
                }
                t.Ret(4, 5, 12, 6, POuro[2]);
                break;
            case Forma.Lotus:
                foreach (float g in new[] { 20f, 160f }) Lamina(t, 8, 4, g, 6f, 2.2f, p.Destaque, 1);
                foreach (float g in new[] { 45f, 135f, 68f, 112f, 90f }) Lamina(t, 8, 4, g, 8f, 2.6f, p.Destaque, 2);
                t.Volume(8.5f, 6.5f, 1.4f, 1.1f, POuro[4], POuro[3], POuro[1]);
                break;
            default:   // Flor
                t.Linha(8, 1, 8, 6, PFolha[2]);
                FlorR(t, 8f, 9f, p.Petalas, 5.5f, p);
                break;
        }
        ContornoProprio(t);
        if (p.Suprema) Brilhos(t, (1, 14), (14, 13), (1, 2), (15, 4));
        return t;
    }

    // ------------------------------------------------------------------
    // Minérios supremos
    // ------------------------------------------------------------------

    private static Tela RochaSuprema(int qual)
    {
        var t = new Tela(32, 32);
        switch (qual)
        {
            case 0:   // Coração da Terra: rocha avermelhada com o cristal em brasa
                Rocha(t, C(140, 104, 88), C(104, 72, 60), C(68, 44, 38));
                Cristal(t, 9f, 12f, 8f, 2.8f, C(255, 200, 150), C(230, 90, 60), C(130, 30, 30));
                Cristal(t, 22.5f, 11f, 9f, 3f, C(255, 200, 150), C(230, 90, 60), C(130, 30, 30));
                Cristal(t, 15.5f, 13f, 15f, 4.6f, C(255, 214, 170), C(240, 100, 64), C(140, 30, 30));
                t.Contorno(C(30, 10, 10));
                t.P(15, 24, C(255, 255, 230)); t.P(16, 22, C(255, 240, 180)); t.P(8, 18, C(255, 240, 200));
                break;
            case 1:   // Jade Imperial: veio de ouro e jade verde-imperial
                Rocha(t, C(124, 128, 120), C(90, 94, 88), C(58, 62, 58));
                t.Linha(5, 10, 13, 15, C(240, 200, 90)); t.Linha(13, 15, 26, 12, C(240, 200, 90));
                Cristal(t, 10f, 12f, 10f, 3.4f, C(170, 250, 190), C(40, 170, 96), C(12, 84, 50));
                Cristal(t, 20f, 12f, 13f, 4.2f, C(170, 250, 190), C(40, 170, 96), C(12, 84, 50));
                t.Contorno(C(12, 30, 20));
                t.P(19, 22, C(240, 255, 240)); t.P(9, 19, C(240, 255, 240)); t.P(25, 13, C(255, 230, 140));
                break;
            case 2:   // Pérola da Lua Gelada: gelo azulado e a pérola no meio
                Rocha(t, C(126, 136, 156), C(92, 100, 122), C(60, 66, 88));
                Cristal(t, 8f, 12f, 9f, 2.6f, C(236, 248, 255), C(160, 206, 240), C(76, 116, 176));
                Cristal(t, 24f, 11f, 10f, 2.8f, C(236, 248, 255), C(160, 206, 240), C(76, 116, 176));
                t.Volume(16f, 17f, 4f, 4f, C(255, 255, 255), C(214, 226, 244), C(150, 166, 200));
                t.Contorno(C(22, 26, 44));
                t.P(14, 19, C(255, 255, 255)); t.P(16, 22, C(200, 230, 255)); t.P(6, 20, C(236, 248, 255));
                break;
            case 4:   // Núcleo do Trovão Celeste: rocha escura de meteoro com a esfera de raio no meio
                Rocha(t, C(70, 74, 96), C(48, 50, 70), C(30, 30, 46));
                Cristal(t, 8.5f, 12f, 8f, 2.4f, C(220, 236, 255), C(110, 150, 240), C(50, 60, 150));
                Cristal(t, 23.5f, 11f, 9f, 2.6f, C(220, 236, 255), C(110, 150, 240), C(50, 60, 150));
                t.Volume(16f, 17f, 4.5f, 4.5f, C(240, 248, 255), C(130, 170, 255), C(60, 70, 170));
                // Raiozinho em zigue-zague dentro da esfera.
                t.P(15, 20, C(255, 255, 210)); t.P(16, 19, C(255, 255, 210)); t.P(15, 18, C(255, 255, 210));
                t.P(16, 17, C(255, 255, 210)); t.P(17, 16, C(255, 255, 210)); t.P(16, 15, C(255, 255, 210));
                t.Contorno(C(16, 16, 36));
                t.P(14, 21, C(255, 255, 255)); t.P(7, 18, C(236, 244, 255)); t.P(25, 18, C(236, 244, 255));
                break;
            default:  // Âmbar do Sol Dourado: blocos de âmbar com um sol preso dentro
                Rocha(t, C(110, 96, 84), C(80, 68, 60), C(52, 44, 38));
                t.Volume(10f, 15f, 4f, 4.5f, C(255, 222, 130), C(232, 150, 40), C(150, 76, 14));
                t.Volume(20f, 16f, 5f, 5.5f, C(255, 222, 130), C(232, 150, 40), C(150, 76, 14));
                t.P(20, 16, C(255, 250, 220)); t.P(19, 16, C(255, 200, 90)); t.P(21, 16, C(255, 200, 90));
                t.P(20, 17, C(255, 200, 90)); t.P(20, 15, C(255, 200, 90));
                t.Contorno(C(40, 22, 8));
                t.P(17, 20, C(255, 250, 220)); t.P(8, 18, C(255, 240, 190));
                break;
        }
        t.Sombra(16f, 2f, 13f, 2f);
        return t;
    }

    // Coração lapidado em brasa.
    private static Tela IconeCoracaoTerra()
    {
        var t = new Tela(16, 16);
        Color32 claro = C(255, 190, 140), medio = C(230, 80, 56), escuro = C(130, 26, 30);
        t.Triangulo(V(2.2f, 10f), V(13.8f, 10f), V(8f, 1.5f), medio);
        t.Triangulo(V(2.2f, 10f), V(8f, 10f), V(8f, 1.5f), claro);
        t.Volume(5.3f, 10.5f, 3.3f, 3.2f, claro, medio, escuro);
        t.Volume(10.7f, 10.5f, 3.3f, 3.2f, claro, medio, escuro);
        t.Linha(8, 3, 8, 11, escuro);
        t.P(4, 11, C(255, 250, 230)); t.P(5, 12, C(255, 250, 230));
        t.Contorno(C(60, 10, 12));
        t.P(14, 14, C(255, 220, 150)); t.P(1, 4, C(255, 220, 150));
        return t;
    }

    // Disco de jade (bi) com o furo no meio e o aro de ouro.
    private static Tela IconeJadeImperial()
    {
        var t = new Tela(16, 16);
        t.Volume(8f, 8f, 6.5f, 6.5f, C(150, 240, 170), C(40, 166, 92), C(12, 84, 50));
        t.Elipse(8f, 8f, 2.3f, 2.3f, new Color32(0, 0, 0, 0));
        for (int x = 0; x < 16; x++)
            for (int y = 0; y < 16; y++)
            {
                float d = Mathf.Sqrt((x + 0.5f - 8f) * (x + 0.5f - 8f) + (y + 0.5f - 8f) * (y + 0.5f - 8f));
                if (t.Opaco(x, y) && d > 5.6f && y > 8) t.P(x, y, C(244, 206, 96));   // aro de ouro na parte iluminada
            }
        t.P(4, 10, C(230, 255, 230)); t.P(5, 11, C(230, 255, 230));
        t.Contorno(C(10, 40, 24));
        return t;
    }

    private static Tela IconePerolaLua()
    {
        var t = new Tela(16, 16);
        t.Triangulo(V(10f, 2f), V(15f, 3f), V(13f, 11f), C(160, 206, 240));
        t.Triangulo(V(10f, 2f), V(13f, 11f), V(12f, 3f), C(236, 248, 255));
        t.Volume(7.5f, 7.5f, 5.2f, 5.2f, C(255, 255, 255), C(214, 226, 244), C(150, 166, 200));
        t.P(5, 10, C(255, 255, 255)); t.P(6, 10, C(255, 255, 255)); t.P(5, 9, C(255, 255, 255));
        t.P(9, 5, C(190, 210, 240));
        t.Contorno(C(36, 44, 76));
        return t;
    }

    // Gota de âmbar com um sol pequeno dentro.
    private static Tela IconeNucleoTrovao()
    {
        var t = new Tela(16, 16);
        t.Volume(8f, 8f, 5.5f, 5.5f, C(236, 244, 255), C(120, 160, 250), C(54, 62, 160));
        // Anel de nuvem escura em volta e o raio no meio.
        t.Linha(3, 6, 13, 6, C(70, 76, 120));
        t.P(8, 12, C(255, 255, 210)); t.P(7, 11, C(255, 255, 210)); t.P(8, 10, C(255, 255, 210));
        t.P(9, 9, C(255, 255, 210)); t.P(8, 8, C(255, 255, 210)); t.P(7, 7, C(255, 255, 210)); t.P(8, 6, C(255, 255, 210));
        t.P(5, 11, C(255, 255, 255));
        t.Contorno(C(20, 20, 50));
        return t;
    }

    private static Tela IconeAmbarSol()
    {
        var t = new Tela(16, 16);
        Color32 claro = C(255, 222, 130), medio = C(232, 150, 40), escuro = C(150, 76, 14);
        t.Triangulo(V(3.6f, 8.5f), V(12.4f, 8.5f), V(8f, 15f), medio);
        t.Triangulo(V(3.6f, 8.5f), V(8f, 8.5f), V(8f, 15f), claro);
        t.Volume(8f, 6.5f, 5f, 5f, claro, medio, escuro);
        t.P(8, 6, C(255, 250, 220)); t.P(7, 6, C(255, 196, 80)); t.P(9, 6, C(255, 196, 80));
        t.P(8, 7, C(255, 196, 80)); t.P(8, 5, C(255, 196, 80));
        t.P(5, 9, C(255, 248, 210));
        t.Contorno(C(70, 36, 6));
        return t;
    }

    // ------------------------------------------------------------------
    // Pílula de avanço e pergaminho
    // ------------------------------------------------------------------

    private static Color32[] Desbotar(Color32[] cor)
    {
        var apagada = new Color32[cor.Length];
        for (int i = 0; i < cor.Length; i++)
        {
            byte cinza = (byte)((cor[i].r + cor[i].g + cor[i].b) / 3);
            apagada[i] = Color32.Lerp(cor[i], new Color32(cinza, cinza, cinza, 255), 0.55f);
        }
        return apagada;
    }

    // Cor do reino na pílula; a categoria aparece na marca: baixa lisa, média
    // com o redemoinho de Qi, alta com a cinta de ouro, suprema com cinta,
    // runa e aura. A qualidade é a mesma das pílulas comuns (inferior
    // desbotada, superior com um brilho, perfeita com o halo).
    private static Tela IconePilulaAvanco(Color32[] corReino, int categoria, int qualidade)
    {
        var t = new Tela(16, 16);
        Color32[] tons = qualidade == 0 ? Desbotar(corReino) : corReino;
        Color32[] cat = PCategoria[categoria];

        VolumeP(t, 8f, 8f, 5.6f, 5.6f, tons);
        if (categoria == 1)
        {
            t.P(6, 9, tons[4]); t.P(7, 10, tons[4]); t.P(8, 10, tons[4]); t.P(9, 9, tons[4]);
            t.P(9, 8, tons[4]); t.P(8, 7, tons[4]);
        }
        if (categoria >= 2)
        {
            for (int x = 2; x <= 13; x++) if (t.Opaco(x, 7)) t.P(x, 7, x < 7 ? POuro[3] : POuro[2]);
            for (int x = 2; x <= 13; x++) if (t.Opaco(x, 6)) t.P(x, 6, POuro[1]);
        }
        if (categoria == 3)
        {
            t.P(8, 10, POuro[4]); t.P(7, 10, POuro[3]); t.P(9, 10, POuro[3]); t.P(8, 11, POuro[3]); t.P(8, 9, POuro[2]);
        }
        t.P(5, 10, tons[4]); t.P(6, 11, tons[4]);
        if (qualidade == 0) { t.P(6, 5, tons[0]); t.P(10, 10, tons[0]); }
        ContornoProprio(t);

        if (categoria == 3)
        {
            foreach (var (x, y) in new[] { (1, 8), (14, 8), (8, 15), (8, 0), (3, 13), (13, 3), (13, 13), (3, 3) })
                if (!t.Opaco(x, y)) t.P(x, y, new Color32(cat[1].r, cat[1].g, cat[1].b, 200));
        }
        if (qualidade >= 2)
        {
            t.P(12, 13, POuro[2]); t.P(13, 12, POuro[4]); t.P(13, 14, POuro[2]); t.P(14, 13, POuro[2]);
        }
        if (qualidade == 3)
        {
            foreach (var (x, y) in new[] { (0, 6), (15, 10), (6, 15), (10, 0), (2, 1) }) t.P(x, y, POuro[3]);
        }
        return t;
    }

    // Pergaminho enrolado, com as pontas de madeira e a fita na cor da categoria.
    private static Tela IconePergaminho(int categoria)
    {
        var t = new Tela(16, 16);
        Color32[] papel = { C(150, 120, 80), C(196, 166, 116), C(226, 204, 160), C(244, 230, 196), C(255, 248, 226) };
        Color32[] fita = PCategoria[categoria];

        // Corpo enrolado na diagonal (cilindro com luz em cima).
        for (int k = 0; k <= 9; k++)
        {
            int x = 3 + k, y = 4 + k;
            t.P(x - 2, y + 1, papel[4]);
            t.P(x - 1, y + 1, papel[3]); t.P(x, y + 1, papel[3]);
            t.P(x - 1, y, papel[2]); t.P(x, y, papel[2]); t.P(x + 1, y, papel[2]);
            t.P(x, y - 1, papel[1]); t.P(x + 1, y - 1, papel[1]);
        }
        // Pontas de madeira.
        t.Volume(2.5f, 4.5f, 2f, 2f, PMadeira[4], PMadeira[3], PMadeira[1]);
        t.Volume(13.5f, 14f, 2f, 2f, PMadeira[4], PMadeira[3], PMadeira[1]);
        // Fita amarrada no meio, com as duas pontas soltas.
        t.P(7, 9, fita[2]); t.P(8, 9, fita[1]); t.P(7, 10, fita[1]); t.P(8, 8, fita[1]); t.P(9, 8, fita[0]);
        t.P(6, 10, fita[2]); t.P(9, 7, fita[0]);
        t.P(8, 6, fita[1]); t.P(9, 5, fita[1]); t.P(9, 4, fita[0]);
        t.P(10, 6, fita[2]); t.P(11, 5, fita[1]);
        ContornoProprio(t);
        if (categoria == 3) Brilhos(t, (1, 14), (14, 2), (5, 15));
        return t;
    }
}
#endif
