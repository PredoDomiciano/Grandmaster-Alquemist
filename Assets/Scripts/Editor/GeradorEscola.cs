#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using G = GeradorVilaPrincipal;

// Monta as partes novas do mundo. Menu: Ferramentas/Vila/Montar Loja e Floresta.
//
// Na MainVillage (sem refazer a vila):
//  - prédio da loja do Wang Fu, ao norte da praça, com o interior;
//  - pórtico no fim da estrada norte, que leva para a cena Floresta.
//
// Na cena Floresta (cópia da Mines, com jogadora, câmera e HUD): uma trilha
// sinuosa pela mata, com clareiras e bichos neutros, e no fim dela o jardim murado
// da escola de artes marciais, onde só existem árvores rosa.
//
// Rodar de novo refaz tudo. Se a vila for gerada de novo, rode este também.
public static class GeradorEscola
{
    private const string CenaVila = "Assets/Scenes/MainVillage.unity";
    private const string CenaBase = "Assets/Scenes/Mines.unity";
    private const string CenaFloresta = "Assets/Scenes/Floresta.unity";
    private const string NomeCenaFloresta = "Floresta";
    private const string NomeCenaVila = "MainVillage";

    private const string GrupoLoja = "Loja_Exterior";
    private const string GrupoSaida = "Saida_Floresta";
    private const string GrupoMina = "Saida_Pedreira";
    private const string GrupoFloresta = "Floresta_Gerada";

    private const string Props = G.pastaProps;
    private const string Natureza = ArteNaturezaChinesa.PastaArte + "/";
    private const string Interior = ArteInteriorChines.Pasta + "/";

    // Mapa da Floresta: mata de y 0 a 72; jardim da escola de y 74 a 110.
    private const int Largura = 56;
    private const int YMuroSul = 74, YMuroNorte = 110, XMuroOeste = 4, XMuroLeste = 52;
    private const int CentroX = 28, YEscola = 98;
    private const int Margem = 28;   // mata além do mapa, para a câmera nunca ver o vazio

    private static readonly Vector2[] Trilha =
    {
        new Vector2(28, -3), new Vector2(23, 10), new Vector2(34, 22), new Vector2(18, 36),
        new Vector2(30, 50), new Vector2(24, 62), new Vector2(28, 76),
    };
    private static readonly Vector2[] Clareiras = { new Vector2(34, 22), new Vector2(18, 36), new Vector2(30, 50), new Vector2(24, 62) };

