#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

// Transforma a cena Mines numa pedreira a céu aberto: uma cava cercada por
// paredões de rocha, com o portão ancestral que leva à masmorra no paredão
// norte, acampamento dos mineiros perto da saída para a fazenda e grupos de
// rochas para minerar nas laterais.
//
// Menu: Ferramentas/Pedreira/Gerar Pedreira (com a cena Mines aberta, fora do
// Play). Mantém a jogadora, a câmera, o HUD e a saída para a fazenda; o resto
// do mapa antigo é substituído. Rodar de novo refaz tudo igual (mesma seed).
public static class GeradorPedreira
{
    private const string CenaMina = "Assets/Scenes/Mines.unity";
    private const string NomeGrupo = "Pedreira_Gerada";
    private const string NomeGrid = "Grid Pedreira";
    private const string NomeSelo = "Selo da Masmorra";
    private const int Semente = 1101;

    private const int Largura = 60;
    private const int Altura = 44;
    private const int MargemRocha = 14;

    // Célula do mapa onde a jogadora nasce (o mapa é posicionado em volta dela).
    private static readonly Vector2Int Nascimento = new Vector2Int(30, 8);
    private static readonly Vector2Int Portao = new Vector2Int(30, 38);

    private const string ArteMina = "Assets/Tiles/Art/Mina Xianxia";
    private const string Props = "Assets/Tiles/Art/Props/";
    private const string PrefabPedra = ArteNaturezaChinesa.Rocha;
    private const string PrefabPoste = ArteNaturezaChinesa.Poste;
    private const string PrefabPlaca = ArteNaturezaChinesa.Placa;

    private static System.Random rng;
    private static MapaMasmorra mapa;
    private static Vector2Int origem;          // célula do mundo que corresponde à célula (0,0) do mapa
    private static HashSet<Vector2Int> ocupado;
    private static HashSet<Vector2Int> caminho;
    private static Transform raiz;
    private static Material material;

