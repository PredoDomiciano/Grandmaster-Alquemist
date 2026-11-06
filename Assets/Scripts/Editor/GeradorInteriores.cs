#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

// Interiores das casas. Cada interior é montado na MESMA cena da casa, numa
// área afastada do mapa (assim o relógio e as plantações continuam rodando),
// e ligado à porta da casa por duas PortaInterior (entrar / sair).
//
// O cômodo é genérico: piso de pedra, paredão de tijolos no fundo, paredes
// laterais com colisão, abertura de porta embaixo, escuridão em volta, luz
// quente. A mobília de cada casa é definida à parte.
public static class GeradorInteriores
{
    private const string Indoor = "Assets/Tiles/Art/Buildings/Indoor/";
    private const string Props = "Assets/Tiles/Art/Props/";
    private const string ArteMina = "Assets/Tiles/Art/Mina Xianxia/";
    private const string Pisos = "Assets/Tiles/Art/Other Tiles/Floors/Floors_Tiles.png";

    // ------------------------------------------------------------------
    // Casa da jogadora (MainFarm)
    // ------------------------------------------------------------------

    [MenuItem("Ferramentas/Interiores/Gerar Casa da Jogadora (MainFarm)")]
    public static void GerarCasaDaJogadora()
    {
        if (!AbrirCena("Assets/Scenes/MainFarm.unity"))
        {
            return;
        }

        // Porta da casa da fazenda (House_Hay_2 em x -44, base 16; porta a 69% da largura).
        Vector2 tamanhoCasa = GeradorVilaPrincipal.TamanhoPrefab(ArteCasasChinesas.CasaFazenda);
        float portaX = -44f + tamanhoCasa.x * ArteCasasChinesas.FracaoPorta(ArteCasasChinesas.CasaFazenda); // meio da fachada

        var config = new ConfigInterior
        {
            Nome = "Interior_CasaJogadora",
            Origem = new Vector2Int(300, 300),
            Largura = 14,
            Altura = 9,
            PortaExterna = new Vector2(portaX, 16.4f), // colado na porta: quem passa pela estrada não entra sem querer
            ChegadaExterna = new Vector2(portaX, 14.6f),
            Mobiliar = MobiliarCasaDaJogadora,
        };

        Montar(config);
        SalvarCena();
    }

