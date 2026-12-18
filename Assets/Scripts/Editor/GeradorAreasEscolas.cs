#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using G = GeradorVilaPrincipal;

// As duas áreas novas das escolas (pedido do Diogo, 17/12), cada uma com o dojo do
// mestre e o interior dele (os mestres ficam lá dentro):
//
//  - Montanha de Ferro (cena MontanhaFerro), do Tie Shan / Escola do Punho: platô de
//    pedra cercado de paredões (os mesmos da pedreira), com pinheiros em cima; chega-se
//    pela estrada nova que desce da avenida de baixo da vila (saída sul). Pátio de
//    treino com ringue de areia, sacos de pancada, bonecos, pesos e braseiros.
//  - Lago da Lua Azul (cena LagoLuaAzul), do Lan Yue / Escola dos Cinco Elementos:
//    mata de pinheiros e bambus em volta de um lago (dá para pescar), trilha até o
//    Templo do Grande Ciclo; é a nascente do rio da vila. Chega-se pela estrada do rio,
//    que sai da estrada oeste da vila e segue o rio até a borda do mapa; do outro lado a
//    trilha continua com o mesmo rio ao sul dela. (O pórtico solto no meio da vila foi
//    recusado pelo Diogo em 17/12: "um tp do nada".)
//
// Menu: Ferramentas/Vila/Dojos/Montar Areas do Punho e dos Elementos (refaz as duas
// cenas e as duas saídas na vila). O "Montar Loja e Floresta" também chama este, então
// "Refazer Mapas e Conexoes" refaz tudo. Arte: Editor/ArteDojos.cs.
public static class GeradorAreasEscolas
{
    private const string CenaVila = "Assets/Scenes/MainVillage.unity";
    private const string CenaBase = "Assets/Scenes/Mines.unity";
    public const string CenaMontanha = "MontanhaFerro";
    public const string CenaLago = "LagoLuaAzul";
    private const string NomeCenaVila = "MainVillage";

    private const string GrupoSaidaMontanha = "Saida_Montanha_Ferro";
    private const string GrupoSaidaLago = "Saida_Lago_Lua_Azul";

    private const string Escola = ArteInteriorChines.Pasta + "/";
    internal const string LanternaPedra = "Assets/Tiles/Art/Mina Xianxia/Luzes/Lanternas/Lanterna_Pedra.png";
    private static readonly Color CorFogo = new Color(1f, 0.66f, 0.36f);

    private static string Caminho(string cena) => $"Assets/Scenes/{cena}.unity";

