#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

// Monta tudo o que a masmorra precisa, de uma vez:
// 1. importa a arte da pasta "New Tiles" (Área de Trabalho) para o projeto,
//    separada por função, com nomes descritivos e recortada no contorno do
//    desenho (alinhamento e hitbox corretos);
// 2. cria os itens de drop dos minérios (ItemData + prefab coletável);
// 3. cria a cena Masmorra a partir da Mines (mantém jogadora, câmera e HUD),
//    com os Tilemaps e o GerenciadorMasmorra configurados;
// 4. coloca na cena Mines o selo que leva ao andar 1.
// Pode ser rodado de novo: refaz tudo isso.
public static class ConfigurarCenaMasmorra
{
    private const string PastaArte = "Assets/Tiles/Art/Mina Xianxia";
    private const string PastaItens = "Assets/Items/Masmorra";
    private const string PastaDrops = "Assets/Sprites/Drops/Prefab/Masmorra";
    private const string PrefabDropPedra = "Assets/Sprites/Drops/Prefab/Stone.prefab";
    private const string CenaMina = "Assets/Scenes/Mines.unity";
    private const string CenaMasmorra = "Assets/Scenes/Masmorra.unity";
    private const string NomeSeloMina = "Selo da Masmorra";

    private static readonly string PastaOrigem =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "New Tiles");

    private static readonly string[] Categorias =
    {
        "Minerios/Raso", "Minerios/Medio", "Minerios/Fundo",
        "Luzes/Naturais", "Luzes/Lanternas",
        "Solidos/Ruinas", "Solidos/Rochas",
        "Vegetacao", "Drops", "Passagens",
    };

    // (pasta de origem, número do arquivo, categoria, nome). Número 1 = arquivo sem sufixo.
    // Ficaram de fora o que não combina com uma caverna: toco de árvore,
    // flores, grama e lanternas de mão largadas no chão.
    private static readonly (string pasta, int numero, string categoria, string nome)[] Catalogo =
    {
        ("objects 2", 3, "Minerios/Raso", "Minerio_Carvao"),
        ("objects 2", 5, "Minerios/Raso", "Minerio_Carvao_Verde"),
        ("objects 1", 7, "Minerios/Raso", "Minerio_Veio_Azul"),
        ("objects 1", 6, "Minerios/Medio", "Minerio_Jade_Musgo"),
        ("objects 2", 8, "Minerios/Medio", "Minerio_Jade"),
        ("objects 2", 7, "Minerios/Medio", "Minerio_Rubi_Jade"),
        ("objects 2", 4, "Minerios/Medio", "Minerio_Ferro_Estelar"),
        ("objects 3", 9, "Minerios/Fundo", "Minerio_Jade_Qi"),
        ("objects 3", 10, "Minerios/Fundo", "Minerio_Ouro"),
        ("objects 2", 2, "Minerios/Fundo", "Minerio_Relampago"),

        ("objects 1", 1, "Luzes/Naturais", "Cogumelo_Jade_Brilhante"),
        ("objects 3", 1, "Luzes/Naturais", "Cogumelo_Branco_Brilhante"),
        ("objects 1", 2, "Luzes/Naturais", "Cristal_Vermelho"),
        ("objects 1", 3, "Luzes/Naturais", "Cristal_Laranja"),
        ("objects 1", 22, "Luzes/Naturais", "Cristal_Vermelho_2"),
        ("objects 2", 13, "Luzes/Naturais", "Cristal_Jade"),
        ("objects 3", 6, "Luzes/Naturais", "Cristal_Azul"),
        ("objects 3", 14, "Luzes/Naturais", "Cristal_Rosa"),
        ("objects 3", 25, "Luzes/Naturais", "Cristal_Dourado"),
        ("objects 1", 13, "Luzes/Lanternas", "Lanterna_Pedra"),
        ("objects 2", 1, "Luzes/Lanternas", "Lanterna_Pedra_2"),
        ("objects 3", 8, "Luzes/Lanternas", "Lanterna_Pedra_3"),
        ("objects 3", 11, "Luzes/Lanternas", "Lanterna_Pedra_4"),

        ("objects 1", 10, "Solidos/Ruinas", "Rocha_Talisma_Dourado"),
        ("objects 1", 11, "Solidos/Ruinas", "Pilar_Corda"),
        ("objects 1", 18, "Solidos/Ruinas", "Tabua_Talisma"),
        ("objects 1", 21, "Solidos/Ruinas", "Pilar_Quebrado"),
        ("objects 1", 23, "Solidos/Ruinas", "Pilar_Quebrado_2"),
        ("objects 2", 6, "Solidos/Ruinas", "Rocha_Talisma_Vermelho"),
        ("objects 2", 11, "Solidos/Ruinas", "Pilar_Quebrado_3"),
        ("objects 2", 12, "Solidos/Ruinas", "Pedra_Runas_Azuis"),
        ("objects 3", 13, "Solidos/Ruinas", "Rocha_Talisma_Vermelho_2"),
        ("objects 3", 17, "Solidos/Ruinas", "Pilar_Entalhado"),
        ("objects 3", 18, "Solidos/Ruinas", "Pilar_Ruina"),
        ("objects 3", 20, "Solidos/Ruinas", "Pilar_Torcido"),
        ("objects 3", 23, "Solidos/Ruinas", "Rocha_Talisma_Dourado_2"),
        ("objects 3", 19, "Solidos/Rochas", "Rocha_Musgo"),
        ("objects 1", 25, "Solidos/Rochas", "Rocha_Musgo_2"),
        ("objects 3", 24, "Solidos/Rochas", "Bloco_Musgo"),

        ("objects 1", 8, "Vegetacao", "Samambaia_Espiral"),
        ("objects 3", 2, "Vegetacao", "Samambaia_Espiral_2"),
        ("objects 1", 9, "Vegetacao", "Cogumelos_Marrons"),
        ("objects 1", 17, "Vegetacao", "Cogumelos_Vermelhos"),
        ("objects 1", 19, "Vegetacao", "Cogumelo_Roxo"),
        ("objects 2", 9, "Vegetacao", "Cogumelos_Pequenos"),
        ("objects 2", 10, "Vegetacao", "Cogumelos_Azuis"),
        ("objects 3", 4, "Vegetacao", "Cogumelos_Variados"),

        ("objects 3", 15, "Drops", "Seixo_Jade"),
        ("objects 3", 22, "Drops", "Lasca_Cristal"),
        ("objects 1", 4, "Drops", "Cristal_Roxo"),
        ("objects 3", 3, "Drops", "Bloco_Jade"),

        ("objects 3", 16, "Passagens", "Selo_Descida"),
        ("objects 3", 12, "Passagens", "Selo_Subida"),
    };

    // (arquivo do drop, id do item, nome mostrado no inventário)
    private static readonly (string sprite, string id, string nome)[] ItensDrop =
    {
        ("Seixo_Jade", "jade_pebble", "Seixo de Jade"),
        ("Lasca_Cristal", "crystal_shard", "Lasca de Cristal"),
        ("Cristal_Roxo", "violet_crystal", "Cristal Violeta"),
        ("Bloco_Jade", "jade_block", "Bloco de Jade Espiritual"),
    };

    [MenuItem("Ferramentas/Masmorra/4 - Montar Cena da Masmorra")]
    public static void Montar()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Masmorra", "Saia do modo Play antes de montar a cena.", "Ok");
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        ImportarArte();
        Dictionary<string, (ItemData item, GameObject drop)> drops = CriarDrops();
        CriarCenaMasmorra(drops);
        ColocarSeloNaMina();
        AdicionarAoBuild(CenaMasmorra);

        EditorSceneManager.OpenScene(CenaMasmorra);
        Debug.Log("[Masmorra] Cena montada. Dê Play na cena Masmorra (andar 1) ou entre pelo selo na Mines.");
    }

    // ------------------------------------------------------------------
    // 1. Arte
    // ------------------------------------------------------------------

    private static void ImportarArte()
    {
        if (!Directory.Exists(PastaOrigem))
        {
            Debug.LogWarning($"[Masmorra] Pasta {PastaOrigem} não encontrada; usando a arte que já estiver em {PastaArte}.");
            return;
        }

        // Começa limpo para não sobrar arte de importações anteriores.
        foreach (string categoria in new[] { "Minerios", "Luzes", "Solidos", "Vegetacao", "Drops", "Passagens", "DecoracaoSolida", "DecoracaoChao" })
        {
            AssetDatabase.DeleteAsset($"{PastaArte}/{categoria}");
        }

        var copiados = new List<(string caminho, RectInt recorte, bool pivoNaBase)>();
        foreach (var item in Catalogo)
        {
            string arquivo = item.numero == 1
                ? "Jade_ore_deposits_glowing_qi"
                : $"Jade_ore_deposits_glowing_qi_{item.numero}";
            string origem = Path.Combine(PastaOrigem, item.pasta, arquivo, "rotations", arquivo + ".png");
            if (!File.Exists(origem))
            {
                Debug.LogWarning($"[Masmorra] Não achei {origem}");
                continue;
            }

            string pastaDestino = $"{PastaArte}/{item.categoria}";
            Directory.CreateDirectory(pastaDestino);
            string destino = $"{pastaDestino}/{item.nome}.png";
            File.Copy(origem, destino, true);
            copiados.Add((destino, ContornoDoDesenho(origem), item.categoria != "Drops"));
        }

        AssetDatabase.Refresh();

        foreach (var (caminho, recorte, pivoNaBase) in copiados)
        {
            var importador = (TextureImporter)AssetImporter.GetAtPath(caminho);
            if (importador == null)
            {
                continue;
            }

            importador.textureType = TextureImporterType.Sprite;
            importador.spritePixelsPerUnit = 16; // mesma escala do resto do jogo
            importador.filterMode = FilterMode.Point;
            importador.textureCompression = TextureImporterCompression.Uncompressed;
            importador.mipmapEnabled = false;

            // Um único sprite recortado no desenho (sem a borda transparente):
            // o pivô fica na base real do objeto e o tamanho é o tamanho visível.
            importador.spriteImportMode = SpriteImportMode.Multiple;
#pragma warning disable 0618
            importador.spritesheet = new[]
            {
                new SpriteMetaData
                {
                    name = Path.GetFileNameWithoutExtension(caminho),
                    rect = new Rect(recorte.x, recorte.y, recorte.width, recorte.height),
                    alignment = (int)(pivoNaBase ? SpriteAlignment.BottomCenter : SpriteAlignment.Center),
                    pivot = pivoNaBase ? new Vector2(0.5f, 0f) : new Vector2(0.5f, 0.5f),
                },
            };
#pragma warning restore 0618
            importador.SaveAndReimport();
        }
    }

    // Retângulo dos pixels visíveis (coordenadas da textura, origem embaixo).
    internal static RectInt ContornoDoDesenho(string arquivoPng)
    {
        var tex = new Texture2D(2, 2);
        tex.LoadImage(File.ReadAllBytes(arquivoPng));
        int minX = tex.width, minY = tex.height, maxX = -1, maxY = -1;
        Color32[] pixels = tex.GetPixels32();

        for (int y = 0; y < tex.height; y++)
        {
            for (int x = 0; x < tex.width; x++)
            {
                if (pixels[y * tex.width + x].a > 10)
                {
                    minX = Mathf.Min(minX, x);
                    maxX = Mathf.Max(maxX, x);
                    minY = Mathf.Min(minY, y);
                    maxY = Mathf.Max(maxY, y);
                }
            }
        }

        var recorte = maxX < 0
            ? new RectInt(0, 0, tex.width, tex.height)
            : new RectInt(minX, minY, maxX - minX + 1, maxY - minY + 1);
        UnityEngine.Object.DestroyImmediate(tex);
        return recorte;
    }

    internal static Sprite[] SpritesDaCategoria(string categoria)
    {
        var lista = new List<Sprite>();
        foreach (string guid in AssetDatabase.FindAssets("t:Sprite", new[] { $"{PastaArte}/{categoria}" }))
        {
            Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath(guid));
            if (s != null && !lista.Contains(s))
            {
                lista.Add(s);
            }
        }
        lista.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        return lista.ToArray();
    }

    // ------------------------------------------------------------------
    // 2. Drops dos minérios
    // ------------------------------------------------------------------

    private static Dictionary<string, (ItemData, GameObject)> CriarDrops()
    {
        var resultado = new Dictionary<string, (ItemData, GameObject)>();
        Directory.CreateDirectory(PastaItens);
        Directory.CreateDirectory(PastaDrops);
        AssetDatabase.Refresh();

        foreach (var (spriteNome, id, nome) in ItensDrop)
        {
            Sprite icone = AssetDatabase.LoadAssetAtPath<Sprite>($"{PastaArte}/Drops/{spriteNome}.png");

            string caminhoItem = $"{PastaItens}/{spriteNome}.asset";
            ItemData item = AssetDatabase.LoadAssetAtPath<ItemData>(caminhoItem);
            if (item == null)
            {
                item = ScriptableObject.CreateInstance<ItemData>();
                AssetDatabase.CreateAsset(item, caminhoItem);
            }
            item.id = id;
            item.itemName = nome;
            item.icon = icone;
            item.isStackable = true;
            item.maxStack = 99;
            EditorUtility.SetDirty(item);

            // Drop no chão: cópia do prefab da pedra com outro desenho e outro item.
            string caminhoDrop = $"{PastaDrops}/{spriteNome}.prefab";
            AssetDatabase.DeleteAsset(caminhoDrop);
            AssetDatabase.CopyAsset(PrefabDropPedra, caminhoDrop);

            GameObject conteudo = PrefabUtility.LoadPrefabContents(caminhoDrop);
            conteudo.name = spriteNome;
            conteudo.transform.localScale = Vector3.one;
            SpriteRenderer sr = conteudo.GetComponentInChildren<SpriteRenderer>();
            if (sr != null)
            {
                sr.sprite = icone;
            }

            CollectibleItem coletavel = conteudo.GetComponentInChildren<CollectibleItem>();
            if (coletavel != null)
            {
                var so = new SerializedObject(coletavel);
                so.FindProperty("itemData").objectReferenceValue = item;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            PrefabUtility.SaveAsPrefabAsset(conteudo, caminhoDrop);
            PrefabUtility.UnloadPrefabContents(conteudo);

            resultado[spriteNome] = (item, AssetDatabase.LoadAssetAtPath<GameObject>(caminhoDrop));
        }

        AssetDatabase.SaveAssets();
        return resultado;
    }

    // ------------------------------------------------------------------
    // 3. Cena da masmorra
    // ------------------------------------------------------------------

    private static void CriarCenaMasmorra(Dictionary<string, (ItemData item, GameObject drop)> drops)
    {
        AssetDatabase.DeleteAsset(CenaMasmorra);
        AssetDatabase.CopyAsset(CenaMina, CenaMasmorra);
        Scene cena = EditorSceneManager.OpenScene(CenaMasmorra);

        // Da Mines só ficam a jogadora, a câmera e o HUD; o mapa feito à mão sai.
        foreach (GameObject raiz in cena.GetRootGameObjects())
        {
            string nome = raiz.name;
            bool manter = nome.StartsWith("MCFem") || nome.StartsWith("Main Camera") ||
                          nome.StartsWith("HudsGameplay") || nome.StartsWith("EventSystem");
            if (!manter)
            {
                UnityEngine.Object.DestroyImmediate(raiz);
            }
        }

        var grid = new GameObject("Grid Masmorra", typeof(Grid));
        Tilemap fundo = CriarTilemap(grid.transform, "Fundo", -3, new Color(0.35f, 0.33f, 0.38f), false);
        Tilemap paredes = CriarTilemap(grid.transform, "Paredes", -2, new Color(0.62f, 0.6f, 0.66f), true);
        Tilemap chao = CriarTilemap(grid.transform, "Chao", -1, Color.white, false);

        var gerenciador = new GameObject("Gerenciador da Masmorra");
        var componente = gerenciador.AddComponent<GerenciadorMasmorra>();

        var so = new SerializedObject(componente);
        so.FindProperty("tilemapFundo").objectReferenceValue = fundo;
        so.FindProperty("tilemapParedes").objectReferenceValue = paredes;
        so.FindProperty("tilemapChao").objectReferenceValue = chao;
        so.FindProperty("tileRocha").objectReferenceValue = CriarTileRocha();
        PreencherArray(so.FindProperty("tilesChao"), TilesDoChao());

        so.FindProperty("prefabMinerio").objectReferenceValue =
            AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/Props/Rock_Brown_6_0 (120).prefab");
        so.FindProperty("prefabInimigo").objectReferenceValue =
            AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/Mole.prefab");

        PreencherArray(so.FindProperty("mineriosRasos"), SpritesDaCategoria("Minerios/Raso"));
        PreencherArray(so.FindProperty("mineriosMedios"), SpritesDaCategoria("Minerios/Medio"));
        PreencherArray(so.FindProperty("mineriosFundos"), SpritesDaCategoria("Minerios/Fundo"));
        so.FindProperty("dropSeixoJade").objectReferenceValue = drops["Seixo_Jade"].drop;
        so.FindProperty("dropLascaCristal").objectReferenceValue = drops["Lasca_Cristal"].drop;
        so.FindProperty("dropCristalRoxo").objectReferenceValue = drops["Cristal_Roxo"].drop;
        so.FindProperty("dropBlocoJade").objectReferenceValue = drops["Bloco_Jade"].drop;

        PreencherArray(so.FindProperty("luzesNaturais"), SpritesDaCategoria("Luzes/Naturais"));
        PreencherArray(so.FindProperty("lanternas"), SpritesDaCategoria("Luzes/Lanternas"));
        PreencherArray(so.FindProperty("ruinas"), SpritesDaCategoria("Solidos/Ruinas"));
        PreencherArray(so.FindProperty("rochas"), SpritesDaCategoria("Solidos/Rochas"));
        PreencherArray(so.FindProperty("vegetacao"), SpritesDaCategoria("Vegetacao"));
        so.FindProperty("spriteSaida").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>($"{PastaArte}/Passagens/Selo_Descida.png");
        so.FindProperty("spriteEntrada").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>($"{PastaArte}/Passagens/Selo_Subida.png");
        so.FindProperty("spriteCaixaFechada").objectReferenceValue = PrimeiroSprite("Assets/Tiles/Art/Props/Crate_Medium_Closed.png");
        so.FindProperty("spriteCaixaAberta").objectReferenceValue = PrimeiroSprite("Assets/Tiles/Art/Props/Crate_Large_Empty.png");
        so.FindProperty("materialSprites").objectReferenceValue = MaterialDosSprites();

        // Caixas de suprimento: sementes e o que os mineiros guardavam.
        PreencherArray(so.FindProperty("recompensasBau"), new UnityEngine.Object[]
        {
            AssetDatabase.LoadAssetAtPath<ItemData>("Assets/Crops/Ginseng/seed_ginseng.asset"),
            AssetDatabase.LoadAssetAtPath<ItemData>("Assets/Crops/Ginseng/Item_Ginseng.asset"),
            drops["Seixo_Jade"].item,
            drops["Lasca_Cristal"].item,
            drops["Cristal_Roxo"].item,
        });
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(cena);
        EditorSceneManager.SaveScene(cena);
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
            var corpo = go.AddComponent<Rigidbody2D>();
            corpo.bodyType = RigidbodyType2D.Static;
            var coliderTiles = go.AddComponent<TilemapCollider2D>();
            // Polígonos sólidos (não só contorno): a jogadora se move por MovePosition
            // e só é empurrada para fora de formas cheias, não de linhas finas.
            go.AddComponent<CompositeCollider2D>().geometryType = CompositeCollider2D.GeometryType.Polygons;
            coliderTiles.compositeOperation = Collider2D.CompositeOperation.Merge;
        }

        return tilemap;
    }

    // Parede/rocha: peça de pedra lisa da folha Floors_Tiles (coluna 17, linha 2).
    internal static TileBase CriarTileRocha()
    {
        const string caminhoTile = PastaArte + "/RochaMasmorra.asset";
        Directory.CreateDirectory(PastaArte);

        Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(caminhoTile);
        if (tile == null)
        {
            tile = ScriptableObject.CreateInstance<Tile>();
            AssetDatabase.CreateAsset(tile, caminhoTile);
        }

        tile.sprite = SpriteNaCelula("Assets/Tiles/Art/Other Tiles/Floors/Floors_Tiles.png", 17, 2);
        tile.colliderType = Tile.ColliderType.Grid;
        EditorUtility.SetDirty(tile);
        AssetDatabase.SaveAssets();
        return tile;
    }

    // Mesmas peças de terra da estrada, indexadas pela posição na folha (molde de 47).
    // Chão rústico de cascalho (pedreira e masmorra). Usa a mesma divisão do
    // Tileset_Road (autotile de 47 peças), mas com textura própria; os Tiles
    // são criados na primeira vez em Ground Tileset/Rustico.
    internal const string TexturaChaoRustico = "Assets/Tiles/Art/Ground Tileset/Chao_Rustico.png";
    internal const string PastaTilesRustico = "Assets/Tiles/Art/Ground Tileset/Rustico";

    internal static UnityEngine.Object[] TilesDoChao()
    {
        var resultado = new UnityEngine.Object[57];
        if (!AssetDatabase.IsValidFolder(PastaTilesRustico))
        {
            AssetDatabase.CreateFolder("Assets/Tiles/Art/Ground Tileset", "Rustico");
        }

        foreach (UnityEngine.Object o in AssetDatabase.LoadAllAssetsAtPath(TexturaChaoRustico))
        {
            if (!(o is Sprite sprite))
            {
                continue;
            }

            string caminhoTile = $"{PastaTilesRustico}/{sprite.name}.asset";
            Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(caminhoTile);
            if (tile == null)
            {
                tile = ScriptableObject.CreateInstance<Tile>();
                tile.sprite = sprite;
                AssetDatabase.CreateAsset(tile, caminhoTile);
            }

            Rect r = tile.sprite.rect;
            int indice = Mathf.RoundToInt((tile.sprite.texture.height - r.y - r.height) / 16f) * 6 + Mathf.RoundToInt(r.x / 16f);
            if (indice < resultado.Length)
            {
                resultado[indice] = tile;
            }
        }
        return resultado;
    }

    private static Sprite SpriteNaCelula(string caminhoTextura, int coluna, int linha)
    {
        Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(caminhoTextura);
        foreach (UnityEngine.Object o in AssetDatabase.LoadAllAssetsAtPath(caminhoTextura))
        {
            if (o is Sprite s)
            {
                Rect r = s.rect;
                int c = Mathf.FloorToInt((r.x + r.width / 2f) / 16f);
                int l = Mathf.FloorToInt((tex.height - r.y - r.height / 2f) / 16f);
                if (c == coluna && l == linha)
                {
                    return s;
                }
            }
        }
        Debug.LogWarning($"[Masmorra] Não achei a peça ({coluna},{linha}) em {caminhoTextura}.");
        return null;
    }

    internal static Sprite PrimeiroSprite(string caminho)
    {
        foreach (UnityEngine.Object o in AssetDatabase.LoadAllAssetsAtPath(caminho))
        {
            if (o is Sprite s)
            {
                return s;
            }
        }
        return null;
    }

    internal static Material MaterialDosSprites()
    {
        GameObject pedra = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/Props/Rock_Brown_6_0 (120).prefab");
        SpriteRenderer sr = pedra != null ? pedra.GetComponentInChildren<SpriteRenderer>() : null;
        return sr != null ? sr.sharedMaterial : null;
    }

    private static void PreencherArray(SerializedProperty array, UnityEngine.Object[] valores)
    {
        array.arraySize = valores.Length;
        for (int i = 0; i < valores.Length; i++)
        {
            array.GetArrayElementAtIndex(i).objectReferenceValue = valores[i];
        }
    }

    // ------------------------------------------------------------------
    // 4. Selo na Mines
    // ------------------------------------------------------------------

    private static void ColocarSeloNaMina()
    {
        Scene mina = EditorSceneManager.OpenScene(CenaMina);

        // Mantém a posição se o selo já foi colocado (e talvez arrastado) antes.
        Vector3? posicaoAnterior = null;
        foreach (GameObject raiz in mina.GetRootGameObjects())
        {
            if (raiz.name == NomeSeloMina)
            {
                posicaoAnterior = raiz.transform.position;
                UnityEngine.Object.DestroyImmediate(raiz);
            }
        }

        Vector3 posicao = Vector3.zero;
        Player jogadora = UnityEngine.Object.FindAnyObjectByType<Player>();
        if (posicaoAnterior.HasValue)
        {
            posicao = posicaoAnterior.Value;
        }
        else if (jogadora != null)
        {
            posicao = jogadora.transform.position + new Vector3(3f, 0f, 0f);
        }

        var selo = new GameObject(NomeSeloMina);
        selo.transform.position = posicao;

        SpriteRenderer sr = selo.AddComponent<SpriteRenderer>();
        sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{PastaArte}/Passagens/Selo_Descida.png");
        sr.sortingOrder = 5;
        Material material = MaterialDosSprites();
        if (material != null)
        {
            sr.sharedMaterial = material;
        }

        var gatilho = selo.AddComponent<BoxCollider2D>();
        gatilho.isTrigger = true;
        gatilho.size = new Vector2(1.8f, 1.8f);
        gatilho.offset = new Vector2(0f, 0.4f);

        PassagemMasmorra passagem = selo.AddComponent<PassagemMasmorra>();
        passagem.CenaDestino = Path.GetFileNameWithoutExtension(CenaMasmorra);

        var luz = new GameObject("Luz");
        luz.transform.SetParent(selo.transform, false);
        luz.transform.localPosition = new Vector3(0f, 0.8f, 0f);
        Light2D l2d = luz.AddComponent<Light2D>();
        l2d.lightType = Light2D.LightType.Point;
        l2d.color = new Color(0.45f, 0.75f, 1f);
        l2d.pointLightOuterRadius = 4f;
        l2d.intensity = 1f;

        EditorSceneManager.MarkSceneDirty(mina);
        EditorSceneManager.SaveScene(mina);
    }

    private static void AdicionarAoBuild(string caminho)
    {
        var cenas = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (cenas.Exists(c => c.path == caminho))
        {
            return;
        }
        cenas.Add(new EditorBuildSettingsScene(caminho, true));
        EditorBuildSettings.scenes = cenas.ToArray();
    }

    [MenuItem("Ferramentas/Masmorra/5 - Apagar Progresso da Masmorra (save)")]
    public static void ApagarProgresso()
    {
        PersistenciaMasmorra.Resetar();
        Debug.Log($"[Masmorra] Progresso reiniciado (nova seed do mundo). Arquivo: {PersistenciaMasmorra.Caminho}");
    }
}
#endif