    private static void MobiliarCasaDaJogadora(Interior i)
    {
        ArteInteriorChines.CriarTudo();
        ArteCasaJogadora.CriarTudo();
        string arte = ArteInterior.Pasta + "/";
        string cn = ArteInteriorChines.Pasta + "/";

        // Sombras suaves sob os móveis (ordem 2: acima do piso e do tapete).
        void Sombra(float x, float y, float largura)
        {
            GameObject s = i.Sprite(arte + "Sombra_Movel.png", new Vector2(x, y - 0.3f), 2, false);
            if (s != null)
            {
                s.transform.localScale = new Vector3(largura / 2f, 1f, 1f);
            }
        }

        Sombra(2.1f, 5.9f, 3.4f);   // cama
        Sombra(2.1f, 3.6f, 2.6f);   // baú
        Sombra(4.6f, 8.05f, 1.4f);  // criado-mudo
        Sombra(6.3f, 8.05f, 2.2f);  // armário
        Sombra(12.1f, 8.05f, 2.4f); // altar
        Sombra(7f, 3.4f, 2.8f);     // mesa
        Sombra(12.8f, 0.3f, 2.4f);  // fogão
        Sombra(12.6f, 4.4f, 3f);    // biombo

        // Cama de madeira, no estilo Stardew: a jogadora entra nela. A estrutura
        // fica atrás (ordem 3) e a colcha com o pé da cama por cima (ordem 6),
        // cobrindo-a da cintura para baixo.
        GameObject cama = i.Sprite(cn + "Cama_Madeira.png", new Vector2(2.1f, 5.9f), 3, false);
        if (cama != null)
        {
            cama.name = "Cama";
            i.SpriteFilho(cama, cn + "Cama_Madeira_Frente.png", 6);
            var colchao = cama.AddComponent<BoxCollider2D>();
            colchao.isTrigger = true;
            colchao.size = new Vector2(2.2f, 2.2f);
            colchao.offset = new Vector2(0f, 1.9f);  // pivô na base: o colchão fica na parte de baixo do desenho
            cama.AddComponent<CamaInterativa>();
        }
        i.Sprite(cn + "Bau_Madeira.png", new Vector2(2.1f, 3.6f), 5, true);

        // Parede do fundo: criado-mudo com vela, armário de laca, pergaminhos,
        // janela de treliça e o altar com incenso.
        GameObject criado = i.Sprite(cn + "Criado_Mudo.png", new Vector2(4.6f, 8.05f), 5, true);
        if (criado != null)
        {
            i.Luz(criado.transform, new Vector3(0.1f, 1.8f, 0f), new Color(1f, 0.82f, 0.55f), 5f, 1f, 0.08f);
        }

        i.Sprite(cn + "Armario_Laca.png", new Vector2(6.3f, 8.05f), 5, true);
        i.Sprite(cn + "Pergaminho_Paisagem.png", new Vector2(7.7f, 9.65f), -1, false);

        GameObject janela = i.Sprite(cn + "Janela_Trelica.png", new Vector2(9.1f, 9.7f), -1, false);
        if (janela != null)
        {
            // Claridade suave atravessando o papel da janela.
            i.Luz(janela.transform, new Vector3(0f, -1.2f, 0f), new Color(1f, 0.95f, 0.85f), 3.5f, 0.45f, 0f);
        }

        i.Sprite(cn + "Pergaminho_Caligrafia.png", new Vector2(10.5f, 9.65f), -1, false);

        GameObject altar = i.Sprite(cn + "Altar.png", new Vector2(12.1f, 8.05f), 5, true);
        if (altar != null)
        {
            i.Luz(altar.transform, new Vector3(0f, 1.6f, 0f), new Color(1f, 0.7f, 0.4f), 3f, 0.8f, 0.15f);
        }

        // Centro: tapete, mesa baixa com chá e almofadas para sentar no chão.
        i.Sprite(arte + "Tapete.png", new Vector2(7f, 3f), 1, false);
        i.Sprite(cn + "Mesa_Baixa.png", new Vector2(7f, 3.4f), 5, true);
        i.Sprite(cn + "Almofada.png", new Vector2(5.2f, 3.6f), 4, false);
        i.Sprite(cn + "Almofada.png", new Vector2(8.8f, 3.6f), 4, false);
        i.Sprite(cn + "Almofada.png", new Vector2(7f, 2.2f), 4, false);

        // Lado direito: a cozinha com o fogão de barro encostado na parede
        // (antes ficava colado na parede da frente, cortado);
        // o biombo pintado fica no canto da frente, perto da porta.
        GameObject fogao = i.Sprite(cn + "Fogao_Barro.png", new Vector2(12.4f, 4.4f), 5, true);
        if (fogao != null)
        {
            i.Luz(fogao.transform, new Vector3(-0.3f, 0.5f, 0f), new Color(1f, 0.55f, 0.25f), 4f, 0.9f, 0.25f);
        }
        i.Sprite(cn + "Biombo.png", new Vector2(12.4f, 0.4f), 5, true);

        // Canto esquerdo de baixo: lanterna de papel e saco de arroz.
        GameObject lanterna = i.Sprite(cn + "Lanterna_Papel.png", new Vector2(0.9f, 0.5f), 5, true);
        if (lanterna != null)
        {
            i.Luz(lanterna.transform, new Vector3(0f, 1.7f, 0f), new Color(1f, 0.82f, 0.55f), 5f, 1f, 0.06f);
        }
        i.Sprite(Props + "Chines_Saco_Arroz.png", new Vector2(2.3f, 0.4f), 5, true);
    }

    // Copia um desenho da pasta New Tiles (Área de Trabalho) para a pasta
    // Indoor, recortado no contorno, com pivô na base e 16 px por unidade.
    private static string ImportarDaNewTiles(string pasta, int numero, string nome)
    {
        string destino = Indoor + nome + ".png";
        if (AssetDatabase.LoadAssetAtPath<Sprite>(destino) != null)
        {
            return destino;
        }

        string arquivo = numero == 1 ? "Jade_ore_deposits_glowing_qi" : $"Jade_ore_deposits_glowing_qi_{numero}";
        string origem = System.IO.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "New Tiles", pasta, arquivo, "rotations", arquivo + ".png");
        if (!System.IO.File.Exists(origem))
        {
            Debug.LogWarning($"[Interiores] Não achei {origem}");
            return destino;
        }