    [MenuItem("Ferramentas/Vila/Dojos/Montar Areas do Punho e dos Elementos")]
    public static void MenuMontar()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Dojos", "Saia do modo Play antes de montar.", "Ok");
            return;
        }
        if (!GeradorInteriores.AbrirCena(CenaVila)) return;

        ArteDojos.CriarPrefabs();
        List<TileBase> grama = GeradorEscola.TilesDeGrama();
        MontarSaidasDaVila();
        GeradorInteriores.SalvarCena();
        MontarCenas(grama);
        foreach (string cena in new[] { "MainVillage", "LagoLuaAzul" }) CarinhoNasCenas.Aplicar(cena);
    }

    // As duas cenas (a vila precisa ter sido aberta antes, para a grama).
    internal static void MontarCenas(List<TileBase> grama)
    {
        MontarMontanha();
        MontarLago(grama);
        Debug.Log("[Dojos] Montanha de Ferro e Lago da Lua Azul montados.");
    }

    private static void Preparar(Transform raiz, int semente)
    {
        G.rng = new System.Random(semente);
        G.ocupados = new List<Rect>();
        G.celulasRua = new HashSet<Vector2Int>();
        G.celulasAgua = new HashSet<Vector2Int>();
        G.arvoresColocadas = new List<Vector2>();
        G.tilemapAgua = null;
        G.materialSprites = G.BuscarMaterialSprites();
        G.raiz = raiz;
    }

    // ------------------------------------------------------------------
    // Vila: estrada sul (Montanha) e estrada do rio (Elementos)
    // ------------------------------------------------------------------

    internal static void MontarSaidasDaVila()
    {
        foreach (string nome in new[] { GrupoSaidaMontanha, GrupoSaidaLago })
        {
            GameObject antigo = GameObject.Find(nome);
            if (antigo != null) Object.DestroyImmediate(antigo);
        }
        Preparar(null, 3301);

        // Lê as ruas já pintadas e acrescenta os trechos novos (sem refazer a vila).
        Tilemap ruas = G.BuscarTilemap("Road");
        foreach (Vector3Int c in ruas.cellBounds.allPositionsWithin)
        {
            if (ruas.HasTile(c)) G.celulasRua.Add(new Vector2Int(c.x, c.y));
        }
        G.RetanguloRua(30, -38, 33, -7);      // estrada sul, da avenida de baixo até a borda do mapa
        G.celulasRua.RemoveWhere(c => c.x >= -38 && c.x <= -33 && c.y >= -14 && c.y <= -11);   // chão do portão antigo
        G.RetanguloRua(-60, -2, -33, 1);      // estrada do rio, da estrada oeste até a borda do mapa
        GeradorEscola.LimparVila(Rect.MinMaxRect(28f, -40f, 36f, -6.5f));
        GeradorEscola.LimparVila(Rect.MinMaxRect(-61f, -7.6f, -32.2f, 3.4f));
        G.PintarRuas(ruas, G.CarregarTilesRua());

        var montanha = new GameObject(GrupoSaidaMontanha).transform;
        G.raiz = montanha;
        G.ColocarPoste(new Vector2(28.6f, -32f), montanha);
        G.ColocarPoste(new Vector2(35.4f, -32f), montanha);
        GeradorEscola.Saida(montanha, "Saida para a Montanha de Ferro", new Vector2(32f, -37.6f), new Vector2(5f, 1.4f), CenaMontanha);

        // Estrada do rio: segue para o oeste, rio acima, e sai pela borda do mapa.
        var lago = new GameObject(GrupoSaidaLago).transform;
        G.raiz = lago;
        G.ColocarPoste(new Vector2(-41f, 2.5f), lago);
        G.ColocarPoste(new Vector2(-50f, 2.5f), lago);
        Fogo(Peca(LanternaPedra, new Vector2(-53.2f, 2.4f), lago), 1.2f, 4.5f);
        Fogo(Peca(LanternaPedra, new Vector2(-53.2f, -2.9f), lago), 1.2f, 4.5f);
        GeradorEscola.Saida(lago, "Saida para o Lago da Lua Azul", new Vector2(-54.4f, 0f), new Vector2(1.4f, 5f), CenaLago);

        // Plantas baixas entre a estrada e o rio, e a mata de volta onde ficava o portão.
        foreach (Vector2 p in new[] { new Vector2(-48.6f, -4.2f), new Vector2(-43.4f, -3.4f), new Vector2(-37.6f, -3.8f) })
        {
            G.ColocarSprite(ArteNaturezaChinesa.Azaleia, p, lago, 5, false);
        }
        foreach (Vector2 p in new[] { new Vector2(-50.8f, -3.4f), new Vector2(-46f, -4.6f), new Vector2(-40.4f, -4.4f), new Vector2(-35f, -3.2f) })
        {
            G.ColocarSprite(ArteNaturezaChinesa.Capim, p, lago, 5, false);
        }
        G.ColocarPrefab(ArteNaturezaChinesa.Pinheiro, new Vector2(-38.4f, -9.6f), lago);
        G.ColocarPrefab(ArteNaturezaChinesa.Ameixeira, new Vector2(-35.2f, -11.4f), lago);
        G.ColocarPrefab(ArteNaturezaChinesa.PinheiroJovem, new Vector2(-41f, -12.4f), lago);
        G.ColocarSprite(ArteNaturezaChinesa.PedraJardim, new Vector2(-34.4f, -14.2f), lago, 5, true);
        G.TornarMatoCortavel(lago);
    }

    // ------------------------------------------------------------------
    // Cena nova (cópia da Mines só com a jogadora, a câmera e a HUD)
    // ------------------------------------------------------------------

    private static Scene AbrirCenaNova(string nome, Vector3 inicio)
    {
        string caminho = Caminho(nome);
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(caminho) == null)
        {
            AssetDatabase.CopyAsset(CenaBase, caminho);
        }
        var cenas = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (!cenas.Any(c => c.path == caminho))
        {
            cenas.Add(new EditorBuildSettingsScene(caminho, true));
            EditorBuildSettings.scenes = cenas.ToArray();
        }

        Scene cena = EditorSceneManager.OpenScene(caminho);
        foreach (GameObject obj in cena.GetRootGameObjects())
        {
            string n = obj.name;
            bool manter = n.StartsWith("MCFem") || n.StartsWith("Main Camera") || n.StartsWith("HudsGameplay") ||
                          n.StartsWith("EventSystem") || n.StartsWith("CinemachineCamera");
            if (!manter) Object.DestroyImmediate(obj);
        }

        Player jogadora = Object.FindAnyObjectByType<Player>();
        jogadora.transform.position = inicio;
        Camera cam = Camera.main;
        if (cam != null) cam.transform.position = new Vector3(inicio.x, inicio.y, cam.transform.position.z);
        return cena;
    }

    private static void Salvar(Scene cena)
    {
        ArteBalancoArvores.AnimarObjetosDaCena();
        EditorSceneManager.MarkSceneDirty(cena);
        EditorSceneManager.SaveScene(cena);
    }

    private static Tilemap Mapa(Transform grid, string nome, int ordem, bool colisao)
    {
        Tilemap t = GeradorInteriores.CriarTilemap(grid, nome, ordem, Color.white, colisao);
        if (G.materialSprites != null) t.GetComponent<TilemapRenderer>().sharedMaterial = G.materialSprites;
        return t;
    }

    internal static GameObject Peca(string arquivo, Vector2 pe, Transform pai, bool colisor = true, int ordem = 5)
    {
        if (arquivo.StartsWith(ArteDojos.PastaArte)) AssetDatabase.ImportAsset(arquivo, ImportAssetOptions.ForceUpdate);
        return G.ColocarSprite(arquivo, pe, pai, ordem, colisor);
    }

    internal static void Fogo(GameObject peca, float altura, float raio)
    {
        if (peca == null) return;
        G.CriarLuz(peca.transform, peca.transform.position + new Vector3(0f, altura, 0f), raio, CorFogo, 1f, true);
    }

    private static Vector2 Rnd(float x0, float y0, float x1, float y1) =>
        new Vector2(x0 + (float)G.rng.NextDouble() * (x1 - x0), y0 + (float)G.rng.NextDouble() * (y1 - y0));

    // ------------------------------------------------------------------
    // Montanha de Ferro
    // ------------------------------------------------------------------

    private const int MLarg = 50, MAlt = 66;
    private static readonly Vector2 MDojo = new Vector2(23f, 30f);
    private static readonly Vector2[] MCorredor =
    {
        new Vector2(24.5f, 90f), new Vector2(24f, 62f), new Vector2(30f, 54f), new Vector2(36f, 46f), new Vector2(38f, 37f), new Vector2(37f, 28f),
    };
    private static HashSet<Vector2Int> chaoMontanha;

    private static void MontarMontanha()
    {
        Scene cena = AbrirCenaNova(CenaMontanha, new Vector3(24.5f, 58f, 0f));
        var raiz = new GameObject("Montanha_Gerada").transform;
        Preparar(raiz, 4401);

        // Chão: platô com borda irregular + corredor que desce do norte.
        chaoMontanha = new HashSet<Vector2Int>();
        float ruido = (float)G.rng.NextDouble() * 100f;
        for (int x = 0; x < MLarg; x++)
        {
            for (int y = 0; y < 48; y++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f);
                float d = Mathf.Pow((p.x - 25f) / 21f, 2f) + Mathf.Pow((p.y - 25f) / 18f, 2f);
                if (d < 1f + (Mathf.PerlinNoise(p.x * 0.15f + ruido, p.y * 0.15f) - 0.5f) * 0.45f) chaoMontanha.Add(new Vector2Int(x, y));
            }
        }
        for (int i = 0; i + 1 < MCorredor.Length; i++)
        {
            for (float t = 0f; t <= 1f; t += 0.04f) Disco(chaoMontanha, Vector2.Lerp(MCorredor[i], MCorredor[i + 1], t), 2.7f);
        }
        for (int x = 12; x <= 37; x++) for (int y = 11; y <= 42; y++) chaoMontanha.Add(new Vector2Int(x, y));   // pátio e dojo
        Suavizar(chaoMontanha, 2);

        var grid = new GameObject("Grid Montanha", typeof(Grid));
        grid.transform.SetParent(raiz, false);
        Tilemap fundo = Mapa(grid.transform, "Fundo", -5, false);
        Tilemap paredes = Mapa(grid.transform, "Paredoes", -4, true);
        Tilemap chao = Mapa(grid.transform, "Chao", -3, false);
        ArteCaverna.Pintar(fundo, paredes, chao, (x, y) => chaoMontanha.Contains(new Vector2Int(x, y)), -18, -18, MLarg + 18, MAlt + 18, Vector3Int.zero);

        GeradorEscola.Saida(raiz, "Saida para a Vila", new Vector2(24.4f, 65.6f), new Vector2(6f, 1.2f), NomeCenaVila);

        // Dojo do Punho e o interior (o Tie Shan fica lá dentro).
        GameObject dojo = G.ColocarPrefab(ArteDojos.Corpo, MDojo, raiz);
        if (dojo != null) dojo.name = "Dojo_Corpo";
        GeradorInteriores.Montar(ArteDojos.Interior("Punho", new Vector2Int(300, 300),
            ArteDojos.PortaFora(ArteDojos.Corpo, MDojo), ArteDojos.ChegadaFora(ArteDojos.Corpo, MDojo)));

        // Pátio de treino.
        var patio = new GameObject("Patio de Treino").transform;
        patio.SetParent(raiz, false);
        Peca(ArteDojos.Peca("Punho_Ringue"), new Vector2(23f, 17.2f), patio, false, -2);
        Peca(ArteDojos.Peca("Punho_Saco_Pancada"), new Vector2(14.4f, 22.6f), patio);
        Peca(ArteDojos.Peca("Punho_Saco_Pancada"), new Vector2(14.4f, 18.2f), patio);
        Peca(Escola + "Escola_Boneco_Treino.png", new Vector2(31.4f, 22.4f), patio);
        Peca(Escola + "Escola_Boneco_Treino.png", new Vector2(32.6f, 18.6f), patio);
        Peca(ArteDojos.Peca("Punho_Pesos_Pedra"), new Vector2(17.4f, 14.2f), patio);
        Peca(ArteDojos.Peca("Punho_Tina_Ervas"), new Vector2(31f, 14f), patio);
        Peca(ArteDojos.Peca("Punho_Suporte_Armas"), new Vector2(12.8f, 27.4f), patio);
        Peca(Escola + "Escola_Tambor.png", new Vector2(33.4f, 27.2f), patio);
        Fogo(Peca(ArteDojos.Peca("Punho_Braseiro"), new Vector2(17.4f, 28.2f), patio), 1.3f, 4f);
        Fogo(Peca(ArteDojos.Peca("Punho_Braseiro"), new Vector2(28.6f, 28.2f), patio), 1.3f, 4f);

        // Lanternas de pedra ao longo do corredor.
        foreach (Vector2 p in new[] { new Vector2(22f, 58f), new Vector2(27.4f, 52.6f), new Vector2(33.4f, 44.2f), new Vector2(40.4f, 33.6f) })
        {
            if (!chaoMontanha.Contains(Vector2Int.FloorToInt(p))) continue;
            Fogo(Peca(LanternaPedra, p, raiz), 1.2f, 4.5f);
        }

        PlantarMontanha(raiz);
        G.TornarMatoCortavel(raiz);
        Salvar(cena);
    }

    // Pinheiros em cima dos paredões (perto da borda do platô) e pedrinhas/capim no chão.
    private static void PlantarMontanha(Transform raiz)
    {
        var mata = new GameObject("Natureza").transform;
        mata.SetParent(raiz, false);
        var plantados = new List<Vector2>();
        string[] arvores = { ArteNaturezaChinesa.Pinheiro, ArteNaturezaChinesa.Pinheiro, ArteNaturezaChinesa.PinheiroJovem };
        for (int i = 0; i < 2400; i++)
        {
            Vector2 p = Rnd(-14f, -14f, MLarg + 14f, MAlt + 10f);
            Vector2Int c = Vector2Int.FloorToInt(p);
            int dist = DistanciaAoChao(c, 7);
            if (dist < 3 || dist > 7) continue;   // nem colado na borda, nem longe demais (ninguém vê)
            if (plantados.Any(o => (o - p).sqrMagnitude < 3.4f * 3.4f)) continue;
            plantados.Add(p);
            G.ColocarPrefab(arvores[G.rng.Next(arvores.Length)], p, mata);
        }

        Rect patio = Rect.MinMaxRect(10f, 11f, 39f, 42f);
        string[] miudos = { ArteNaturezaChinesa.Pedrinhas, ArteNaturezaChinesa.Capim, ArteNaturezaChinesa.Pedrinhas, ArteNaturezaChinesa.PedraJardim };
        for (int i = 0, postos = 0; i < 600 && postos < 46; i++)
        {
            Vector2 p = Rnd(1f, 1f, MLarg - 1f, MAlt - 1f);
            Vector2Int c = Vector2Int.FloorToInt(p);
            if (!chaoMontanha.Contains(c) || patio.Contains(p) || PertoDoCorredor(p, 2.2f)) continue;
            if (DistanciaAoChao(c + Vector2Int.up * 2, 1) > 0) continue;   // longe do paredão (as faces sobem 2 células)
            G.ColocarSprite(miudos[G.rng.Next(miudos.Length)], p, mata, 5, false);
            postos++;
        }
    }

    // 0 = célula de chão; senão a menor distância (até "max") a uma célula de chão.
    private static int DistanciaAoChao(Vector2Int c, int max)
    {
        if (chaoMontanha.Contains(c)) return 0;
        for (int r = 1; r <= max; r++)
        {
            for (int dx = -r; dx <= r; dx++)
            {
                for (int dy = -r; dy <= r; dy++)
                {
                    if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) == r && chaoMontanha.Contains(new Vector2Int(c.x + dx, c.y + dy))) return r;
                }
            }
        }
        return max + 1;
    }

    private static bool PertoDoCorredor(Vector2 p, float distancia)
    {
        for (int i = 0; i + 1 < MCorredor.Length; i++)
        {
            Vector2 a = MCorredor[i], b = MCorredor[i + 1];
            float t = Mathf.Clamp01(Vector2.Dot(p - a, b - a) / (b - a).sqrMagnitude);
            if (Vector2.Distance(p, a + (b - a) * t) < distancia + 2.7f) return true;
        }
        return false;
    }

    private static void Disco(HashSet<Vector2Int> celulas, Vector2 centro, float raio)
    {
        int r = Mathf.CeilToInt(raio);
        for (int x = -r; x <= r; x++)
        {
            for (int y = -r; y <= r; y++)
            {
                if (x * x + y * y <= raio * raio) celulas.Add(new Vector2Int(Mathf.RoundToInt(centro.x) + x, Mathf.RoundToInt(centro.y) + y));
            }
        }
    }

    // Tira pontas soltas e tapa buracos (as peças do paredão precisam de bordas limpas).
    private static void Suavizar(HashSet<Vector2Int> celulas, int passadas)
    {
        for (int k = 0; k < passadas; k++)
        {
            var candidatos = new HashSet<Vector2Int>();
            foreach (Vector2Int c in celulas)
            {
                for (int dx = -1; dx <= 1; dx++) for (int dy = -1; dy <= 1; dy++) candidatos.Add(new Vector2Int(c.x + dx, c.y + dy));
            }
            var tirar = new List<Vector2Int>();
            var por = new List<Vector2Int>();
            foreach (Vector2Int c in candidatos)
            {
                int n = 0;
                foreach (Vector2Int d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                {
                    if (celulas.Contains(c + d)) n++;
                }
                bool tem = celulas.Contains(c);
                if (tem && n <= 1) tirar.Add(c);
                else if (!tem && n >= 3) por.Add(c);
            }
            foreach (Vector2Int c in tirar) celulas.Remove(c);
            foreach (Vector2Int c in por) celulas.Add(c);
        }
    }

    // ------------------------------------------------------------------
    // Lago da Lua Azul
    // ------------------------------------------------------------------

    private const int LLarg = 56, LAlt = 62, LMargem = 28;
    private static readonly Vector2 LTemplo = new Vector2(34f, 41f);
    // Entra pelo leste (a estrada do rio da vila) e sobe até a praça do templo.
    private static readonly Vector2[] LTrilha =
    {
        new Vector2(LLarg + LMargem, 18f), new Vector2(50f, 18f), new Vector2(42f, 19f), new Vector2(35f, 23.5f), new Vector2(33.5f, 32f),
    };

    private static void MontarLago(List<TileBase> grama)
    {
        Scene cena = AbrirCenaNova(CenaLago, new Vector3(50f, 19f, 0f));
        var raiz = new GameObject("Lago_Gerado").transform;
        Preparar(raiz, 5501);

        var grid = new GameObject("Grid Lago", typeof(Grid));
        grid.transform.SetParent(raiz, false);
        Tilemap chao = Mapa(grid.transform, "Grama", -5, false);
        Tilemap agua = Mapa(grid.transform, "Water", -4, true);
        Tilemap trilha = Mapa(grid.transform, "Trilha", -3, false);

        for (int x = -LMargem; x < LLarg + LMargem; x++)
        {
            for (int y = -LMargem; y < LAlt + LMargem; y++)
            {
                chao.SetTile(new Vector3Int(x, y, 0), grama[G.rng.Next(4) == 0 ? G.rng.Next(grama.Count) : 0]);
            }
        }

        // Trilha sinuosa e a praça na frente do templo.
        for (int i = 0; i + 1 < LTrilha.Length; i++)
        {
            for (float t = 0f; t <= 1f; t += 0.01f) Disco(G.celulasRua, Vector2.Lerp(LTrilha[i], LTrilha[i + 1], t), 2f);
        }
        G.RetanguloRua(27, 31, 41, 40);
        for (float x = 18f; x <= 27f; x += 0.5f) Disco(G.celulasRua, new Vector2(x, 35f), 1.5f);   // caminho do mirante
        G.PintarRuas(trilha, G.CarregarTilesRua());

        // O lago, a oeste da trilha: uma lua crescente (daí o nome). O vão da lua é uma
        // ponta de terra ligada à praça, com o mirante.
        float ruido = (float)G.rng.NextDouble() * 100f;
        Vector2 lua = new Vector2(14.5f, 31.5f), vao = new Vector2(20.5f, 35.5f);
        for (int x = 0; x < 28; x++)
        {
            for (int y = 12; y < 50; y++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f);
                float borda = (Mathf.PerlinNoise(p.x * 0.25f + ruido, p.y * 0.25f) - 0.5f) * 1.6f;
                if (Vector2.Distance(p, lua) < 12.5f + borda && Vector2.Distance(p, vao) > 8.2f - borda) G.celulasAgua.Add(new Vector2Int(x, y));
            }
        }
        // O rio que nasce no lago e desce para a vila, ao sul da trilha.
        G.Rio(new[]
        {
            new Vector2(17f, 21f), new Vector2(24f, 14f), new Vector2(33f, 11f), new Vector2(43f, 12f),
            new Vector2(54f, 10f), new Vector2(66f, 11f), new Vector2(LLarg + LMargem + 2f, 10f),
        }, 1.9f, ruido);
        G.SuavizarAgua(2);
        G.celulasAgua.RemoveWhere(c => G.PertoDeRua(c, 1) || c.x < 1 || c.x >= LLarg + LMargem);
        G.tilemapAgua = agua;
        G.PintarAgua(agua);

        // Templo do Grande Ciclo e o interior (o Lan Yue fica lá dentro).
        GameObject templo = G.ColocarPrefab(ArteDojos.Elementos, LTemplo, raiz);
        if (templo != null) templo.name = "Dojo_Elementos";
        GeradorInteriores.Montar(ArteDojos.Interior("Elementos", new Vector2Int(300, 300),
            ArteDojos.PortaFora(ArteDojos.Elementos, LTemplo), ArteDojos.ChegadaFora(ArteDojos.Elementos, LTemplo)));

        // Praça: pedestal da terra, lanternas de pedra nos degraus e o incensário.
        var praca = new GameObject("Praca do Templo").transform;
        praca.SetParent(raiz, false);
        GameObject terra = Peca(ArteDojos.Peca("Elem_Pedestal_Terra"), new Vector2(28.8f, 35f), praca);
        if (terra != null) G.CriarLuz(terra.transform, terra.transform.position + new Vector3(0f, 2f, 0f), 3f, new Color(1f, 0.85f, 0.45f), 0.9f, false);
        Fogo(Peca(LanternaPedra, new Vector2(29.6f, 39.4f), praca), 1.2f, 4.5f);
        Fogo(Peca(LanternaPedra, new Vector2(38.2f, 39.4f), praca), 1.2f, 4.5f);
        Sprite[] incenso = GeradorEscola.Quadros(n => ArteEscola.Arquivo($"Incensario_{n}"), ArteEscola.QuadrosIncenso);
        GameObject incensario = G.CriarObjetoSprite("Incensario", incenso[0], new Vector2(38.8f, 34.4f), praca, 5, true);
        incensario.AddComponent<AnimacaoSprite>().Configurar(incenso, 4f);
        foreach (Vector2 p in new[] { new Vector2(51f, 21.4f), new Vector2(43f, 22.6f), new Vector2(30.6f, 25.4f) })
        {
            G.ColocarPoste(p, raiz);
        }

        // Mirante no vão da lua: ameixeira, pedra e lanternas olhando para a água.
        Fogo(Peca(LanternaPedra, new Vector2(17f, 38.2f), raiz), 1.2f, 4.5f);
        Fogo(Peca(LanternaPedra, new Vector2(17f, 31.8f), raiz), 1.2f, 4.5f);
        G.ColocarPrefab(ArteNaturezaChinesa.Ameixeira, new Vector2(21f, 38.6f), raiz);
        G.ColocarSprite(ArteNaturezaChinesa.PedraJardim, new Vector2(21.4f, 31.6f), raiz, 5, true);

        MontarLimitesLago(raiz);
        GeradorEscola.Saida(raiz, "Saida para a Vila", new Vector2(LLarg - 1.2f, 18.5f), new Vector2(1.4f, 6f), NomeCenaVila);
        PlantarLago(raiz);
        G.TornarMatoCortavel(raiz);
        Salvar(cena);
    }

    private static void MontarLimitesLago(Transform raiz)
    {
        var grupo = new GameObject("Limites").transform;
        grupo.SetParent(raiz, false);
        float altura = LAlt + 6f;
        GeradorEscola.Caixa(grupo, "Oeste", new Vector2(-1.5f, altura / 2f - 4f), new Vector2(3f, altura + 8f));
        GeradorEscola.Caixa(grupo, "Leste", new Vector2(LLarg + 1.5f, altura / 2f - 4f), new Vector2(3f, altura + 8f));
        GeradorEscola.Caixa(grupo, "Sul", new Vector2(LLarg / 2f, -3.2f), new Vector2(LLarg + 6f, 1.6f));
        GeradorEscola.Caixa(grupo, "Norte", new Vector2(LLarg / 2f, LAlt + 1.2f), new Vector2(LLarg + 6f, 1.6f));
    }

    private static bool PertoDaAgua(Vector2 p, int distancia)
    {
        Vector2Int c = Vector2Int.FloorToInt(p);
        for (int x = -distancia; x <= distancia; x++)
        {
            for (int y = -distancia; y <= distancia; y++)
            {
                if (G.celulasAgua.Contains(new Vector2Int(c.x + x, c.y + y))) return true;
            }
        }
        return false;
    }

    // Pinheiros, bambus e algumas ameixeiras em volta; capim e bambu baixo na margem.
    private static void PlantarLago(Transform raiz)
    {
        var mata = new GameObject("Mata").transform;
        mata.SetParent(raiz, false);
        var plantadas = new List<Vector2>();
        string[] arvores =
        {
            ArteNaturezaChinesa.Pinheiro, ArteNaturezaChinesa.Pinheiro, ArteNaturezaChinesa.PinheiroJovem,
            ArteNaturezaChinesa.Bambuzal, ArteNaturezaChinesa.Bambuzal, ArteNaturezaChinesa.Ameixeira,
        };
        Rect templo = Rect.MinMaxRect(25f, 29f, 44f, 58f), mirante = Rect.MinMaxRect(13f, 29f, 26f, 41f);

        bool Livre(Vector2 p) =>
            !templo.Contains(p) && !mirante.Contains(p) && !G.PertoDeRua(Vector2Int.FloorToInt(p), 3) && !PertoDaAgua(p, 2) && !PertoDaAgua(p + Vector2.up * 3f, 1);

        void Plantar(Vector2 p, float distancia)
        {
            if (!Livre(p) || plantadas.Any(o => (o - p).sqrMagnitude < distancia * distancia)) return;
            plantadas.Add(p);
            G.ColocarPrefab(arvores[G.rng.Next(arvores.Length)], p, mata);
        }

        // Paredes de mata nas laterais, depois o miolo e o lado de fora (a câmera não vê o vazio).
        for (float y = -6f; y < LAlt + 4f; y += 2.1f)
        {
            Plantar(new Vector2(-1.5f + (float)G.rng.NextDouble() * 3.2f, y), 2.2f);
            Plantar(new Vector2(LLarg - 1.6f + (float)G.rng.NextDouble() * 3.4f, y), 2.2f);
        }
        for (int i = 0; i < 1800; i++)
        {
            Vector2 p = Rnd(-LMargem, -LMargem, LLarg + LMargem, LAlt + LMargem);
            bool dentro = p.x > 0f && p.x < LLarg && p.y > 0f && p.y < LAlt;
            Plantar(p, dentro ? 3.2f : 4.2f);
        }

        // Margem do lago: capim e bambu baixo (cortáveis), pedras e azaleias.
        string[] margem = { ArteNaturezaChinesa.Capim, ArteNaturezaChinesa.BambuBaixo, ArteNaturezaChinesa.PedraJardim, ArteNaturezaChinesa.Azaleia };
        for (int i = 0, postos = 0; i < 900 && postos < 40; i++)
        {
            Vector2 p = Rnd(0f, 10f, 30f, 52f);
            if (!PertoDaAgua(p, 1) || PertoDaAgua(p, 0) || PertoDaAgua(p + Vector2.down * 0.5f, 0) || G.PertoDeRua(Vector2Int.FloorToInt(p), 1)) continue;
            if (plantadas.Any(o => (o - p).sqrMagnitude < 2.2f)) continue;
            G.ColocarSprite(margem[G.rng.Next(margem.Length)], p, mata, 5, false);
            postos++;
        }
    }
}
#endif