    [MenuItem("Ferramentas/Vila/Montar Loja e Floresta")]
    public static void Montar()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Vila", "Saia do modo Play antes de montar.", "Ok");
            return;
        }

        ArteCasasChinesas.CriarLojaEEscola();
        ArteLoja.CriarTudo();
        ArteEscola.CriarTudo();
        ArteSalaoEscola.CriarTudo();
        ArteArvoreRosa.CriarTudo();
        ArteDojos.CriarPrefabs();

        if (!GeradorInteriores.AbrirCena(CenaVila))
        {
            return;
        }
        List<TileBase> grama = TilesDeGrama();
        MontarVila();
        GeradorAreasEscolas.MontarSaidasDaVila();
        GeradorInteriores.SalvarCena();

        MontarFloresta(grama);
        GeradorAreasEscolas.MontarCenas(grama);
        foreach (string cena in new[] { "MainVillage", "Floresta", "LagoLuaAzul" }) CarinhoNasCenas.Aplicar(cena);
        Debug.Log("[Escola] Loja, floresta, escola e as áreas do Punho e dos Elementos montadas.");
    }

    // Refaz as ligações entre os mapas: fazenda só com a vila, pela direita;
    // vila no meio; pedreira à direita da vila e floresta ao norte.
    [MenuItem("Ferramentas/Vila/Refazer Mapas e Conexoes")]
    public static void RefazerMapas()
    {
        ArteBambu.Criar();
        GeradorFazendaPrincipal.Gerar();
        GeradorPedreira.Gerar();
        Montar();
    }

    private static void Preparar(Transform raiz)
    {
        G.rng = new System.Random(2027);
        G.ocupados = new List<Rect>();
        G.celulasRua = new HashSet<Vector2Int>();
        G.arvoresColocadas = new List<Vector2>();
        G.tilemapAgua = null;
        G.materialSprites = G.BuscarMaterialSprites();
        G.raiz = raiz;
    }

    // ------------------------------------------------------------------
    // Vila: prédio da loja, interior e saída norte
    // ------------------------------------------------------------------

    private static void MontarVila()
    {
        foreach (string nome in new[] { GrupoLoja, GrupoSaida, GrupoMina })
        {
            GameObject antigo = GameObject.Find(nome);
            if (antigo != null) Object.DestroyImmediate(antigo);
        }

        var loja = new GameObject(GrupoLoja).transform;
        Preparar(loja);

        string prefab = ArteCasasChinesas.LojaWangFu;
        Vector2 tamanho = G.TamanhoPrefab(prefab);
        float portaX = BancoNpcs.PortaLoja.x;
        float esquerda = portaX - tamanho.x * ArteCasasChinesas.FracaoPorta(prefab);
        const float base_ = 23f;   // a rua da praça termina em y = 23: a porta dá para ela

        LimparVila(new Rect(esquerda - 0.5f, base_ - 0.5f, tamanho.x + 1f, tamanho.y + 1f));
        G.ColocarCasa(prefab, esquerda, base_, loja);
        Placa("LOJA", new Vector2(portaX, base_ + 2.9f), 5f, loja);

        // Mercadorias na frente da loja.
        G.ColocarSprite(Props + "Chines_Tonel.png", new Vector2(portaX + 5.2f, 22.6f), loja, 5, true);
        G.ColocarSprite(Props + "Chines_Saco_Arroz.png", new Vector2(portaX - 2.3f, 22.3f), loja, 5, true);
        G.ColocarSprite(Props + "Chines_Cesto_Bambu.png", new Vector2(portaX + 2.4f, 22.3f), loja, 5, false);
        G.ColocarSprite(Props + "Chines_Caixote_Aberto.png", new Vector2(portaX + 3.8f, 22.5f), loja, 5, true);

        GeradorInteriores.Montar(new GeradorInteriores.ConfigInterior
        {
            Nome = "Interior_Loja",
            Origem = new Vector2Int(400, 300),
            Largura = 16,
            Altura = 10,
            PortaExterna = new Vector2(portaX, base_ + 0.4f),
            ChegadaExterna = new Vector2(portaX, base_ - 1.4f),
            Mobiliar = MobiliarLoja,
        });

        // Pórtico no fim da estrada norte.
        var saida = new GameObject(GrupoSaida).transform;
        G.raiz = saida;
        var pe = new Vector2(-38f, 33f);
        LimparVila(new Rect(pe.x - 4.5f, pe.y - 0.4f, 9f, 8f));
        G.ColocarSprite(ArteEscola.Arquivo("Portico"), pe, saida, 5, false);
        foreach (float dx in new[] { -2.95f, 2.8f }) Caixa(saida, "Pilar", pe + new Vector2(dx, 0.3f), new Vector2(1f, 0.7f));

        Saida(saida, "Saida para a Floresta", new Vector2(pe.x, 34.2f), new Vector2(5f, 1.4f), NomeCenaFloresta);

        MontarSaidaDaPedreira();
    }

    // A avenida principal segue para o leste até a saída da pedreira. Lê as
    // ruas já pintadas e repinta com o trecho novo, sem refazer a vila.
    private static void MontarSaidaDaPedreira()
    {
        var saida = new GameObject(GrupoMina).transform;
        G.raiz = saida;

        Tilemap ruas = G.BuscarTilemap("Road");
        G.celulasRua = new HashSet<Vector2Int>();
        foreach (Vector3Int c in ruas.cellBounds.allPositionsWithin)
        {
            if (ruas.HasTile(c)) G.celulasRua.Add(new Vector2Int(c.x, c.y));
        }
        G.RetanguloRua(50, 13, 72, 16);
        LimparVila(Rect.MinMaxRect(50f, 11f, 74f, 18f));
        G.PintarRuas(ruas, G.CarregarTilesRua());

        G.ColocarPoste(new Vector2(66f, 17.3f), saida);
        G.ColocarPoste(new Vector2(66f, 11.3f), saida);
        Saida(saida, "Saida para a Pedreira", new Vector2(70.5f, 14.5f), new Vector2(1.4f, 5f), "Mines");
    }

    // Objeto novo de propósito: mudar o Exit copiado da Mines não ficaria salvo
    // (ele é prefab, e o destino voltaria a ser o do prefab, a MainFarm).
    internal static void Saida(Transform pai, string nome, Vector2 posicao, Vector2 tamanho, string cena)
    {
        var porta = new GameObject(nome);
        porta.transform.SetParent(pai, false);
        porta.transform.position = posicao;
        var gatilho = porta.AddComponent<BoxCollider2D>();
        gatilho.isTrigger = true;
        gatilho.size = tamanho;
        porta.AddComponent<SceneTransition>().sceneToLoad = cena;
    }

    // Tira da área do prédio as árvores, pedras e flores que a vila espalhou.
    internal static void LimparVila(Rect area)
    {
        GameObject vila = GameObject.Find(G.nomeGrupo);
        if (vila == null) return;
        foreach (Transform grupo in vila.transform)
        {
            for (int i = grupo.childCount - 1; i >= 0; i--)
            {
                Transform objeto = grupo.GetChild(i);
                if (area.Contains(objeto.position)) Object.DestroyImmediate(objeto.gameObject);
            }
        }
    }

    // Salão de treino: 20x12. O mestre fica no estrado, no fundo, em frente à
    // pintura da espada; o tatame ocupa o meio e os bonecos ficam nas laterais.
    private static void MobiliarSalao(GeradorInteriores.Interior i)
    {
        string Escola(string nome) => ArteEscola.Arquivo(nome);

        i.Sprite(Escola("Tatame"), new Vector2(10f, 1.8f), 1, false);
        i.Sprite(Escola("Estrado"), new Vector2(10f, 9.3f), 1, false);

        // Parede do fundo.
        i.Sprite(Escola("Painel_Espada"), new Vector2(10f, 12.1f), -1, false);
        i.Sprite(Interior + "Pergaminho_Caligrafia.png", new Vector2(6.2f, 12.6f), -1, false);
        i.Sprite(Interior + "Pergaminho_Paisagem.png", new Vector2(13.8f, 12.6f), -1, false);
        foreach (float x in new[] { 2.6f, 17.4f })
        {
            GameObject janela = i.Sprite(Interior + "Janela_Trelica.png", new Vector2(x, 12.7f), -1, false);
            if (janela != null) i.Luz(janela.transform, new Vector3(0f, -1.2f, 0f), new Color(1f, 0.95f, 0.85f), 4f, 0.5f, 0f);
        }

        // Estrado: a espada do mestre e o incenso, um de cada lado dele.
        i.Sprite(Escola("Suporte_Espada"), new Vector2(7.2f, 10.2f), 5, true);
        Sprite[] incenso = Quadros(n => ArteEscola.Arquivo($"Incensario_{n}"), ArteEscola.QuadrosIncenso);
        GameObject incensario = i.Sprite(Escola("Incensario_0"), new Vector2(13f, 10.2f), 5, true);
        if (incensario != null)
        {
            incensario.AddComponent<AnimacaoSprite>().Configurar(incenso, 4f);
            i.Luz(incensario.transform, new Vector3(0f, 1.2f, 0f), new Color(1f, 0.7f, 0.4f), 3f, 0.7f, 0.12f);
        }

        // Colunas: uma perto da porta e outra perto do fundo, de cada lado.
        foreach (float x in new[] { 4.2f, 15.8f })
        {
            foreach (float y in new[] { 0.8f, 7.6f }) i.Sprite(Escola("Coluna"), new Vector2(x, y), 5, true);
        }

        // Lanternas de papel encostadas nas paredes laterais.
        foreach (Vector2 p in new[] { new Vector2(0.8f, 6.1f), new Vector2(19.2f, 4.2f) })
        {
            GameObject lanterna = i.Sprite(Interior + "Lanterna_Papel.png", p, 5, true);
            if (lanterna != null) i.Luz(lanterna.transform, new Vector3(0f, 1.7f, 0f), new Color(1f, 0.82f, 0.55f), 6f, 1f, 0.06f);
        }

        // Laterais: bonecos de treino à esquerda; armas e tambor à direita.
        foreach (float y in new[] { 1.4f, 4.6f, 7.8f }) i.Sprite(Escola("Boneco_Treino"), new Vector2(2f, y), 5, true);
        i.Sprite(Interior + "Loja_Expositor_Armas.png", new Vector2(2.2f, 10.4f), 5, true);
        i.Sprite(Interior + "Loja_Expositor_Armas.png", new Vector2(17.8f, 10.4f), 5, true);
        i.Sprite(Escola("Tambor"), new Vector2(18f, 6.2f), 5, true);
        i.Sprite(Props + "Chines_Estandarte.png", new Vector2(18.4f, 2.4f), 5, true);

        // Almofadas de meditação na frente do estrado.
        foreach (float x in new[] { 7.5f, 10f, 12.5f }) i.Sprite(Interior + "Almofada.png", new Vector2(x, 7.2f), 4, false);
    }

    // Cômodo de 16x10. O balcão divide a loja: o Wang Fu fica atrás dele, na
    // frente do armário de ervas; a jogadora entra pela passadeira vermelha.
    private static void MobiliarLoja(GeradorInteriores.Interior i)
    {
        string Arquivo(string nome) => Interior + "Loja_" + nome + ".png";

        i.Sprite(Arquivo("Passadeira"), new Vector2(8f, 0f), 1, false);

        // Parede do fundo.
        i.Sprite(Arquivo("Armario_Ervas"), new Vector2(8f, 9.05f), 5, true);
        i.Sprite(Arquivo("Prateleira_Pocoes"), new Vector2(2.6f, 9.05f), 5, true);
        GameObject minerios = i.Sprite(Arquivo("Prateleira_Minerios"), new Vector2(13.4f, 9.05f), 5, true);
        if (minerios != null) i.Luz(minerios.transform, new Vector3(0f, 2.8f, 0f), new Color(0.65f, 0.6f, 1f), 3f, 0.5f, 0.05f);
        i.Sprite(Arquivo("Placa_Parede"), new Vector2(8f, 11.8f), 6, false);

        // Balcão.
        i.Sprite(Arquivo("Balcao"), new Vector2(8f, 5.6f), 5, true);

        // Lado esquerdo: armas e mesa de mercadorias.
        i.Sprite(Arquivo("Expositor_Armas"), new Vector2(2.4f, 4.6f), 5, true);
        i.Sprite(Arquivo("Mesa_Mercadorias"), new Vector2(2.6f, 1f), 5, true);

        // Lado direito: sacos, tonel, cesto e o baú de Pedras Espirituais.
        i.Sprite(Props + "Chines_Saco_Arroz.png", new Vector2(13.2f, 5.2f), 5, true);
        i.Sprite(Props + "Chines_Tonel.png", new Vector2(14.9f, 4.8f), 5, true);
        i.Sprite(Arquivo("Cesto_Ervas"), new Vector2(11.4f, 0.9f), 5, true);
        GameObject bau = i.Sprite(Arquivo("Bau_Pedras"), new Vector2(13.8f, 1f), 5, true);
        if (bau != null) i.Luz(bau.transform, new Vector3(0f, 1.3f, 0f), new Color(0.5f, 1f, 0.75f), 3f, 0.7f, 0.1f);

        // Lanternas de papel ao lado do balcão.
        foreach (float x in new[] { 2.9f, 13.1f })
        {
            GameObject lanterna = i.Sprite(Interior + "Lanterna_Papel.png", new Vector2(x, 7.4f), 5, true);
            if (lanterna != null) i.Luz(lanterna.transform, new Vector3(0f, 1.7f, 0f), new Color(1f, 0.82f, 0.55f), 5f, 0.9f, 0.06f);
        }
    }

    // ------------------------------------------------------------------
    // Floresta
    // ------------------------------------------------------------------

    private static void MontarFloresta(List<TileBase> grama)
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(CenaFloresta) == null)
        {
            AssetDatabase.CopyAsset(CenaBase, CenaFloresta);
        }
        RegistrarNaBuild();

        Scene cena = EditorSceneManager.OpenScene(CenaFloresta);
        foreach (GameObject obj in cena.GetRootGameObjects())
        {
            string n = obj.name;
            bool manter = n.StartsWith("MCFem") || n.StartsWith("Main Camera") || n.StartsWith("HudsGameplay") ||
                          n.StartsWith("EventSystem") || n.StartsWith("CinemachineCamera");
            if (!manter) Object.DestroyImmediate(obj);
        }

        // Jogadora nasce no sul, perto da saída para a vila.
        Player jogadora = Object.FindAnyObjectByType<Player>();
        var inicio = new Vector3(CentroX, 3.5f, 0f);
        jogadora.transform.position = inicio;
        Camera cam = Camera.main;
        if (cam != null) cam.transform.position = new Vector3(inicio.x, inicio.y, cam.transform.position.z);

        var raiz = new GameObject(GrupoFloresta).transform;
        Preparar(raiz);

        PintarChao(raiz, grama);
        MontarLimites(raiz);
        Saida(raiz, "Saida para a Vila", new Vector2(CentroX, -1.4f), new Vector2(9f, 1.2f), NomeCenaVila);
        MontarEscola(raiz);
        GeradorInteriores.Montar(new GeradorInteriores.ConfigInterior
        {
            Nome = "Interior_Escola",
            Origem = new Vector2Int(300, 300),
            Largura = 20,
            Altura = 12,
            PortaExterna = ArteDojos.PortaFora(ArteDojos.Espada, PeDojoEspada()),
            ChegadaExterna = ArteDojos.ChegadaFora(ArteDojos.Espada, PeDojoEspada()),
            Mobiliar = MobiliarSalao,
        });
        List<Vector2> tocas = PlantarMata(raiz);

        var bichos = new GameObject("Bichos").AddComponent<BichosDaFloresta>();
        bichos.transform.SetParent(raiz, false);
        bichos.pontos = tocas.ToArray();
        bichos.materialDrops = G.materialSprites;

        ArteBalancoArvores.AnimarObjetosDaCena();
        EditorSceneManager.MarkSceneDirty(cena);
        EditorSceneManager.SaveScene(cena);
    }

    private static void RegistrarNaBuild()
    {
        var cenas = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (cenas.Any(c => c.path == CenaFloresta)) return;
        cenas.Add(new EditorBuildSettingsScene(CenaFloresta, true));
        EditorBuildSettings.scenes = cenas.ToArray();
    }

    // As células de grama mais comuns da vila (as de borda são raras).
    internal static List<TileBase> TilesDeGrama()
    {
        var conta = new Dictionary<TileBase, int>();
        Tilemap vila = G.BuscarTilemap("Tilemap_Grass");
        if (vila != null)
        {
            foreach (Vector3Int c in vila.cellBounds.allPositionsWithin)
            {
                TileBase tile = vila.GetTile(c);
                if (tile == null) continue;
                conta.TryGetValue(tile, out int n);
                conta[tile] = n + 1;
            }
        }
        int maior = conta.Count > 0 ? conta.Values.Max() : 0;
        return conta.Where(p => p.Value > maior / 4).OrderByDescending(p => p.Value).Take(4).Select(p => p.Key).ToList();
    }

    private static void PintarChao(Transform raiz, List<TileBase> grama)
    {
        var grid = new GameObject("Grid Floresta", typeof(Grid));
        grid.transform.SetParent(raiz, false);
        Tilemap chao = GeradorInteriores.CriarTilemap(grid.transform, "Grama", -4, Color.white, false);
        Tilemap trilha = GeradorInteriores.CriarTilemap(grid.transform, "Trilha", -3, Color.white, false);
        foreach (TilemapRenderer r in grid.GetComponentsInChildren<TilemapRenderer>())
        {
            if (G.materialSprites != null) r.sharedMaterial = G.materialSprites;
        }

        for (int x = -Margem; x < Largura + Margem; x++)
        {
            for (int y = -Margem; y < YMuroNorte + Margem; y++)
            {
                chao.SetTile(new Vector3Int(x, y, 0), grama[G.rng.Next(4) == 0 ? G.rng.Next(grama.Count) : 0]);
            }
        }

        // Trilha sinuosa com clareiras, e o caminho e o pátio da escola.
        for (int i = 0; i + 1 < Trilha.Length; i++)
        {
            for (float k = 0f; k <= 1f; k += 0.02f)
            {
                Circulo(Vector2.Lerp(Trilha[i], Trilha[i + 1], k), 2.4f);
            }
        }
        foreach (Vector2 c in Clareiras) Circulo(c, 5f);
        G.RetanguloRua(CentroX - 2, YMuroSul - 2, CentroX + 1, 86);
        G.RetanguloRua(16, 86, 39, YEscola - 1);

        G.PintarRuas(trilha, G.CarregarTilesRua());
    }

    private static void Circulo(Vector2 centro, float raio)
    {
        int r = Mathf.CeilToInt(raio);
        for (int x = -r; x <= r; x++)
        {
            for (int y = -r; y <= r; y++)
            {
                if (x * x + y * y <= raio * raio)
                {
                    G.celulasRua.Add(new Vector2Int(Mathf.RoundToInt(centro.x) + x, Mathf.RoundToInt(centro.y) + y));
                }
            }
        }
    }

    private static void MontarLimites(Transform raiz)
    {
        var grupo = new GameObject("Limites").transform;
        grupo.SetParent(raiz, false);
        float altura = YMuroNorte + 6f;
        Caixa(grupo, "Oeste", new Vector2(-1.5f, altura / 2f - 4f), new Vector2(3f, altura + 8f));
        Caixa(grupo, "Leste", new Vector2(Largura + 1.5f, altura / 2f - 4f), new Vector2(3f, altura + 8f));
        Caixa(grupo, "Sul", new Vector2(Largura / 2f, -3.2f), new Vector2(Largura + 6f, 1.6f));
        Caixa(grupo, "Norte", new Vector2(Largura / 2f, YMuroNorte + 1.2f), new Vector2(Largura + 6f, 1.6f));
    }

    internal static void Caixa(Transform pai, string nome, Vector2 centro, Vector2 tamanho)
    {
        var go = new GameObject(nome);
        go.transform.SetParent(pai, false);
        go.transform.position = centro;
        go.AddComponent<BoxCollider2D>().size = tamanho;
    }

    private static bool PertoDaTrilha(Vector2 p, int distancia)
    {
        int cx = Mathf.FloorToInt(p.x), cy = Mathf.FloorToInt(p.y);
        for (int x = -distancia; x <= distancia; x++)
        {
            for (int y = -distancia; y <= distancia; y++)
            {
                if (G.celulasRua.Contains(new Vector2Int(cx + x, cy + y))) return true;
            }
        }
        return false;
    }

    // Devolve os lugares livres no meio do mato onde os bichos podem aparecer.
    private static List<Vector2> PlantarMata(Transform raiz)
    {
        var mata = new GameObject("Mata").transform;
        mata.SetParent(raiz, false);
        string[] arvores = { ArteNaturezaChinesa.Pinheiro, ArteNaturezaChinesa.Pinheiro, ArteNaturezaChinesa.PinheiroJovem, ArteNaturezaChinesa.Bambuzal };
        var plantadas = new List<Vector2>();

        void Plantar(Vector2 p, float distancia)
        {
            if (PertoDaTrilha(p, 3) || plantadas.Any(o => (o - p).sqrMagnitude < distancia * distancia)) return;
            plantadas.Add(p);
            G.ColocarPrefab(arvores[G.rng.Next(arvores.Length)], p, mata);
        }

        // Paredes de mata nas laterais do mapa, depois o miolo.
        for (float y = -6f; y < YMuroSul - 4; y += 2.1f)
        {
            Plantar(new Vector2(0.6f + (float)G.rng.NextDouble(), y), 1.8f);
            Plantar(new Vector2(Largura - 1.6f + (float)G.rng.NextDouble(), y), 1.8f);
        }
        for (int i = 0; i < 1400; i++)
        {
            var p = new Vector2(-Margem + (float)G.rng.NextDouble() * (Largura + Margem * 2), -Margem + (float)G.rng.NextDouble() * (YMuroSul - 4 + Margem));
            bool dentro = p.x > 0f && p.x < Largura && p.y > 0f;
            Plantar(p, dentro ? 3.1f : 4.2f);
        }

        // Mato cortável e arbustos pelo chão da mata.
        for (int i = 0; i < 110; i++)
        {
            var p = new Vector2(2f + (float)G.rng.NextDouble() * (Largura - 4), 1f + (float)G.rng.NextDouble() * (YMuroSul - 6));
            if (PertoDaTrilha(p, 1)) continue;
            if (i % 3 == 0) G.ColocarSprite(Natureza + (i % 2 == 0 ? "Arbusto_Redondo.png" : "Pedra_Jardim.png"), p, mata, 5, true);
            else G.ColocarPrefab(i % 2 == 0 ? ArteNaturezaChinesa.Mato : ArteNaturezaChinesa.MatoFlorido, p, mata);
        }
        G.TornarMatoCortavel(mata);

        // Canteiros nas beiras da mata.
        for (int i = 0; i < 40; i++)
        {
            var p = new Vector2(3f + (float)G.rng.NextDouble() * (Largura - 6), 2f + (float)G.rng.NextDouble() * (YMuroSul - 8));
            if (!PertoDaTrilha(p, 0)) G.CanteiroFlores(p, 4, 1.4f, mata);
        }

        // Placa no fim da trilha, avisando que há algo adiante.
        G.ColocarPrefab(ArteNaturezaChinesa.Placa, new Vector2(CentroX + 4f, YMuroSul - 4f), mata);

        var tocas = new List<Vector2>();
        for (int i = 0; i < 400 && tocas.Count < 30; i++)
        {
            var p = new Vector2(4f + (float)G.rng.NextDouble() * (Largura - 8), 4f + (float)G.rng.NextDouble() * (YMuroSul - 10));
            if (!PertoDaTrilha(p, 3) && !plantadas.Any(o => (o - p).sqrMagnitude < 2.25f)) tocas.Add(p);
        }
        return tocas;
    }

    // ------------------------------------------------------------------
    // Escola de artes marciais
    // ------------------------------------------------------------------

    private static void MontarEscola(Transform raiz)
    {
        var escola = new GameObject("Escola").transform;
        escola.SetParent(raiz, false);

        // Muros: sul com a passagem do pórtico, norte, oeste e leste.
        for (int x = XMuroOeste; x < XMuroLeste; x += 4)
        {
            if (x < CentroX - 4 || x >= CentroX + 4) G.ColocarSprite(ArteEscola.Arquivo("Muro"), new Vector2(x + 2f, YMuroSul), escola, 5, false);
            G.ColocarSprite(ArteEscola.Arquivo("Muro"), new Vector2(x + 2f, YMuroNorte), escola, 5, false);
        }
        for (int y = YMuroSul; y < YMuroNorte; y += 4)
        {
            GameObject oeste = G.ColocarSprite(ArteEscola.Arquivo("Muro_Lateral"), new Vector2(XMuroOeste + 0.5f, y), escola, 6, false);
            if (oeste != null) oeste.GetComponent<SpriteRenderer>().flipX = true;
            G.ColocarSprite(ArteEscola.Arquivo("Muro_Lateral"), new Vector2(XMuroLeste - 0.5f, y), escola, 6, false);
        }
        float meioY = (YMuroSul + YMuroNorte) / 2f, alturaMuro = YMuroNorte - YMuroSul;
        Caixa(escola, "Muro Oeste", new Vector2(XMuroOeste / 2f, meioY), new Vector2(XMuroOeste + 1.5f, alturaMuro));
        Caixa(escola, "Muro Leste", new Vector2((XMuroLeste + Largura) / 2f, meioY), new Vector2(Largura - XMuroLeste + 1.5f, alturaMuro));
        Caixa(escola, "Muro Sul Esquerdo", new Vector2((XMuroOeste + CentroX - 3f) / 2f, YMuroSul + 0.6f), new Vector2(CentroX - 3f - XMuroOeste, 1.2f));
        Caixa(escola, "Muro Sul Direito", new Vector2((CentroX + 3f + XMuroLeste) / 2f, YMuroSul + 0.6f), new Vector2(XMuroLeste - CentroX - 3f, 1.2f));

        G.ColocarSprite(ArteEscola.Arquivo("Portico"), new Vector2(CentroX, YMuroSul - 0.2f), escola, 5, false);

        // Dojo da Espada (Pavilhão da Espada Celeste, Editor/ArteDojos), de frente para o pátio.
        GameObject dojo = G.ColocarPrefab(ArteDojos.Espada, PeDojoEspada(), escola);
        if (dojo != null) dojo.name = "Dojo_Espada";

        // Pátio de treino.
        foreach (Vector2 p in new[] { new Vector2(18.5f, 89f), new Vector2(21.5f, 92f), new Vector2(18.5f, 94f) })
        {
            G.ColocarSprite(ArteEscola.Arquivo("Boneco_Treino"), p, escola, 5, true);
        }
        G.ColocarSprite(ArteEscola.Arquivo("Tambor"), new Vector2(37f, 94.5f), escola, 5, true);
        G.ColocarSprite(Interior + "Loja_Expositor_Armas.png", new Vector2(33.5f, 96.4f), escola, 5, true);

        Sprite[] incenso = Quadros(i => ArteEscola.Arquivo($"Incensario_{i}"), ArteEscola.QuadrosIncenso);
        GameObject incensario = G.CriarObjetoSprite("Incensario", incenso[0], new Vector2(CentroX, 91f), escola, 5, true);
        incensario.AddComponent<AnimacaoSprite>().Configurar(incenso, 4f);

        foreach (float x in new[] { CentroX - 5.5f, CentroX + 5.5f })
        {
            G.ColocarSprite(Props + "Chines_Estandarte.png", new Vector2(x, YEscola - 0.2f), escola, 5, true);
        }
        foreach (Vector2 p in new[] { new Vector2(15.4f, 85.4f), new Vector2(39.6f, 85.4f), new Vector2(24f, 78f), new Vector2(32f, 78f) })
        {
            G.ColocarPoste(p, escola);
        }

        // Lago de carpas.
        Sprite[] lago = Quadros(i => ArteEscola.Arquivo($"Lago_{i}"), ArteEscola.QuadrosLago);
        GameObject carpas = G.CriarObjetoSprite("Lago de Carpas", lago[0], new Vector2(41f, 77.5f), escola, 1, false);
        carpas.AddComponent<AnimacaoSprite>().Configurar(lago, 5f);
        var margem = carpas.AddComponent<BoxCollider2D>();
        margem.size = new Vector2(7.2f, 4f);
        margem.offset = new Vector2(lago[0].bounds.center.x, lago[0].bounds.center.y);

        PlantarJardim(escola);
    }

    // Meio da base do dojo da Espada, com a porta alinhada ao caminho do pátio (x = CentroX).
    private static Vector2 PeDojoEspada()
    {
        float largura = G.TamanhoPrefab(ArteDojos.Espada).x;
        return new Vector2(CentroX - (ArteDojos.FracaoPorta(ArteDojos.Espada) - 0.5f) * largura, YEscola);
    }

    internal static Sprite[] Quadros(System.Func<int, string> caminho, int n)
    {
        var quadros = new Sprite[n];
        for (int i = 0; i < n; i++) quadros[i] = G.PrimeiroSprite(caminho(i));
        return quadros;
    }

    // Só árvores rosa: uma alameda no caminho, o jardim em volta do pátio e
    // também o lado de fora do muro, além de pétalas espalhadas pelo chão.
    private static void PlantarJardim(Transform escola)
    {
        var jardim = new GameObject("Jardim").transform;
        jardim.SetParent(escola, false);
        var plantadas = new List<Vector2>();

        void Plantar(Vector2 p, bool grande)
        {
            plantadas.Add(p);
            G.ColocarPrefab(grande ? ArteArvoreRosa.CerejeiraGrande : ArteArvoreRosa.CerejeiraMedia, p, jardim);
        }

        // Alameda dos dois lados do caminho.
        foreach (float y in new[] { 76.5f, 81.5f })
        {
            Plantar(new Vector2(CentroX - 6.5f, y), true);
            Plantar(new Vector2(CentroX + 6.5f, y), y > 80f);
        }

        Rect patio = Rect.MinMaxRect(14f, 83f, 42f, 108f);
        Rect lago = Rect.MinMaxRect(35f, 75f, 48f, 83f);
        Rect caminho = Rect.MinMaxRect(CentroX - 4f, 74f, CentroX + 4f, 86f);
        for (int i = 0; i < 700; i++)
        {
            var p = new Vector2(7f + (float)G.rng.NextDouble() * 42f, 76f + (float)G.rng.NextDouble() * 31f);
            if (patio.Contains(p) || lago.Contains(p) || caminho.Contains(p)) continue;
            if (plantadas.Any(o => (o - p).sqrMagnitude < 4.6f * 4.6f)) continue;
            Plantar(p, G.rng.Next(2) == 0);
        }

        // Do lado de fora do muro, para a câmera ver só rosa.
        for (int i = 0; i < 300; i++)
        {
            var p = new Vector2(-Margem + (float)G.rng.NextDouble() * (Largura + Margem * 2), YMuroSul - 1f + (float)G.rng.NextDouble() * (YMuroNorte - YMuroSul + Margem));
            bool dentro = p.x > XMuroOeste - 1f && p.x < XMuroLeste + 1f && p.y < YMuroNorte + 3.5f;
            if (dentro || plantadas.Any(o => (o - p).sqrMagnitude < 5f * 5f)) continue;
            Plantar(p, G.rng.Next(3) != 0);
        }

        for (int i = 0; i < 70; i++)
        {
            var p = new Vector2(7f + (float)G.rng.NextDouble() * 42f, YMuroSul + 1f + (float)G.rng.NextDouble() * 33f);
            G.ColocarSprite(ArteArvoreRosa.PetalasChao(i % 3), p, jardim, -2, false);
        }
    }

    // O nome escrito na placa grande de um prédio (ver PlacaTexto).
    private static void Placa(string texto, Vector2 posicao, float tamanho, Transform pai)
    {
        var go = new GameObject("Placa " + texto);
        go.transform.SetParent(pai, false);
        go.transform.position = posicao;
        var placa = go.AddComponent<PlacaTexto>();
        placa.texto = texto;
        placa.tamanho = tamanho;
    }
}
#endif