        System.IO.File.Copy(origem, destino, true);
        AssetDatabase.ImportAsset(destino);

        RectInt recorte = ConfigurarCenaMasmorra.ContornoDoDesenho(origem);
        var importador = (TextureImporter)AssetImporter.GetAtPath(destino);
        importador.textureType = TextureImporterType.Sprite;
        importador.spritePixelsPerUnit = 16;
        importador.filterMode = FilterMode.Point;
        importador.textureCompression = TextureImporterCompression.Uncompressed;
        importador.mipmapEnabled = false;
        importador.spriteImportMode = SpriteImportMode.Multiple;
#pragma warning disable 0618
        importador.spritesheet = new[]
        {
            new SpriteMetaData
            {
                name = nome,
                rect = new Rect(recorte.x, recorte.y, recorte.width, recorte.height),
                alignment = (int)SpriteAlignment.BottomCenter,
                pivot = new Vector2(0.5f, 0f),
            },
        };
#pragma warning restore 0618
        importador.SaveAndReimport();
        return destino;
    }

    // ------------------------------------------------------------------
    // Montagem genérica de um cômodo
    // ------------------------------------------------------------------

    public class ConfigInterior
    {
        public string Nome;
        public Vector2Int Origem;   // canto inferior esquerdo do piso, em células do mundo
        public int Largura;
        public int Altura;
        public Vector2 PortaExterna;   // onde fica o gatilho na porta da casa (lado de fora)
        public Vector2 ChegadaExterna; // onde a jogadora aparece ao sair
        public Action<Interior> Mobiliar;
    }

    // Acesso da mobília ao cômodo, em coordenadas locais do piso (0,0 = canto inferior esquerdo).
    public class Interior
    {
        public Transform Raiz;
        public Vector2Int Origem;
        public Material Material;

        public Vector3 Mundo(Vector2 local)
        {
            return new Vector3(Origem.x + local.x, Origem.y + local.y, 0f);
        }

        // "pe" = meio da base do desenho, em coordenadas locais.
        public GameObject Sprite(string caminho, Vector2 pe, int ordem, bool colisor)
        {
            Sprite sprite = ConfigurarCenaMasmorra.PrimeiroSprite(caminho);
            if (sprite == null)
            {
                Debug.LogWarning($"[Interiores] Sprite não encontrado: {caminho}");
                return null;
            }

            var go = new GameObject(sprite.name);
            go.transform.SetParent(Raiz, false);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = ordem;
            if (Material != null)
            {
                sr.sharedMaterial = Material;
            }

            Bounds b = sprite.bounds;
            Vector3 alvo = Mundo(pe);
            go.transform.position = new Vector3(alvo.x - b.center.x, alvo.y - b.min.y, 0f);

            if (colisor)
            {
                var caixa = go.AddComponent<BoxCollider2D>();
                float altura = Mathf.Clamp(b.size.y * 0.4f, 0.4f, 1.2f);
                caixa.size = new Vector2(Mathf.Max(0.5f, b.size.x * 0.85f), altura);
                caixa.offset = new Vector2(b.center.x, b.min.y + altura / 2f);
            }

            return go;
        }

        public void SpriteFilho(GameObject pai, string caminho, int ordem)
        {
            Sprite sprite = ConfigurarCenaMasmorra.PrimeiroSprite(caminho);
            if (sprite == null)
            {
                return;
            }

            var go = new GameObject(sprite.name);
            go.transform.SetParent(pai.transform, false);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = ordem;
            if (Material != null)
            {
                sr.sharedMaterial = Material;
            }
        }

        public void Luz(Transform pai, Vector3 local, Color cor, float raio, float intensidade, float tremor)
        {
            var go = new GameObject("Luz");
            go.transform.SetParent(pai, false);
            go.transform.localPosition = local;
            Light2D luz = go.AddComponent<Light2D>();
            luz.lightType = Light2D.LightType.Point;
            luz.color = cor;
            luz.pointLightOuterRadius = raio;
            luz.pointLightInnerRadius = raio * 0.2f;
            luz.intensity = intensidade;
            if (tremor > 0f)
            {
                LuzTremula t = go.AddComponent<LuzTremula>();
                t.Intensidade = intensidade;
                t.Forca = tremor;
            }
        }
    }

    public static void Montar(ConfigInterior config)
    {
        GameObject antigo = GameObject.Find(config.Nome);
        if (antigo != null)
        {
            UnityEngine.Object.DestroyImmediate(antigo);
        }

        var raiz = new GameObject(config.Nome, typeof(Grid));
        int l = config.Largura;
        int a = config.Altura;
        Vector2Int o = config.Origem;

        // Peças desenhadas para interiores (ArteInterior): piso de tábuas e
        // parede de reboco com lambri embaixo e viga no alto.
        ArteInterior.Pecas arte = ArteInterior.Criar();
        TileBase tijolo = ConfigurarCenaMasmorra.CriarTileRocha(); // só para escuridão e moldura

        Tilemap escuro = CriarTilemap(raiz.transform, "Escuridao", -4, new Color(0.03f, 0.03f, 0.04f), false);
        Tilemap chao = CriarTilemap(raiz.transform, "Piso", -3, Color.white, false);
        Tilemap paredao = CriarTilemap(raiz.transform, "Parede do Fundo", -2, Color.white, true);
        Tilemap bordas = CriarTilemap(raiz.transform, "Bordas", 7, new Color(0.22f, 0.15f, 0.11f), true);

        int portaX0 = l / 2 - 1; // abertura da porta: 2 células no meio da parede de baixo
        for (int x = -18; x < l + 18; x++)
        {
            for (int y = -10; y < a + 14; y++)
            {
                var c = new Vector3Int(o.x + x, o.y + y, 0);
                escuro.SetTile(c, tijolo);

                bool dentro = x >= 0 && x < l && y >= 0 && y < a;
                if (dentro)
                {
                    chao.SetTile(c, arte.Piso);
                    continue;
                }

                // Paredão do fundo: lambri, reboco e viga (de baixo para cima).
                if (x >= 0 && x < l && y >= a && y < a + 3)
                {
                    TileBase peca = y == a ? arte.ParedeBase : y == a + 1 ? arte.ParedeMeio : arte.ParedeTopo;
                    paredao.SetTile(c, peca);
                    continue;
                }

                // Moldura escura (topo das paredes) com colisão em volta do cômodo,
                // menos na abertura da porta.
                bool moldura = x >= -1 && x <= l && y >= -1 && y <= a + 3;
                bool abertura = y == -1 && x >= portaX0 && x <= portaX0 + 1;
                if (moldura && !abertura)
                {
                    bordas.SetTile(c, tijolo);
                }
            }
        }

        // Luz ambiente quente (a casa fica iluminada mesmo à noite).
        var interior = new Interior
        {
            Raiz = raiz.transform,
            Origem = o,
            Material = ConfigurarCenaMasmorra.MaterialDosSprites(),
        };
        var centro = new GameObject("Luz Ambiente");
        centro.transform.SetParent(raiz.transform, false);
        interior.Luz(centro.transform, interior.Mundo(new Vector2(l / 2f, a / 2f + 1f)), new Color(1f, 0.85f, 0.65f), Mathf.Max(l, a), 0.7f, 0f);

        // Limite da câmera no interior (menor que a tela: a câmera fica centralizada).
        var limite = new GameObject("Limite da Camera");
        limite.transform.SetParent(raiz.transform, false);
        limite.layer = 2; // Ignore Raycast
        var poligono = limite.AddComponent<PolygonCollider2D>();
        poligono.isTrigger = true;
        poligono.points = new[]
        {
            (Vector2)interior.Mundo(new Vector2(-2f, -2f)), (Vector2)interior.Mundo(new Vector2(l + 2f, -2f)),
            (Vector2)interior.Mundo(new Vector2(l + 2f, a + 4f)), (Vector2)interior.Mundo(new Vector2(-2f, a + 4f)),
        };

        // Pontos de chegada e portas.
        Transform chegadaDentro = Ponto(raiz.transform, "Chegada (dentro)", interior.Mundo(new Vector2(l / 2f, 1.3f)));
        Transform chegadaFora = Ponto(raiz.transform, "Chegada (fora)", config.ChegadaExterna);

        Collider2D limiteFora = LimiteAtualDaCamera();

        GameObject portaFora = Porta(raiz.transform, "Porta (entrar)", config.PortaExterna, new Vector2(1.2f, 0.8f));
        PortaInterior entrar = portaFora.AddComponent<PortaInterior>();
        entrar.Destino = chegadaDentro;
        entrar.LimiteCameraDestino = poligono;

        GameObject portaDentro = Porta(raiz.transform, "Porta (sair)", interior.Mundo(new Vector2(l / 2f, -0.7f)), new Vector2(2f, 0.8f));
        PortaInterior sair = portaDentro.AddComponent<PortaInterior>();
        sair.Destino = chegadaFora;
        sair.LimiteCameraDestino = limiteFora;

        // Barreira invisível logo abaixo do vão da porta: a jogadora fica em
        // cima do gatilho de saída, mas nunca anda para o vazio fora da casa.
        var barreira = new GameObject("Barreira da Porta");
        barreira.transform.SetParent(raiz.transform, false);
        barreira.transform.position = interior.Mundo(new Vector2(l / 2f, -1.6f));
        barreira.AddComponent<BoxCollider2D>().size = new Vector2(2.6f, 0.6f);

        config.Mobiliar?.Invoke(interior);
        Debug.Log($"[Interiores] {config.Nome} montado em {o}. Limite da câmera de fora: {(limiteFora != null ? limiteFora.name : "nenhum")}.");
    }

    // ------------------------------------------------------------------
    // Auxiliares
    // ------------------------------------------------------------------

    internal static bool AbrirCena(string caminho)
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Interiores", "Saia do modo Play antes de gerar.", "Ok");
            return false;
        }

        if (SceneManager.GetActiveScene().path != caminho)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return false;
            }
            EditorSceneManager.OpenScene(caminho);
        }
        return true;
    }

    internal static void SalvarCena()
    {
        Scene cena = SceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(cena);
        EditorSceneManager.SaveScene(cena);
    }

    // O limite que a câmera usa no mapa de fora (CamLimit), para a porta de saída.
    internal static Collider2D LimiteAtualDaCamera()
    {
        foreach (CinemachineConfiner2D c in UnityEngine.Object.FindObjectsByType<CinemachineConfiner2D>())
        {
            if (c.BoundingShape2D != null)
            {
                return c.BoundingShape2D;
            }
        }
        return null;
    }

    internal static Tilemap CriarTilemap(Transform pai, string nome, int ordem, Color cor, bool colisao)
    {
        var go = new GameObject(nome, typeof(Tilemap), typeof(TilemapRenderer));
        go.transform.SetParent(pai, false);
        Tilemap t = go.GetComponent<Tilemap>();
        t.color = cor;
        go.GetComponent<TilemapRenderer>().sortingOrder = ordem;

        if (colisao)
        {
            go.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Static;
            var tiles = go.AddComponent<TilemapCollider2D>();
            // Uma caixa por tile (sem CompositeCollider2D): pintado no editor, o
            // composite não segurava a jogadora em jogo. Caixas sempre seguram.
            tiles.compositeOperation = Collider2D.CompositeOperation.None;
        }
        return t;
    }

    private static TileBase TileDaFolha(string nome, int coluna, int linha)
    {
        string caminho = $"Assets/Tiles/Art/Mina Xianxia/{nome}.asset";
        Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(caminho);
        if (tile == null)
        {
            tile = ScriptableObject.CreateInstance<Tile>();
            AssetDatabase.CreateAsset(tile, caminho);
        }

        Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(Pisos);
        foreach (UnityEngine.Object obj in AssetDatabase.LoadAllAssetsAtPath(Pisos))
        {
            if (obj is Sprite s)
            {
                Rect r = s.rect;
                if (Mathf.FloorToInt((r.x + r.width / 2f) / 16f) == coluna &&
                    Mathf.FloorToInt((tex.height - r.y - r.height / 2f) / 16f) == linha)
                {
                    tile.sprite = s;
                    break;
                }
            }
        }

        tile.colliderType = UnityEngine.Tilemaps.Tile.ColliderType.None;
        EditorUtility.SetDirty(tile);
        AssetDatabase.SaveAssets();
        return tile;
    }

    internal static Transform Ponto(Transform pai, string nome, Vector3 posicao)
    {
        var go = new GameObject(nome);
        go.transform.SetParent(pai, false);
        go.transform.position = posicao;
        return go.transform;
    }

    internal static GameObject Porta(Transform pai, string nome, Vector3 posicao, Vector2 tamanho)
    {
        var go = new GameObject(nome);
        go.transform.SetParent(pai, false);
        go.transform.position = posicao;
        var gatilho = go.AddComponent<BoxCollider2D>();
        gatilho.isTrigger = true;
        gatilho.size = tamanho;
        return go;
    }
}
#endif