    [MenuItem("Ferramentas/Pedreira/Gerar Pedreira")]
    public static void Gerar()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Pedreira", "Saia do modo Play antes de gerar.", "Ok");
            return;
        }

        Scene cena = SceneManager.GetActiveScene();
        if (cena.path != CenaMina)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }
            cena = EditorSceneManager.OpenScene(CenaMina);
        }

        Player jogadora = Object.FindAnyObjectByType<Player>();
        if (jogadora == null)
        {
            EditorUtility.DisplayDialog("Pedreira", "Não achei a jogadora (MCFem) na cena Mines.", "Ok");
            return;
        }

        LimparMapaAntigo(cena);

        rng = new System.Random(Semente);
        ocupado = new HashSet<Vector2Int>();
        material = ConfigurarCenaMasmorra.MaterialDosSprites();

        Vector3 pe = jogadora.transform.position;
        origem = new Vector2Int(Mathf.FloorToInt(pe.x) - Nascimento.x, Mathf.FloorToInt(pe.y) - Nascimento.y);

        DesenharCava();
        PintarTilemaps();

        raiz = new GameObject(NomeGrupo).transform;
        MontarPortao();
        MontarAcampamento();
        MontarDeposito();
        MontarZonasDeMineracao();
        EspalharDetalhes();
        // Sem inimigos: a pedreira é uma área tranquila de mineração.

        EditorSceneManager.MarkSceneDirty(cena);
        EditorSceneManager.SaveScene(cena);
        Debug.Log("[Pedreira] Pedreira gerada e cena Mines salva.");
    }

    // ------------------------------------------------------------------
    // Limpeza
    // ------------------------------------------------------------------

    private static void LimparMapaAntigo(Scene cena)
    {
        foreach (GameObject obj in cena.GetRootGameObjects())
        {
            string n = obj.name;
            bool manter = n.StartsWith("MCFem") || n.StartsWith("Main Camera") || n.StartsWith("HudsGameplay") ||
                          n.StartsWith("Exit") || n.StartsWith("EventSystem") || n.StartsWith("CinemachineCamera");
            if (!manter)
            {
                Object.DestroyImmediate(obj);
            }
        }
    }

    // ------------------------------------------------------------------
    // Forma da cava
    // ------------------------------------------------------------------

    private static void DesenharCava()
    {
        mapa = new MapaMasmorra(Largura, Altura);
        float ruido = (float)rng.NextDouble() * 100f;

        for (int x = 1; x < Largura - 1; x++)
        {
            for (int y = 1; y < Altura - 1; y++)
            {
                // Elipse grande com a borda irregular (paredão natural).
                float dx = (x + 0.5f - 30f) / 27f;
                float dy = (y + 0.5f - 24f) / 16f;
                float borda = (Mathf.PerlinNoise(x * 0.15f + ruido, y * 0.15f) - 0.5f) * 0.35f;
                if (dx * dx + dy * dy < 1f + borda)
                {
                    mapa.Chao[x, y] = true;
                }
            }
        }

        // Rampa de acesso ao sul (de onde a jogadora chega da fazenda).
        for (int x = 26; x <= 34; x++)
        {
            for (int y = 0; y <= 12; y++)
            {
                mapa.Chao[x, y] = true;
            }
        }

        Suavizar(2);

        // Nicho no paredão norte para o portão da masmorra: chão até a linha
        // do selo e paredão logo acima (onde fica a boca do túnel).
        for (int x = 25; x <= 35; x++)
        {
            for (int y = 32; y < Altura - 1; y++)
            {
                mapa.Chao[x, y] = y <= Portao.y + 1;
            }
        }

        ManterMaiorRegiao();

        // Caminho livre da chegada até o portão (nada é colocado em cima).
        int[,] dist = AnalisadorMapa.Distancias(mapa, Nascimento);
        caminho = new HashSet<Vector2Int>();
        Vector2Int c = Portao;
        int guarda = Largura * Altura;
        while (dist[c.x, c.y] > 0 && guarda-- > 0)
        {
            for (int ox = -2; ox <= 2; ox++)
            {
                for (int oy = -1; oy <= 2; oy++)
                {
                    caminho.Add(new Vector2Int(c.x + ox, c.y + oy));
                }
            }

            foreach (Vector2Int d in new[] { Vector2Int.down, Vector2Int.left, Vector2Int.right, Vector2Int.up })
            {
                Vector2Int n = c + d;
                if (mapa.EhChao(n) && dist[n.x, n.y] == dist[c.x, c.y] - 1)
                {
                    c = n;
                    break;
                }
            }
        }

        // A rampa sul também fica livre (saída para a fazenda).
        for (int x = 27; x <= 33; x++)
        {
            for (int y = 0; y <= 10; y++)
            {
                caminho.Add(new Vector2Int(x, y));
            }
        }
    }

    private static void Suavizar(int passadas)
    {
        for (int k = 0; k < passadas; k++)
        {
            var novo = (bool[,])mapa.Chao.Clone();
            for (int x = 1; x < Largura - 1; x++)
            {
                for (int y = 1; y < Altura - 1; y++)
                {
                    int paredes = mapa.ParedesVizinhas8(x, y);
                    if (paredes >= 5) novo[x, y] = false;
                    else if (paredes <= 2) novo[x, y] = true;
                }
            }
            for (int x = 1; x < Largura - 1; x++)
            {
                for (int y = 1; y < Altura - 1; y++)
                {
                    mapa.Chao[x, y] = novo[x, y];
                }
            }
        }

        // A rampa sul precisa continuar aberta até a borda do mapa.
        for (int x = 26; x <= 34; x++)
        {
            mapa.Chao[x, 0] = true;
        }
    }

    private static void ManterMaiorRegiao()
    {
        List<List<Vector2Int>> regioes = AnalisadorMapa.Regioes(mapa);
        regioes.Sort((a, b) => b.Count.CompareTo(a.Count));
        for (int i = 1; i < regioes.Count; i++)
        {
            foreach (Vector2Int c in regioes[i])
            {
                mapa.Chao[c.x, c.y] = false;
            }
        }
    }

    // ------------------------------------------------------------------
    // Tilemaps
    // ------------------------------------------------------------------

    private static void PintarTilemaps()
    {
        var grid = new GameObject(NomeGrid, typeof(Grid));
        Tilemap fundo = CriarTilemap(grid.transform, "Fundo", -3, new Color(0.42f, 0.4f, 0.43f), false);
        Tilemap paredes = CriarTilemap(grid.transform, "Paredoes", -2, new Color(0.78f, 0.74f, 0.7f), true);
        Tilemap chao = CriarTilemap(grid.transform, "Chao", -1, Color.white, false);
        Tilemap lajes = CriarTilemap(grid.transform, "Lajes", 0, new Color(0.92f, 0.9f, 0.86f), false);
        Tilemap tunel = CriarTilemap(grid.transform, "Boca do Tunel", 1, new Color(0.06f, 0.05f, 0.08f), false);

        TileBase rocha = ConfigurarCenaMasmorra.CriarTileRocha();
        Object[] tilesChao = ConfigurarCenaMasmorra.TilesDoChao();
        int[] variacoes = { 48, 49, 50, 54, 55, 56 };

        for (int x = -MargemRocha; x < Largura + MargemRocha; x++)
        {
            for (int y = -MargemRocha; y < Altura + MargemRocha; y++)
            {
                var celula = new Vector3Int(origem.x + x, origem.y + y, 0);
                fundo.SetTile(celula, rocha);

                // Boca do túnel da masmorra: paredão escuro logo atrás do selo.
                if (Mathf.Abs(x - Portao.x) <= 1 && y >= Portao.y + 2 && y <= Portao.y + 3)
                {
                    tunel.SetTile(celula, rocha);
                }

                // Abaixo da rampa sul o chão continua (caminho para a fazenda).
                bool chaoAqui = mapa.EhChao(x, y) || (y < 0 && x >= 26 && x <= 34);
                if (!chaoAqui)
                {
                    paredes.SetTile(celula, rocha);
                    continue;
                }

                int indice = AutotileBlob.Indice((a, b) => mapa.EhChao(a, b) || (b < 0 && a >= 26 && a <= 34), x, y);
                if (EhLaje(x, y))
                {
                    // Praça de lajes antigas diante do portão.
                    lajes.SetTile(celula, rocha);
                }
                if (indice == AutotileBlob.IndiceMiolo && rng.NextDouble() < 0.15)
                {
                    indice = variacoes[rng.Next(variacoes.Length)];
                }
                if (indice < tilesChao.Length && tilesChao[indice] is TileBase tile)
                {
                    chao.SetTile(celula, tile);
                }
            }
        }
    }

    private static bool EhLaje(int x, int y)
    {
        return mapa.EhChao(x, y) && Mathf.Abs(x - Portao.x) <= 4 && y >= Portao.y - 5 && y <= Portao.y + 1;
    }

    private static Tilemap CriarTilemap(Transform grid, string nome, int ordem, Color cor, bool colisao)
    {
        var go = new GameObject(nome, typeof(Tilemap), typeof(TilemapRenderer));
        go.transform.SetParent(grid, false);
        Tilemap tilemap = go.GetComponent<Tilemap>();
        tilemap.color = cor;
        go.GetComponent<TilemapRenderer>().sortingOrder = ordem;

        if (colisao)
        {
            go.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Static;
            var tiles = go.AddComponent<TilemapCollider2D>();
            // Uma caixa por tile (sem CompositeCollider2D): pintado no editor, o
            // composite não segurava a jogadora em jogo. Caixas sempre seguram.
            tiles.compositeOperation = Collider2D.CompositeOperation.None;
        }

        return tilemap;
    }

    // ------------------------------------------------------------------
    // Pontos de interesse
    // ------------------------------------------------------------------

    // Portão ancestral selado no paredão norte: selo que leva à masmorra,
    // lanternas de pedra, pilares entalhados e pedras com talismã.
    private static void MontarPortao()
    {
        Transform grupo = CriarGrupo("Portao da Masmorra");

        GameObject selo = CriarSprite(Desenho(ArteMina + "/Passagens/Selo_Descida.png"), Portao, 5, false, null);
        selo.name = NomeSelo;
        selo.transform.SetParent(null, true); // na raiz, como o menu da masmorra espera
        var gatilho = selo.AddComponent<BoxCollider2D>();
        gatilho.isTrigger = true;
        gatilho.size = new Vector2(1.8f, 1.8f);
        gatilho.offset = new Vector2(0f, 0.4f);
        selo.AddComponent<PassagemMasmorra>().CenaDestino = "Masmorra";
        AdicionarLuz(selo.transform, new Color(0.45f, 0.75f, 1f), 6f, 1.3f, false);
        Reservar(Portao, 2);

        Sprite lanterna = Desenho(ArteMina + "/Luzes/Lanternas/Lanterna_Pedra.png");
        foreach (int lado in new[] { -3, 3 })
        {
            GameObject l = CriarSprite(lanterna, Portao + new Vector2Int(lado, 0), 5, true, grupo);
            AdicionarLuz(l.transform, new Color(1f, 0.75f, 0.45f), 4f, 1f, false);
        }

        Sprite pilar = Desenho(ArteMina + "/Solidos/Ruinas/Pilar_Entalhado.png");
        CriarSprite(pilar, Portao + new Vector2Int(-5, 1), 5, true, grupo);
        CriarSprite(pilar, Portao + new Vector2Int(5, 1), 5, true, grupo);
        CriarSprite(Desenho(ArteMina + "/Solidos/Ruinas/Rocha_Talisma_Dourado.png"), Portao + new Vector2Int(-6, -2), 5, true, grupo);
        CriarSprite(Desenho(ArteMina + "/Solidos/Ruinas/Rocha_Talisma_Vermelho.png"), Portao + new Vector2Int(6, -2), 5, true, grupo);

        GameObject placa = InstanciarPrefab(PrefabPlaca, Portao + new Vector2Int(-3, -4), grupo);
        if (placa != null) placa.name = "Placa da Masmorra";
    }

    // Acampamento dos mineiros, logo à esquerda da chegada.
    private static void MontarAcampamento()
    {
        Transform grupo = CriarGrupo("Acampamento dos Mineiros");
        var centro = new Vector2Int(19, 13);

        Sprite[] fogo = QuadrosFogueira();
        if (fogo.Length > 0)
        {
            GameObject fogueira = CriarSprite(fogo[0], centro, 5, true, grupo);
            fogueira.name = "Fogueira";
            fogueira.AddComponent<AnimacaoSprite>().Configurar(fogo, 10f);
            AdicionarLuz(fogueira.transform, new Color(1f, 0.6f, 0.3f), 6f, 1.1f, true);
        }

        CriarSprite(Desenho(Props + "Chines_Tronco_Assento.png"), centro + new Vector2Int(-3, 0), 5, true, grupo);
        CriarSprite(Desenho(Props + "Chines_Tronco_Assento.png"), centro + new Vector2Int(3, 0), 5, true, grupo);
        CriarSprite(Desenho(Props + "Chines_Tronco_Assento.png"), centro + new Vector2Int(0, 3), 5, true, grupo);

        CriarSprite(Desenho(Props + "Chines_Mesa_Pedra.png"), centro + new Vector2Int(-6, 4), 5, true, grupo);
        CriarSprite(Desenho(Props + "Chines_Cesto_Bambu.png"), centro + new Vector2Int(-6, 3), 5, false, grupo);
        CriarSprite(Desenho(Props + "Chines_Saco_Arroz.png"), centro + new Vector2Int(-8, 3), 5, true, grupo);
        CriarSprite(Desenho(Props + "Chines_Tonel.png"), centro + new Vector2Int(-9, 5), 5, true, grupo);

        InstanciarPrefab(PrefabPoste, new Vector2Int(25, 11), grupo, true);
        InstanciarPrefab(PrefabPoste, new Vector2Int(35, 11), grupo, true);
        InstanciarPrefab(PrefabPoste, new Vector2Int(25, 30), grupo, true);
        InstanciarPrefab(PrefabPoste, new Vector2Int(35, 30), grupo, true);
    }

    // Depósito de caixas e barris à direita da chegada.
    private static void MontarDeposito()
    {
        Transform grupo = CriarGrupo("Deposito");
        var centro = new Vector2Int(41, 13);

        CriarSprite(Desenho(Props + "Chines_Caixote.png"), centro, 5, true, grupo);
        CriarSprite(Desenho(Props + "Chines_Caixote.png"), centro + new Vector2Int(2, 0), 5, true, grupo);
        CriarSprite(Desenho(Props + "Chines_Caixote_Aberto.png"), centro + new Vector2Int(1, 2), 5, true, grupo);
        CriarSprite(Desenho(Props + "Chines_Tonel.png"), centro + new Vector2Int(4, 1), 5, true, grupo);
        CriarSprite(Desenho(Props + "Chines_Tonel.png"), centro + new Vector2Int(-2, 1), 5, true, grupo);
        CriarSprite(Desenho(Props + "Chines_Saco_Arroz.png"), centro + new Vector2Int(3, 3), 5, true, grupo);
    }

    // Grupos de rochas para minerar nas laterais da cava.
    private static void MontarZonasDeMineracao()
    {
        Transform grupo = CriarGrupo("Rochas Mineraveis");
        // Na pedreira só há pedra comum; os minérios especiais ficam na masmorra.
        var desenhos = new List<Sprite> { null };

        Vector2Int[] centros =
        {
            new Vector2Int(9, 22), new Vector2Int(12, 31), new Vector2Int(17, 24),
            new Vector2Int(43, 22), new Vector2Int(48, 30), new Vector2Int(52, 21),
            new Vector2Int(22, 34), new Vector2Int(39, 33),
        };

        foreach (Vector2Int centro in centros)
        {
            int quantidade = 5 + rng.Next(4);
            for (int i = 0, colocadas = 0; i < 60 && colocadas < quantidade; i++)
            {
                var c = centro + new Vector2Int(rng.Next(-4, 5), rng.Next(-3, 4));
                if (!PodeColocar(c))
                {
                    continue;
                }

                GameObject pedra = InstanciarPrefab(PrefabPedra, c, grupo);
                if (pedra == null)
                {
                    return;
                }

                Sprite desenho = desenhos[rng.Next(desenhos.Count)];
                GerenciadorMasmorra.PrepararMinerio(pedra, desenho);
                if (desenho != null)
                {
                    PosicionarNaBase(pedra, desenho, c);
                    pedra.name = desenho.name;
                }
                ocupado.Add(c); ocupado.Add(c + Vector2Int.left); ocupado.Add(c + Vector2Int.right); ocupado.Add(c + Vector2Int.up);
                colocadas++;
            }
        }
    }

    // Pedrinhas soltas e tufos de mato nas bordas, sem colisão.
    private static void EspalharDetalhes()
    {
        Transform grupo = CriarGrupo("Detalhes");
        string[] pedrinhas =
        {
            ArteNaturezaChinesa.Pedrinhas, ArteNaturezaChinesa.Capim,
            ArteNaturezaChinesa.Pedrinhas, ArteNaturezaChinesa.Capim,
            ArteNaturezaChinesa.PedraJardim,
        };

        for (int i = 0; i < 70; i++)
        {
            var c = new Vector2Int(rng.Next(1, Largura - 1), rng.Next(1, Altura - 1));
            if (!mapa.EhChao(c) || ocupado.Contains(c) || caminho.Contains(c) || mapa.ParedesVizinhas8(c.x, c.y) == 0)
            {
                continue;
            }

            CriarSprite(Desenho(pedrinhas[rng.Next(pedrinhas.Length)]), c, 3, false, grupo);
            ocupado.Add(c);
        }
    }

    // ------------------------------------------------------------------
    // Auxiliares
    // ------------------------------------------------------------------

    private static bool PodeColocar(Vector2Int c)
    {
        return ConstrutorAndar.Cabe(mapa, c) && !caminho.Contains(c) && !ocupado.Contains(c) &&
               !ocupado.Contains(c + Vector2Int.left) && !ocupado.Contains(c + Vector2Int.right);
    }

    private static void Reservar(Vector2Int c, int raio)
    {
        for (int dx = -raio; dx <= raio; dx++)
        {
            for (int dy = -raio; dy <= raio + 1; dy++)
            {
                ocupado.Add(new Vector2Int(c.x + dx, c.y + dy));
            }
        }
    }

    private static Vector3 Mundo(Vector2Int c)
    {
        return new Vector3(origem.x + c.x + 0.5f, origem.y + c.y + 0.05f, 0f);
    }

    // Coloca o objeto com a base do desenho no chão da célula, centralizado.
    private static void PosicionarNaBase(GameObject go, Sprite sprite, Vector2Int c)
    {
        Vector3 alvo = Mundo(c);
        Bounds b = sprite.bounds;
        go.transform.position = new Vector3(alvo.x - b.center.x, alvo.y - b.min.y, 0f);
    }

    private static GameObject CriarSprite(Sprite sprite, Vector2Int c, int ordem, bool colisor, Transform pai)
    {
        var go = new GameObject(sprite != null ? sprite.name : "Objeto");
        go.transform.SetParent(pai != null ? pai : raiz, false);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = ordem;
        if (material != null)
        {
            sr.sharedMaterial = material;
        }

        if (sprite == null)
        {
            go.transform.position = Mundo(c);
            return go;
        }

        PosicionarNaBase(go, sprite, c);

        if (colisor)
        {
            Bounds b = sprite.bounds;
            var caixa = go.AddComponent<BoxCollider2D>();
            float altura = Mathf.Clamp(b.size.y * 0.35f, 0.35f, 0.8f);
            caixa.size = new Vector2(Mathf.Max(0.5f, b.size.x * 0.75f), altura);
            caixa.offset = new Vector2(b.center.x, b.min.y + altura / 2f);
        }

        ocupado.Add(c);
        return go;
    }

    private static GameObject InstanciarPrefab(string caminhoPrefab, Vector2Int c, Transform pai, bool luzNoturna = false)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(caminhoPrefab);
        if (prefab == null)
        {
            Debug.LogWarning($"[Pedreira] Prefab não encontrado: {caminhoPrefab}");
            return null;
        }

        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, pai);
        go.transform.position = Mundo(c);

        SpriteRenderer sr = go.GetComponentInChildren<SpriteRenderer>();
        if (sr != null && sr.sprite != null)
        {
            PosicionarNaBase(go, sr.sprite, c);
        }

        if (luzNoturna && sr != null && sr.sprite != null)
        {
            var luz = new GameObject("Luz");
            luz.transform.SetParent(go.transform, false);
            luz.transform.localPosition = new Vector3(sr.sprite.bounds.center.x, sr.sprite.bounds.max.y - 0.6f, 0f);
            Light2D l2d = luz.AddComponent<Light2D>();
            l2d.lightType = Light2D.LightType.Point;
            l2d.color = new Color(1f, 0.82f, 0.55f);
            l2d.pointLightOuterRadius = 6f;
            l2d.pointLightInnerRadius = 0.8f;
            l2d.intensity = 0f;
            luz.AddComponent<LuzNoturna>().Configurar(0.9f, false);
        }

        ocupado.Add(c);
        return go;
    }

    private static void AdicionarLuz(Transform pai, Color cor, float raio, float intensidade, bool fogo)
    {
        var go = new GameObject("Luz");
        go.transform.SetParent(pai, false);
        go.transform.localPosition = new Vector3(0f, 0.8f, 0f);
        Light2D luz = go.AddComponent<Light2D>();
        luz.lightType = Light2D.LightType.Point;
        luz.color = cor;
        luz.pointLightOuterRadius = raio;
        luz.pointLightInnerRadius = raio * 0.15f;
        luz.intensity = intensidade;
        go.AddComponent<LuzTremula>().Intensidade = intensidade;
        if (fogo)
        {
            go.GetComponent<LuzTremula>().Forca = 0.25f;
        }
    }

    private static Transform CriarGrupo(string nome)
    {
        var go = new GameObject(nome);
        go.transform.SetParent(raiz, false);
        return go.transform;
    }

    private static Sprite Desenho(string caminho)
    {
        Sprite s = ConfigurarCenaMasmorra.PrimeiroSprite(caminho);
        if (s == null)
        {
            Debug.LogWarning($"[Pedreira] Sprite não encontrado: {caminho}");
        }
        return s;
    }

    private static Sprite[] QuadrosFogueira()
    {
        var lista = new List<Sprite>();
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(Props + "Chines_Fogueira.png"))
        {
            if (o is Sprite s && Mathf.RoundToInt(s.rect.width) == 32)
            {
                lista.Add(s);
            }
        }
        lista.Sort((a, b) => a.rect.x.CompareTo(b.rect.x));
        return lista.ToArray();
    }
}
#endif
