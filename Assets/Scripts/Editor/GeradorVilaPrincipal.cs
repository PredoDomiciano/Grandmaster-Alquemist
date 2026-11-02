#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

// Monta a vila completa da cena MainVillage:
// - pinta as ruas no Tilemap "Road" com autotile (encaixa bordas e cantos sozinho);
// - praça central com poço, quadro de avisos, bancos, barracas de feira e postes;
// - duas fileiras de casas com caminho até a porta;
// - acampamento de pesca na beira do lago, horta comunitária;
// - floresta nas bordas, bosques, arbustos, pedras e canteiros de flores animadas;
// - luzes nos postes e na fogueira que acendem à noite (TimeManager).
//
// Como usar: abra a MainVillage (fora do Play) e use
// "Ferramentas/Vila/Gerar Vila Principal". Rodar de novo apaga os objetos gerados
// e gera outra vez. Ctrl+Z desfaz tudo (inclusive as ruas pintadas).
public static class GeradorVilaPrincipal
{
    internal const string nomeGrupo = "VilaPrincipal_Gerada";
    internal const int semente = 2026; // mesma semente = mesma vila

    // Área onde o jogador consegue andar (dentro do MapBarrier).
    internal static readonly Rect areaJogavel = Rect.MinMaxRect(-53f, -37.5f, 71.5f, 35f);

    // Portal para a fazenda e ponto de nascimento do jogador: nada é colocado perto.
    internal static readonly Vector2 posicaoPortal = new Vector2(-55.3f, 12.3f);
    internal static readonly Vector2 posicaoNascimento = new Vector2(-52f, 14f);

    internal const string pastaTilesRua = "Assets/Tiles/Art/Ground Tileset/Ground";
    internal const string nomeTexturaRua = "Tileset_Road";

    // Molde do Tileset_Layout.png (6x8). Cada célula do molde mostra quais vizinhos
    // também são rua: ordem NO, N, NE, O, Centro, L, SO, S, SE (G = rua, R = não).
    internal static readonly string[] mascarasLayout =
    {
        "RRRRGRRGR", "RRRRGGRGG", "RRRGGGGGG", "RRRGGRGGR", "RRRGGGRGG", "RGRGGRGGR",
        "RGRRGRRGR", "RGGRGGRGG", "GGGGGGGGG", "GGRGGRGGR", "RGGRGGRGR", "GGRGGGRRR",
        "RGRRGRRRR", "RGGRGGRRR", "GGGGGGRRR", "GGRGGRRRR", "RGRRGGRGG", "RRRGGGGGR",
        "RRRRGRRRR", "RRRRGGRRR", "RRRGGGRRR", "RRRGGRRRR", "RGGGGGRRR", "GGRGGRRGR",
        "GGGGGGGGR", "GGGGGGRGG", "RRRRGGRGR", "RRRGGRRGR", "RGRGGGGGG", "GGRGGGGGR",
        "GGRGGGGGG", "RGGGGGGGG", "RGRRGGRRR", "RGRGGRRRR", "RGGGGGRGG", "GGGGGGRGR",
        "RGRGGGRGG", "RGRGGGGGR", "RGRGGGRRR", "RGRRGGRGR", "RGGGGGGGR", "GGRGGGRGG",
        "RGGGGGRGR", "GGRGGGRGR", "RGRGGRRGR", "RRRGGGRGR", "RGRGGGRGR",
    };

    internal const int indiceMioloRua = 8;
    // Só variações 100% opacas: as células 60-62 da folha têm partes transparentes.
    internal static readonly int[] variacoesMiolo = { 48, 49, 50, 54, 55, 56 };

    // --- Prefabs ---
    // Casas em estilo chinês desenhadas em ArteCasasChinesas.
    internal const string casa1 = ArteCasasChinesas.CasaPequena;
    internal const string casa2 = ArteCasasChinesas.Loja;
    internal const string casa3 = ArteCasasChinesas.CasaGrande;
    internal const string casa4 = ArteCasasChinesas.CasaFazenda;

    internal const string pocoPrefab = ArteNaturezaChinesa.Poco;
    internal const string quadroAvisosPrefab = "Assets/Prefab/Decorations/BulletinBoard_1_0.prefab";
    internal const string placaPrefab = ArteNaturezaChinesa.Placa;
    internal const string postePrefab = ArteNaturezaChinesa.Poste;
    internal const string caixotePrefab = ArteObjetosChineses.PrefabCaixote;
    internal const string caixoteAguaPrefab = ArteObjetosChineses.PrefabTonel;
    internal const string fenoPrefab = ArteObjetosChineses.PrefabFeixe;
    internal const string rochaPrefab = ArteNaturezaChinesa.Rocha;

    internal static readonly string[] arvoresPrefab =
    {
        ArteNaturezaChinesa.Ameixeira,
        ArteNaturezaChinesa.Pinheiro,
        ArteNaturezaChinesa.PinheiroJovem,
        ArteNaturezaChinesa.Bambuzal,
    };

    // --- Sprites soltos (sem prefab) ---
    internal const string pastaProps = "Assets/Tiles/Art/Props/";
    internal const string pastaArbustos = ArteNaturezaChinesa.PastaArte + "/";
    internal const string pastaRochas = ArteNaturezaChinesa.PastaArte + "/";

    // Fração da largura da casa onde fica a porta (medido nos sprites).
    internal static readonly Dictionary<string, float> fracaoPorta = new Dictionary<string, float>
    {
        // Casas em 3/4: a porta fica no meio da fachada, não do desenho.
        { casa1, ArteCasasChinesas.FracaoPorta(casa1) }, { casa2, ArteCasasChinesas.FracaoPorta(casa2) },
        { casa3, ArteCasasChinesas.FracaoPorta(casa3) }, { casa4, ArteCasasChinesas.FracaoPorta(casa4) },
    };

    // Estado da geração atual.
    internal static System.Random rng;
    internal static HashSet<Vector2Int> celulasRua;
    internal static HashSet<Vector2Int> celulasAgua = new HashSet<Vector2Int>();
    internal static Tilemap tilemapAgua;
    internal static List<Rect> ocupados;
    internal static List<Vector2> arvoresColocadas;
    internal static Material materialSprites;
    internal static Transform raiz;

    [MenuItem("Ferramentas/Vila/Gerar Vila Principal")]
    public static void GerarVila()
    {
        // Abre a MainVillage se outra cena estiver aberta.
        const string cenaVila = "Assets/Scenes/MainVillage.unity";
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != cenaVila)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }
            EditorSceneManager.OpenScene(cenaVila);
        }

        Tilemap tilemapRua = BuscarTilemap("Road");
        tilemapAgua = BuscarTilemap("Water");

        if (tilemapRua == null)
        {
            EditorUtility.DisplayDialog("Vila", "Não achei o Tilemap 'Road' na cena aberta. Abra a MainVillage.", "Ok");
            return;
        }

        Dictionary<int, TileBase> tilesRua = CarregarTilesRua();

        if (tilesRua.Count < 47)
        {
            EditorUtility.DisplayDialog("Vila", $"Só achei {tilesRua.Count} tiles do {nomeTexturaRua} em {pastaTilesRua}.", "Ok");
            return;
        }

        Undo.IncrementCurrentGroup();
        int grupoUndo = Undo.GetCurrentGroup();

        GameObject antigo = GameObject.Find(nomeGrupo);
        if (antigo != null)
        {
            Undo.DestroyObjectImmediate(antigo);
        }

        rng = new System.Random(semente);
        ocupados = new List<Rect>();
        arvoresColocadas = new List<Vector2>();
        materialSprites = BuscarMaterialSprites();

        GameObject grupo = new GameObject(nomeGrupo);
        Undo.RegisterCreatedObjectUndo(grupo, "Gerar Vila Principal");
        raiz = grupo.transform;

        // 1. Ruas
        // As ruas antigas pintadas à mão são apagadas: a vila usa só o traçado abaixo.
        celulasRua = new HashSet<Vector2Int>();
        DesenharRuas();
        List<(string prefab, float esquerda, float base_, bool fileiraNorte)> casas = PlanejarCasas();
        foreach (var casa in casas)
        {
            AdicionarCaminhoAtePorta(casa.prefab, casa.esquerda, casa.base_);
        }
        // O objeto Road tinha um deslocamento antigo no Transform. Zerando a posição
        // no mundo, a célula (x, y) da rua ocupa exatamente o quadrado x..x+1, y..y+1.
        Undo.RecordObject(tilemapRua.transform, "Alinhar Tilemap Road");
        tilemapRua.transform.position = Vector3.zero;
        PintarRuas(tilemapRua, tilesRua);

        // 1b. Lago com rio entrando pelo oeste e saindo pelo sul.
        celulasAgua = new HashSet<Vector2Int>();
        if (tilemapAgua != null)
        {
            Undo.RecordObject(tilemapAgua.transform, "Alinhar Tilemap Water");
            tilemapAgua.transform.position = Vector3.zero; // mesma grade da rua
            DesenharAgua();
            PintarAgua(tilemapAgua);
        }

        // 2. Construções e pontos de interesse
        Transform grupoCasas = CriarGrupo("Casas");
        foreach (var casa in casas)
        {
            ColocarCasa(casa.prefab, casa.esquerda, casa.base_, grupoCasas);
        }

        MontarPraca(CriarGrupo("Praca"));
        MontarEntradaEPostes(CriarGrupo("Entradas e Postes"));
        MontarAcampamentoPesca(CriarGrupo("Acampamento de Pesca"));
        MontarHorta(CriarGrupo("Horta Comunitaria"));
        ocupados.Add(Rect.MinMaxRect(-8f, -1.5f, 10f, 6.5f)); // terreno da horta fica livre para arar

        // 3. Natureza
        Transform natureza = CriarGrupo("Natureza");
        EnfeitarCasas(casas, natureza);
        EnfeitarMargens(natureza);
        EspalharArvores(natureza);
        EspalharRochas(natureza);
        EspalharArbustos(natureza);
        EspalharFlores(natureza);
        TornarMatoCortavel(raiz);
        TornarPedrinhasQuebraveis(raiz);

        Undo.CollapseUndoOperations(grupoUndo);
        EditorSceneManager.MarkSceneDirty(grupo.scene);
        EditorSceneManager.SaveScene(grupo.scene);
        Selection.activeGameObject = grupo;

        Debug.Log($"[Vila] Gerada: {celulasRua.Count} tiles de rua, {raiz.GetComponentsInChildren<Transform>().Length} objetos.");
    }

    [MenuItem("Ferramentas/Vila/Apagar Objetos da Vila Principal")]
    public static void ApagarVila()
    {
        GameObject antigo = GameObject.Find(nomeGrupo);
        if (antigo != null)
        {
            Undo.DestroyObjectImmediate(antigo);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        }
    }

    // ------------------------------------------------------------------
    // Ruas
    // ------------------------------------------------------------------

    internal static void DesenharRuas()
    {
        RetanguloRua(-54, 13, 50, 16);   // avenida principal (começa onde o jogador nasce)
        RetanguloRua(-40, 17, -36, 33);  // estrada para o norte
        RetanguloRua(-5, 7, 13, 22);     // praça central
        RetanguloRua(2, -2, 5, 6);       // ligação praça -> avenida de baixo
        RetanguloRua(-32, -6, 50, -3);   // avenida de baixo
        RetanguloRua(-32, -19, -29, 12); // estrada oeste (liga as duas avenidas e o lago)
        RetanguloRua(47, -6, 50, 16);    // estrada leste (fecha o circuito)
        RetanguloRua(-44, -21, -29, -20); // calçadão na beira do lago
    }

    internal static void RetanguloRua(int x0, int y0, int x1, int y1)
    {
        for (int x = x0; x <= x1; x++)
        {
            for (int y = y0; y <= y1; y++)
            {
                celulasRua.Add(new Vector2Int(x, y));
            }
        }
    }

    internal static void PintarRuas(Tilemap tilemap, Dictionary<int, TileBase> tiles)
    {
        Dictionary<string, int> porMascara = MapaMascaras();

        Undo.RegisterCompleteObjectUndo(tilemap, "Pintar ruas da vila");
        tilemap.ClearAllTiles();

        foreach (Vector2Int c in celulasRua)
        {
            string mascara = NormalizarMascara(MontarMascara(celulasRua, c));
            int indice = porMascara.TryGetValue(mascara, out int encontrado) ? encontrado : indiceMioloRua;

            if (indice == indiceMioloRua && rng.NextDouble() < 0.18)
            {
                int variacao = variacoesMiolo[rng.Next(variacoesMiolo.Length)];
                if (tiles.ContainsKey(variacao))
                {
                    indice = variacao;
                }
            }

            if (tiles.TryGetValue(indice, out TileBase tile))
            {
                tilemap.SetTile(new Vector3Int(c.x, c.y, 0), tile);
            }
        }
    }

    internal static Dictionary<string, int> MapaMascaras()
    {
        var porMascara = new Dictionary<string, int>();
        for (int i = 0; i < mascarasLayout.Length; i++)
        {
            porMascara[NormalizarMascara(mascarasLayout[i])] = i;
        }
        return porMascara;
    }

    internal static string MontarMascara(HashSet<Vector2Int> celulas, Vector2Int c)
    {
        char T(int dx, int dy) => celulas.Contains(new Vector2Int(c.x + dx, c.y + dy)) ? 'G' : 'R';

        return new string(new[]
        {
            T(-1, 1), T(0, 1), T(1, 1),
            T(-1, 0), 'G',     T(1, 0),
            T(-1, -1), T(0, -1), T(1, -1),
        });
    }

    // Canto só conta como vizinho se as duas bordas ao lado dele também forem rua.
    internal static string NormalizarMascara(string m)
    {
        char[] r = m.ToCharArray();
        bool n = r[1] == 'G', o = r[3] == 'G', l = r[5] == 'G', s = r[7] == 'G';

        if (!(n && o)) r[0] = 'R';
        if (!(n && l)) r[2] = 'R';
        if (!(s && o)) r[6] = 'R';
        if (!(s && l)) r[8] = 'R';
        r[4] = 'G';
        return new string(r);
    }

    // Índice do tile = posição da célula na folha (6 colunas, contando de cima).
    internal static Dictionary<int, TileBase> CarregarTilesRua()
    {
        var resultado = new Dictionary<int, TileBase>();

        foreach (string guid in AssetDatabase.FindAssets("t:Tile", new[] { pastaTilesRua }))
        {
            Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(AssetDatabase.GUIDToAssetPath(guid));
            if (tile == null || tile.sprite == null || tile.sprite.texture == null ||
                tile.sprite.texture.name != nomeTexturaRua)
            {
                continue;
            }

            Rect r = tile.sprite.rect;
            int coluna = Mathf.RoundToInt(r.x / 16f);
            int linha = Mathf.RoundToInt((tile.sprite.texture.height - r.y - r.height) / 16f);
            resultado[linha * 6 + coluna] = tile;
        }

        return resultado;
    }

    // ------------------------------------------------------------------
    // Água: lago com margens irregulares + rio de entrada e de saída
    // ------------------------------------------------------------------

    // A folha da água segue o mesmo molde de 47 peças da rua, repetido em
    // 4 quadros de animação lado a lado (6 colunas cada).
    internal const string texturaAgua = "Assets/Tiles/Art/Water and Sand/Tileset_Water.png";
    internal const string pastaAguaAnimada = "Assets/Tiles/Art/Water and Sand/Animados";
    internal const int quadrosAgua = 4;
    internal static readonly int[] variacoesAgua = { 48, 49, 50 };

    internal static void DesenharAgua()
    {
        float ruido = (float)rng.NextDouble() * 100f;

        // Lago: círculos sobrepostos com a borda "tremida" por ruído para parecer natural.
        var lago = new (Vector2 centro, float raio)[]
        {
            (new Vector2(-42f, -31f), 8f),
            (new Vector2(-34f, -34f), 6f),
            (new Vector2(-49f, -28f), 5f),
            (new Vector2(-30f, -29.5f), 3.5f),
            (new Vector2(-53f, -36f), 5f),
        };

        for (int x = -61; x <= -20; x++)
        {
            for (int y = -43; y <= -20; y++)
            {
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                float borda = (Mathf.PerlinNoise(p.x * 0.18f + ruido, p.y * 0.18f) - 0.5f) * 3f;

                foreach (var circulo in lago)
                {
                    if (Vector2.Distance(p, circulo.centro) < circulo.raio + borda)
                    {
                        celulasAgua.Add(new Vector2Int(x, y));
                        break;
                    }
                }
            }
        }

        // Rio que desce do oeste até o lago e rio que sai do lago para o sul.
        Rio(new[]
        {
            new Vector2(-62f, -3f), new Vector2(-54f, -7f), new Vector2(-48f, -12f),
            new Vector2(-49f, -19f), new Vector2(-45f, -26f),
        }, 1.7f, ruido);

        Rio(new[]
        {
            new Vector2(-31f, -34f), new Vector2(-23f, -36f), new Vector2(-16f, -37.5f),
            new Vector2(-11f, -41f), new Vector2(-9f, -46f),
        }, 1.6f, ruido + 30f);

        SuavizarAgua(2);

        // Nada de água em cima ou encostada nas ruas; o calçadão vira a margem.
        // O corte em x -58 / y -42 fica um pouco além do limite da câmera, então a
        // borda reta nunca aparece e o rio parece continuar para fora do mapa.
        celulasAgua.RemoveWhere(c => PertoDeRua(c, 1) || c.x < -58 || c.y < -42);
    }

    // Traça o rio por uma curva suave (Catmull-Rom) passando pelos pontos,
    // com largura que varia um pouco ao longo do caminho.
    internal static void Rio(Vector2[] pontos, float largura, float ruido)
    {
        for (int i = 0; i < pontos.Length - 1; i++)
        {
            Vector2 p0 = pontos[Mathf.Max(i - 1, 0)];
            Vector2 p1 = pontos[i];
            Vector2 p2 = pontos[i + 1];
            Vector2 p3 = pontos[Mathf.Min(i + 2, pontos.Length - 1)];
            int passos = Mathf.CeilToInt(Vector2.Distance(p1, p2) * 4f);

            for (int k = 0; k <= passos; k++)
            {
                float t = k / (float)passos;
                Vector2 p = 0.5f * (2f * p1 + (-p0 + p2) * t +
                                    (2f * p0 - 5f * p1 + 4f * p2 - p3) * t * t +
                                    (-p0 + 3f * p1 - 3f * p2 + p3) * t * t * t);

                float raio = largura + (Mathf.PerlinNoise(p.x * 0.2f + ruido, p.y * 0.2f) - 0.5f) * 1.2f;
                int alcance = Mathf.CeilToInt(raio) + 1;

                for (int dx = -alcance; dx <= alcance; dx++)
                {
                    for (int dy = -alcance; dy <= alcance; dy++)
                    {
                        var c = new Vector2Int(Mathf.FloorToInt(p.x) + dx, Mathf.FloorToInt(p.y) + dy);
                        if (Vector2.Distance(new Vector2(c.x + 0.5f, c.y + 0.5f), p) <= raio)
                        {
                            celulasAgua.Add(c);
                        }
                    }
                }
            }
        }
    }

    // Arredonda a margem: tira pontas soltas de 1 tile e fecha buraquinhos.
    internal static void SuavizarAgua(int passadas)
    {
        for (int k = 0; k < passadas; k++)
        {
            var candidatos = new HashSet<Vector2Int>();
            foreach (Vector2Int c in celulasAgua)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        candidatos.Add(new Vector2Int(c.x + dx, c.y + dy));
                    }
                }
            }

            var nova = new HashSet<Vector2Int>();
            foreach (Vector2Int c in candidatos)
            {
                int vizinhos = 0;
                for (int dx = -1; dx <= 1; dx++)
                {
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        if ((dx != 0 || dy != 0) && celulasAgua.Contains(new Vector2Int(c.x + dx, c.y + dy)))
                        {
                            vizinhos++;
                        }
                    }
                }

                bool agua = celulasAgua.Contains(c);
                if (vizinhos >= 5 || (agua && vizinhos >= 3))
                {
                    nova.Add(c);
                }
            }

            celulasAgua = nova;
        }
    }

    internal static bool PertoDeRua(Vector2Int c, int distancia)
    {
        for (int dx = -distancia; dx <= distancia; dx++)
        {
            for (int dy = -distancia; dy <= distancia; dy++)
            {
                if (celulasRua.Contains(new Vector2Int(c.x + dx, c.y + dy)))
                {
                    return true;
                }
            }
        }
        return false;
    }

    internal static void PintarAgua(Tilemap tilemap)
    {
        Dictionary<int, TileBase> tiles = CarregarTilesAgua();
        if (tiles.Count < 47)
        {
            Debug.LogWarning($"[Vila] Só achei {tiles.Count} peças de água em {texturaAgua}; lago não pintado.");
            return;
        }

        Dictionary<string, int> porMascara = MapaMascaras();

        Undo.RegisterCompleteObjectUndo(tilemap, "Pintar lago");
        tilemap.ClearAllTiles();

        foreach (Vector2Int c in celulasAgua)
        {
            string mascara = NormalizarMascara(MontarMascara(celulasAgua, c));
            int indice = porMascara.TryGetValue(mascara, out int encontrado) ? encontrado : indiceMioloRua;

            if (indice == indiceMioloRua && rng.NextDouble() < 0.15)
            {
                indice = variacoesAgua[rng.Next(variacoesAgua.Length)];
            }

            if (tiles.TryGetValue(indice, out TileBase tile))
            {
                tilemap.SetTile(new Vector3Int(c.x, c.y, 0), tile);
            }
        }
    }

    // Cria (ou atualiza) um AnimatedTile por peça do molde, com os 4 quadros da folha.
    internal static Dictionary<int, TileBase> CarregarTilesAgua()
    {
        var resultado = new Dictionary<int, TileBase>();
        Texture2D textura = AssetDatabase.LoadAssetAtPath<Texture2D>(texturaAgua);
        if (textura == null)
        {
            return resultado;
        }

        var porCelula = new Dictionary<Vector2Int, Sprite>();
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(texturaAgua))
        {
            if (o is Sprite s)
            {
                Rect r = s.rect;
                int coluna = Mathf.FloorToInt((r.x + r.width / 2f) / 16f);
                int linha = Mathf.FloorToInt((textura.height - r.y - r.height / 2f) / 16f);
                porCelula[new Vector2Int(coluna, linha)] = s;
            }
        }

        if (!AssetDatabase.IsValidFolder(pastaAguaAnimada))
        {
            AssetDatabase.CreateFolder("Assets/Tiles/Art/Water and Sand", "Animados");
        }

        for (int indice = 0; indice <= 50; indice++)
        {
            int coluna = indice % 6;
            int linha = indice / 6;

            var quadros = new List<Sprite>();
            for (int q = 0; q < quadrosAgua; q++)
            {
                if (porCelula.TryGetValue(new Vector2Int(q * 6 + coluna, linha), out Sprite s))
                {
                    quadros.Add(s);
                }
            }

            if (quadros.Count == 0)
            {
                continue; // célula vazia do molde (ex.: 47)
            }

            string caminho = $"{pastaAguaAnimada}/Agua_{indice}.asset";
            AnimatedTile tile = AssetDatabase.LoadAssetAtPath<AnimatedTile>(caminho);
            if (tile == null)
            {
                tile = ScriptableObject.CreateInstance<AnimatedTile>();
                AssetDatabase.CreateAsset(tile, caminho);
            }

            tile.m_AnimatedSprites = quadros.ToArray();
            tile.m_MinSpeed = 2.5f;
            tile.m_MaxSpeed = 2.5f;
            tile.m_TileColliderType = Tile.ColliderType.Sprite;
            EditorUtility.SetDirty(tile);
            resultado[indice] = tile;
        }

        AssetDatabase.SaveAssets();
        return resultado;
    }

    // Pedrinhas e moitas baixas na beira d'água (atrás do jogador, sem colisão).
    internal static void EnfeitarMargens(Transform pai)
    {
        string[] enfeites =
        {
            pastaArbustos + "Capim.png", pastaArbustos + "Bambu_Baixo.png",
            pastaArbustos + "Capim.png", pastaRochas + "Pedrinhas.png",
            pastaRochas + "Pedrinhas.png",
        };
        Vector2Int[] direcoes = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

        var ordenadas = new List<Vector2Int>(celulasAgua);
        ordenadas.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));

        foreach (Vector2Int c in ordenadas)
        {
            if (rng.NextDouble() > 0.1)
            {
                continue;
            }

            Vector2Int terra = c + direcoes[rng.Next(direcoes.Length)];
            if (celulasAgua.Contains(terra) || PertoDeRua(terra, 0))
            {
                continue;
            }

            Sprite sprite = PrimeiroSprite(enfeites[rng.Next(enfeites.Length)]);
            Vector2 pe = new Vector2(terra.x + 0.5f, terra.y + 0.15f);
            if (sprite == null || !areaJogavel.Contains(pe))
            {
                continue;
            }

            Rect r = RetanguloBase(sprite, pe);
            if (ocupados.Exists(o => o.Overlaps(r)))
            {
                continue;
            }

            CriarObjetoSprite(sprite.name, sprite, pe, pai, 3, false);
        }
    }

    // ------------------------------------------------------------------
    // Casas
    // ------------------------------------------------------------------

    internal static List<(string, float, float, bool)> PlanejarCasas()
    {
        var casas = new List<(string, float, float, bool)>();

        // Fileira norte: porta virada para a avenida principal (topo da avenida em y = 17).
        AdicionarFileira(casas, -33f, 18f, true, casa3, casa1);
        AdicionarFileira(casas, 15.5f, 18f, true, casa2, casa1, casa4);

        // Fileira sul: porta virada para a avenida de baixo (topo em y = -2).
        AdicionarFileira(casas, -27f, -1f, false, casa4, casa1);
        AdicionarFileira(casas, 11.5f, -1f, false, casa3, casa1, casa2);

        return casas;
    }

    internal static void AdicionarFileira(List<(string, float, float, bool)> casas, float inicio, float base_,
        bool norte, params string[] prefabs)
    {
        float x = inicio;
        foreach (string prefab in prefabs)
        {
            casas.Add((prefab, x, base_, norte));
            x += TamanhoPrefab(prefab).x + 3f;
        }
    }

    internal static void AdicionarCaminhoAtePorta(string prefab, float esquerda, float base_)
    {
        float portaX = esquerda + TamanhoPrefab(prefab).x * fracaoPorta[prefab];
        int a = Mathf.RoundToInt(portaX) - 1;
        int y = Mathf.RoundToInt(base_) - 1; // linha logo abaixo da casa, encostada na avenida

        celulasRua.Add(new Vector2Int(a, y));
        celulasRua.Add(new Vector2Int(a + 1, y));
    }

    internal static void ColocarCasa(string prefab, float esquerda, float base_, Transform pai)
    {
        Vector2 tamanho = TamanhoPrefab(prefab);
        ColocarPrefab(prefab, new Vector2(esquerda + tamanho.x / 2f, base_), pai);
    }

    internal static void EnfeitarCasas(List<(string prefab, float esquerda, float base_, bool norte)> casas, Transform pai)
    {
        foreach (var casa in casas)
        {
            Vector2 tamanho = TamanhoPrefab(casa.prefab);
            float direita = casa.esquerda + tamanho.x;

            // Arbustos nas laterais da casa.
            TentarSprite(pastaArbustos + "Arbusto_Redondo.png", new Vector2(casa.esquerda - 0.9f, casa.base_ + 0.3f), pai, 5, true);
            TentarSprite(pastaArbustos + "Azaleia.png", new Vector2(direita + 0.8f, casa.base_ + 0.3f), pai, 5, true);

            // Barril ou caixote ao lado da porta.
            float portaX = casa.esquerda + tamanho.x * fracaoPorta[casa.prefab];
            float ladoX = portaX + (fracaoPorta[casa.prefab] > 0.6f ? -1.9f : 1.9f);
            string enfeite = rng.NextDouble() < 0.5 ? "Chines_Tonel.png" : "Chines_Caixote_Aberto.png";
            TentarSprite(pastaProps + enfeite, new Vector2(ladoX, casa.base_ + 0.1f), pai, 5, true);

            // Canteiro de flores na frente.
            CanteiroFlores(new Vector2(direita + 1.5f, casa.base_ + 2.2f), 3, 0.7f, pai);
        }
    }

    // ------------------------------------------------------------------
    // Praça, entradas, acampamento e horta
    // ------------------------------------------------------------------

    internal static void MontarPraca(Transform pai)
    {
        ColocarPrefab(pocoPrefab, new Vector2(4.5f, 14.2f), pai);
        ColocarPrefab(quadroAvisosPrefab, new Vector2(0.5f, 20.6f), pai);

        GameObject bancoEsq = ColocarSprite(pastaProps + "Chines_Banco_Pedra.png", new Vector2(1.4f, 14.4f), pai, 5, true);
        GameObject bancoDir = ColocarSprite(pastaProps + "Chines_Banco_Pedra.png", new Vector2(7.6f, 14.4f), pai, 5, true);
        if (bancoDir != null) bancoDir.GetComponent<SpriteRenderer>().flipX = true;
        _ = bancoEsq;

        // Barraca de feira (leste).
        ColocarSprite(pastaProps + "Chines_Barraca.png", new Vector2(10.4f, 19.2f), pai, 5, true);
        ColocarSprite(pastaProps + "Chines_Caixote_Aberto.png", new Vector2(13.0f, 19.2f), pai, 5, true);
        ColocarSprite(pastaProps + "Chines_Tonel.png", new Vector2(7.9f, 19.2f), pai, 5, true);
        ColocarSprite(pastaProps + "Chines_Cesto_Bambu.png", new Vector2(8.2f, 18.4f), pai, 5, false);

        // Barraca de feira (oeste).
        ColocarSprite(pastaProps + "Chines_Barraca.png", new Vector2(-1.4f, 8.6f), pai, 5, true);
        ColocarSprite(pastaProps + "Chines_Saco_Arroz.png", new Vector2(-3.8f, 8.6f), pai, 5, true);
        ColocarPrefab(caixotePrefab, new Vector2(1.0f, 8.6f), pai);
        ColocarSprite(pastaProps + "Chines_Vaso_Bonsai.png", new Vector2(-3.6f, 7.8f), pai, 5, false);

        // Estandartes roxos marcando as entradas da praça.
        foreach (Vector2 p in new[] { new Vector2(-5.8f, 17.3f), new Vector2(-5.8f, 8.2f), new Vector2(14.8f, 17.3f), new Vector2(14.8f, 8.2f) })
        {
            ColocarSprite(pastaProps + "Chines_Estandarte.png", p, pai, 5, true);
        }

        // Postes nos quatro cantos da praça.
        foreach (Vector2 p in new[] { new Vector2(-3.6f, 21.4f), new Vector2(12.4f, 21.4f), new Vector2(-3.6f, 7.4f), new Vector2(12.4f, 7.4f) })
        {
            ColocarPoste(p, pai);
        }

        // Vasos de planta perto do poço.
        ColocarSprite(pastaProps + "Plant_2.png", new Vector2(2.6f, 13.4f), pai, 5, false);
        ColocarSprite(pastaProps + "Plant_2.png", new Vector2(6.4f, 13.4f), pai, 5, false);
    }

    internal static void MontarEntradaEPostes(Transform pai)
    {
        // Entrada oeste (onde o jogador chega da fazenda).
        ColocarPrefab(placaPrefab, new Vector2(-46.5f, 17.4f), pai);
        ColocarPoste(new Vector2(-43f, 17.3f), pai);
        ColocarPoste(new Vector2(-43f, 9.3f), pai);
        ColocarSprite(pastaProps + "Chines_Estandarte.png", new Vector2(-48.5f, 17.3f), pai, 5, true);
        ColocarSprite(pastaProps + "Chines_Estandarte.png", new Vector2(-48.5f, 9.3f), pai, 5, true);

        // Fim da estrada norte.
        ColocarPrefab(placaPrefab, new Vector2(-42.3f, 32.2f), pai);

        // Postes ao longo das avenidas (só onde couber).
        foreach (float x in new[] { -20.25f, -10.5f, 27.8f, 36.3f })
        {
            TentarPoste(new Vector2(x, 17.3f), pai);
        }

        foreach (float x in new[] { -20f, -4f, 10f, 25f, 40f })
        {
            TentarPoste(new Vector2(x, -10.6f), pai);
        }

        TentarPoste(new Vector2(-34f, 4f), pai);
        TentarPoste(new Vector2(52.3f, 5f), pai);
    }

    internal static void MontarAcampamentoPesca(Transform pai)
    {
        GameObject fogueira = ColocarFogueira(new Vector2(-38f, -17.8f), pai);
        _ = fogueira;

        ColocarSprite(pastaProps + "Chines_Tronco_Assento.png", new Vector2(-40.8f, -18.1f), pai, 5, true);
        ColocarSprite(pastaProps + "Chines_Tronco_Assento.png", new Vector2(-35.2f, -18.1f), pai, 5, true);
        ColocarSprite(pastaProps + "Chines_Tronco_Assento.png", new Vector2(-38f, -15.6f), pai, 5, true);

        ColocarPrefab(caixoteAguaPrefab, new Vector2(-26.4f, -20.6f), pai);
        ColocarSprite(pastaProps + "Chines_Tonel.png", new Vector2(-24.6f, -20.6f), pai, 5, true);
        ColocarSprite(pastaProps + "Chines_Saco_Arroz.png", new Vector2(-25.4f, -18.6f), pai, 5, true);
        ColocarSprite(pastaProps + "Chines_Cesto_Bambu.png", new Vector2(-43.2f, -18.6f), pai, 5, false);
        ColocarPrefab(placaPrefab, new Vector2(-26.5f, -16.5f), pai);
    }

    internal static void MontarHorta(Transform pai)
    {
        // A área entre a praça e a avenida de baixo fica livre para plantar;
        // só marcamos as bordas com feno, sacos e um toco.
        ColocarPrefab(fenoPrefab, new Vector2(-7f, 4.2f), pai);
        ColocarPrefab(fenoPrefab, new Vector2(9f, 4.6f), pai);
        ColocarSprite(pastaProps + "Chines_Saco_Arroz.png", new Vector2(-6.2f, 2.6f), pai, 5, true);
        ColocarSprite(pastaProps + "Chines_Cesto_Bambu.png", new Vector2(8.2f, 2.8f), pai, 5, false);
        ColocarSprite(pastaProps + "Chines_Tronco_Assento.png", new Vector2(9.2f, 0.2f), pai, 5, true);
    }

    internal static void ColocarPoste(Vector2 pe, Transform pai)
    {
        GameObject poste = ColocarPrefab(postePrefab, pe, pai);
        if (poste == null)
        {
            return;
        }

        float altura = TamanhoPrefab(postePrefab).y;
        CriarLuz(poste.transform, new Vector3(pe.x, pe.y + altura * 0.75f, 0f), 5.5f,
            new Color(1f, 0.82f, 0.55f), 0.9f, false);
    }

    internal static void TentarPoste(Vector2 pe, Transform pai)
    {
        Vector2 tamanho = TamanhoPrefab(postePrefab);
        Rect base_ = new Rect(pe.x - 0.6f, pe.y, 1.2f, 1.2f);
        Rect visual = new Rect(pe.x - tamanho.x * 0.3f, pe.y, tamanho.x * 0.6f, tamanho.y);

        if (Livre(base_, visual, 0.1f))
        {
            ColocarPoste(pe, pai);
        }
    }

    internal static GameObject ColocarFogueira(Vector2 pe, Transform pai)
    {
        Sprite[] quadros = SpritesOrdenados(pastaProps + "Chines_Fogueira.png", 32);
        if (quadros.Length == 0)
        {
            return ColocarSprite(pastaProps + "Fireplace_1.png", pe, pai, 5, true);
        }

        GameObject fogueira = CriarObjetoSprite("Fogueira", quadros[0], pe, pai, 5, true);
        fogueira.AddComponent<AnimacaoSprite>().Configurar(quadros, 10f);
        CriarLuz(fogueira.transform, new Vector3(pe.x, pe.y + 0.8f, 0f), 6f, new Color(1f, 0.6f, 0.3f), 1.1f, true);
        return fogueira;
    }

    internal static void CriarLuz(Transform pai, Vector3 posicao, float raio, Color cor, float intensidade, bool fogo)
    {
        var go = new GameObject("Luz");
        go.transform.SetParent(pai, true);
        go.transform.position = posicao;

        Light2D luz = go.AddComponent<Light2D>();
        luz.lightType = Light2D.LightType.Point;
        luz.pointLightOuterRadius = raio;
        luz.pointLightInnerRadius = raio * 0.15f;
        luz.color = cor;
        luz.intensity = 0f; // a LuzNoturna liga quando escurece

        go.AddComponent<LuzNoturna>().Configurar(intensidade, fogo);
    }

    // ------------------------------------------------------------------
    // Natureza
    // ------------------------------------------------------------------

    internal static void EspalharArvores(Transform pai)
    {
        // Floresta densa nas bordas, bosques mais abertos no meio.
        EspalharArvoresEm(Rect.MinMaxRect(-53f, 26.5f, 71.5f, 34.5f), 140, 2.6f, 0f, pai);   // norte
        EspalharArvoresEm(Rect.MinMaxRect(53f, -37.5f, 71.5f, 26.5f), 120, 2.6f, 0f, pai);   // leste
        EspalharArvoresEm(Rect.MinMaxRect(-53f, 19f, -42f, 26.5f), 30, 2.6f, 0f, pai);       // noroeste
        EspalharArvoresEm(Rect.MinMaxRect(-53f, -16f, -34f, 7f), 70, 2.8f, 0f, pai);        // oeste (perto do lago)
        EspalharArvoresEm(Rect.MinMaxRect(-27f, -37.5f, 53f, -12.5f), 140, 3.2f, 0.65f, pai);  // sul (campo aberto no meio)
    }

    internal static void EspalharArvoresEm(Rect zona, int tentativas, float distanciaMinima, float chanceCampoAberto, Transform pai)
    {
        // Retângulo no meio do sul que fica mais vazio (campo para plantar / explorar).
        Rect campo = Rect.MinMaxRect(6f, -34f, 40f, -12f);

        for (int i = 0; i < tentativas; i++)
        {
            Vector2 pe = PontoAleatorio(zona);

            if (campo.Contains(pe) && rng.NextDouble() < chanceCampoAberto)
            {
                continue;
            }

            if (MuitoPerto(pe, arvoresColocadas, distanciaMinima))
            {
                continue;
            }

            string prefab = arvoresPrefab[rng.Next(arvoresPrefab.Length)];
            Vector2 tamanho = TamanhoPrefab(prefab);
            Rect base_ = new Rect(pe.x - 0.9f, pe.y, 1.8f, 1.4f);
            Rect visual = new Rect(pe.x - tamanho.x * 0.35f, pe.y, tamanho.x * 0.7f, tamanho.y * 0.8f);

            if (!Livre(base_, visual, 0.4f))
            {
                continue;
            }

            if (ColocarPrefab(prefab, pe, pai) != null)
            {
                arvoresColocadas.Add(pe);
            }
        }
    }

    internal static void EspalharRochas(Transform pai)
    {
        string[] pedrasSoltas = { "Pedrinhas.png", "Pedra_Jardim.png", "Pedrinhas.png", "Capim.png" };
        Rect[] zonas =
        {
            Rect.MinMaxRect(-27f, -37.5f, 53f, -10f),
            Rect.MinMaxRect(53f, -37.5f, 71.5f, 26.5f),
            Rect.MinMaxRect(-53f, -16f, -34f, 10f),
        };

        // Pedras que dá para minerar (prefab com Rock).
        for (int i = 0, colocadas = 0; i < 60 && colocadas < 12; i++)
        {
            Vector2 pe = PontoAleatorio(zonas[rng.Next(zonas.Length)]);
            Rect r = new Rect(pe.x - 0.6f, pe.y, 1.2f, 1f);
            if (Livre(r, r, 0.4f) && ColocarPrefab(rochaPrefab, pe, pai) != null)
            {
                colocadas++;
            }
        }

        // Pedrinhas decorativas.
        for (int i = 0; i < 70; i++)
        {
            Vector2 pe = PontoAleatorio(zonas[rng.Next(zonas.Length)]);
            TentarSprite(pastaRochas + pedrasSoltas[rng.Next(pedrasSoltas.Length)], pe, pai, 5, true);
        }

        // As pedras de jardim (Taihu) também quebram com a picareta e soltam pedra.
        var dropPedra = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Sprites/Drops/Prefab/Stone.prefab");
        int camadaPedra = LayerMask.NameToLayer("Stone");
        foreach (Transform filho in pai)
        {
            if (!filho.name.StartsWith("Pedra_Jardim") || filho.GetComponent<Stone>() != null) continue;
            if (camadaPedra >= 0) filho.gameObject.layer = camadaPedra;
            filho.gameObject.AddComponent<Stone>().DefinirDrop(dropPedra);
        }
    }

    // Todo capim e bambu baixo da cena (venha de onde vier: margens, pedras
    // soltas, arbustos) vira mato atravessável que a espada corta.
    // Pedrinhas de enfeite: quebram com 1 golpe de picareta e não soltam nada.
    internal static void TornarPedrinhasQuebraveis(Transform raiz)
    {
        int camadaPedra = LayerMask.NameToLayer("Stone");
        foreach (Transform t in raiz.GetComponentsInChildren<Transform>(true))
        {
            if (!t.name.StartsWith("Pedrinhas") || t.GetComponent<Stone>() != null)
            {
                continue;
            }
            if (t.GetComponent<Collider2D>() == null)
            {
                var gatilho = t.gameObject.AddComponent<BoxCollider2D>();   // só para a picareta achar
                gatilho.isTrigger = true;
                gatilho.size = new Vector2(0.8f, 0.5f);
                gatilho.offset = new Vector2(0f, 0.25f);
            }
            if (camadaPedra >= 0) t.gameObject.layer = camadaPedra;
            var pedra = t.gameObject.AddComponent<Stone>();
            pedra.DefinirResistencia(1);
            pedra.DefinirDrop(null);
        }
    }

    internal static void TornarMatoCortavel(Transform raiz)
    {
        foreach (Transform t in raiz.GetComponentsInChildren<Transform>(true))
        {
            if (!(t.name.StartsWith("Capim") || t.name.StartsWith("Bambu_Baixo")) || t.GetComponent<MatoCortavel>() != null)
            {
                continue;
            }
            foreach (Collider2D c in t.GetComponents<Collider2D>())
            {
                Object.DestroyImmediate(c);
            }
            var gatilho = t.gameObject.AddComponent<BoxCollider2D>();
            gatilho.isTrigger = true;
            gatilho.size = new Vector2(0.9f, 0.6f);
            gatilho.offset = new Vector2(0f, 0.3f);
            t.gameObject.AddComponent<MatoCortavel>();
            var desenho = t.GetComponent<SpriteRenderer>();
            if (desenho != null) desenho.sortingOrder = 3;
        }
    }

    internal static void EspalharArbustos(Transform pai)
    {
        string[] arbustos =
        {
            "Arbusto_Redondo.png", "Azaleia.png", "Bambu_Baixo.png", "Arbusto_Redondo.png",
            "Capim.png", "Capim.png", "Pedrinhas.png",
        };

        for (int i = 0; i < 260; i++)
        {
            Vector2 pe = PontoAleatorio(areaJogavel);
            string arbusto = arbustos[rng.Next(arbustos.Length)];
            // Arbustos grandes têm colisão; capim e bambu baixo a jogadora
            // atravessa, e a espada corta (como o mato alto).
            bool grande = arbusto.StartsWith("Arbusto") || arbusto.StartsWith("Azaleia");
            GameObject criado = TentarSprite(pastaArbustos + arbusto, pe, pai, grande ? 5 : 3, grande);
            if (criado != null && (arbusto.StartsWith("Capim") || arbusto.StartsWith("Bambu")))
            {
                var gatilho = criado.AddComponent<BoxCollider2D>();
                gatilho.isTrigger = true;
                gatilho.size = new Vector2(0.9f, 0.6f);
                gatilho.offset = new Vector2(0f, 0.3f);
                criado.AddComponent<MatoCortavel>();
            }
        }

        // Moitas de mato alto em grupinhos: cenário que dá para cortar com a espada.
        for (int i = 0, grupos = 0; i < 200 && grupos < 45; i++)
        {
            Vector2 centro = PontoAleatorio(areaJogavel);
            int quantidade = 2 + rng.Next(3);
            bool colocou = false;
            for (int k = 0; k < quantidade; k++)
            {
                Vector2 pe = centro + new Vector2((float)rng.NextDouble() * 1.6f - 0.8f, (float)rng.NextDouble() * 1.0f - 0.5f);
                Rect r = new Rect(pe.x - 0.5f, pe.y, 1f, 0.6f);
                string prefab = rng.Next(3) == 0 ? ArteNaturezaChinesa.MatoFlorido : ArteNaturezaChinesa.Mato;
                if (Livre(r, r, 0.1f) && ColocarPrefab(prefab, pe, pai) != null)
                {
                    colocou = true;
                }
            }
            if (colocou) grupos++;
        }
    }

    internal static void EspalharFlores(Transform pai)
    {
        for (int i = 0; i < 110; i++)
        {
            CanteiroFlores(PontoAleatorio(areaJogavel), 3 + rng.Next(5), 1.6f, pai);
        }
    }

    internal static void CanteiroFlores(Vector2 centro, int quantidade, float raio, Transform pai)
    {
        for (int i = 0; i < quantidade; i++)
        {
            Vector2 pe = centro + new Vector2(
                (float)(rng.NextDouble() * 2 - 1) * raio,
                (float)(rng.NextDouble() * 2 - 1) * raio * 0.6f);

            string folha = rng.NextDouble() < 0.5 ? "Flowers_Red" : "Flowers_White";
            Texture2D textura = AssetDatabase.LoadAssetAtPath<Texture2D>(pastaProps + "Animation/" + folha + ".png");
            if (textura == null)
            {
                continue;
            }

            Rect r = new Rect(pe.x - 0.9f, pe.y, 1.8f, 1.2f);
            if (!Livre(r, r, 0.1f))
            {
                continue;
            }

            // Ordem 3: flores ficam sempre atrás do jogador, sem colisão.
            var flor = new GameObject(folha);
            flor.transform.SetParent(pai, false);
            flor.transform.position = new Vector3(pe.x, pe.y, 0f);
            SpriteRenderer sr = flor.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 3;
            if (materialSprites != null)
            {
                sr.sharedMaterial = materialSprites;
            }
            flor.AddComponent<FlorAnimada>().Configurar(textura, rng.Next(3), 4f);
            ocupados.Add(r);
        }
    }

    // ------------------------------------------------------------------
    // Colocação e checagem de espaço livre
    // ------------------------------------------------------------------

    // "base_" é a área do pé (colisão com rua/água/outros), "visual" é a área do
    // desenho que não pode cobrir casas e outros objetos grandes.
    internal static bool Livre(Rect base_, Rect visual, float margemRua)
    {
        if (!areaJogavel.Contains(base_.min) || !areaJogavel.Contains(base_.max))
        {
            return false;
        }

        Vector2 centro = base_.center;
        if (Vector2.Distance(centro, posicaoPortal) < 5f || Vector2.Distance(centro, posicaoNascimento) < 3f)
        {
            return false;
        }

        // Rua ou caminho por baixo (com margem).
        for (int x = Mathf.FloorToInt(base_.xMin - margemRua); x <= Mathf.FloorToInt(base_.xMax + margemRua); x++)
        {
            for (int y = Mathf.FloorToInt(base_.yMin - margemRua); y <= Mathf.FloorToInt(base_.yMax + margemRua); y++)
            {
                if (celulasRua.Contains(new Vector2Int(x, y)))
                {
                    return false;
                }
            }
        }

        // Água (com uma célula de margem para não ficar dentro do lago).
        if (tilemapAgua != null)
        {
            // Testa pontos no mundo: o Tilemap da água tem deslocamento próprio
            // (Grid em 1,1), então a célula não é igual à posição no mundo.
            for (float x = base_.xMin - 1f; x <= base_.xMax + 1f; x += 0.5f)
            {
                for (float y = base_.yMin - 1f; y <= base_.yMax + 1f; y += 0.5f)
                {
                    if (tilemapAgua.HasTile(tilemapAgua.WorldToCell(new Vector3(x, y, 0f))))
                    {
                        return false;
                    }
                }
            }
        }

        foreach (Rect r in ocupados)
        {
            if (r.Overlaps(base_) || r.Overlaps(visual))
            {
                return false;
            }
        }

        return true;
    }

    internal static GameObject TentarSprite(string caminho, Vector2 pe, Transform pai, int ordem, bool colisor)
    {
        Sprite sprite = PrimeiroSprite(caminho);
        if (sprite == null)
        {
            return null;
        }

        Rect r = RetanguloBase(sprite, pe);
        return Livre(r, r, 0.2f) ? CriarObjetoSprite(NomeArquivo(caminho), sprite, pe, pai, ordem, colisor) : null;
    }

    internal static GameObject ColocarSprite(string caminho, Vector2 pe, Transform pai, int ordem, bool colisor)
    {
        Sprite sprite = PrimeiroSprite(caminho);
        if (sprite == null)
        {
            Debug.LogWarning($"[Vila] Sprite não encontrado: {caminho}");
            return null;
        }

        return CriarObjetoSprite(NomeArquivo(caminho), sprite, pe, pai, ordem, colisor);
    }

    // "pe" = ponto do meio da base do desenho (onde o objeto encosta no chão).
    internal static GameObject CriarObjetoSprite(string nome, Sprite sprite, Vector2 pe, Transform pai, int ordem, bool colisor)
    {
        var go = new GameObject(nome);
        go.transform.SetParent(pai, false);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = ordem;
        if (materialSprites != null)
        {
            sr.sharedMaterial = materialSprites;
        }

        Bounds b = sprite.bounds;
        go.transform.position = new Vector3(pe.x - b.center.x, pe.y - b.min.y, 0f);

        if (colisor)
        {
            BoxCollider2D box = go.AddComponent<BoxCollider2D>();
            box.size = new Vector2(b.size.x * 0.9f, Mathf.Clamp(b.size.y * 0.45f, 0.4f, 1.2f));   // pegada do objeto em 3/4
            box.offset = new Vector2(b.center.x, b.min.y + box.size.y / 2f);
        }

        ocupados.Add(new Rect(pe.x - b.size.x / 2f, pe.y, b.size.x, b.size.y));
        return go;
    }

    internal static GameObject ColocarPrefab(string caminho, Vector2 pe, Transform pai)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(caminho);
        if (prefab == null)
        {
            Debug.LogWarning($"[Vila] Prefab não encontrado: {caminho}");
            return null;
        }

        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, pai);
        go.transform.position = Vector3.zero;

        Bounds b = LimitesDoDesenho(go);
        go.transform.position = new Vector3(pe.x - b.center.x, pe.y - b.min.y, 0f);

        ocupados.Add(new Rect(pe.x - b.size.x / 2f, pe.y, b.size.x, b.size.y));
        return go;
    }

    internal static Bounds LimitesDoDesenho(GameObject go)
    {
        SpriteRenderer[] renderers = go.GetComponentsInChildren<SpriteRenderer>();
        if (renderers.Length == 0)
        {
            return new Bounds(go.transform.position, Vector3.one);
        }

        // Usa o sprite (não o renderer) para não depender da cena já ter atualizado os bounds.
        Bounds b = SpriteBoundsMundo(renderers[0]);
        for (int i = 1; i < renderers.Length; i++)
        {
            b.Encapsulate(SpriteBoundsMundo(renderers[i]));
        }
        return b;
    }

    internal static Bounds SpriteBoundsMundo(SpriteRenderer sr)
    {
        if (sr.sprite == null)
        {
            return new Bounds(sr.transform.position, Vector3.zero);
        }

        Bounds local = sr.sprite.bounds;
        Vector3 escala = sr.transform.lossyScale;
        Vector3 centro = sr.transform.TransformPoint(local.center);
        return new Bounds(centro, Vector3.Scale(local.size, new Vector3(Mathf.Abs(escala.x), Mathf.Abs(escala.y), 1f)));
    }

    internal static readonly Dictionary<string, Vector2> cacheTamanhos = new Dictionary<string, Vector2>();

    internal static Vector2 TamanhoPrefab(string caminho)
    {
        if (cacheTamanhos.TryGetValue(caminho, out Vector2 tamanho))
        {
            return tamanho;
        }

        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(caminho);
        SpriteRenderer sr = prefab != null ? prefab.GetComponentInChildren<SpriteRenderer>() : null;
        tamanho = sr != null && sr.sprite != null
            ? (Vector2)Vector3.Scale(sr.sprite.bounds.size, sr.transform.lossyScale)
            : Vector2.one;

        cacheTamanhos[caminho] = tamanho;
        return tamanho;
    }

    internal static Rect RetanguloBase(Sprite sprite, Vector2 pe)
    {
        Vector2 tamanho = sprite.bounds.size;
        return new Rect(pe.x - tamanho.x / 2f, pe.y, tamanho.x, Mathf.Max(0.5f, tamanho.y * 0.6f));
    }

    internal static Sprite PrimeiroSprite(string caminho)
    {
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(caminho))
        {
            if (o is Sprite s)
            {
                return s;
            }
        }
        return null;
    }

    internal static Dictionary<string, Sprite> CarregarSprites(string caminho)
    {
        var resultado = new Dictionary<string, Sprite>();
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(caminho))
        {
            if (o is Sprite s)
            {
                resultado[s.name] = s;
            }
        }
        return resultado;
    }

    // Sprites de uma folha de animação em ordem (Nome_0, Nome_1...), só os do tamanho do quadro.
    internal static Sprite[] SpritesOrdenados(string caminho, int tamanhoQuadro)
    {
        var lista = new List<Sprite>(CarregarSprites(caminho).Values);
        lista.RemoveAll(s => Mathf.RoundToInt(s.rect.width) != tamanhoQuadro);
        lista.Sort((a, b) => a.rect.x.CompareTo(b.rect.x));
        return lista.ToArray();
    }

    internal static Material BuscarMaterialSprites()
    {
        GameObject casa = AssetDatabase.LoadAssetAtPath<GameObject>(casa1);
        SpriteRenderer sr = casa != null ? casa.GetComponentInChildren<SpriteRenderer>() : null;
        return sr != null ? sr.sharedMaterial : null;
    }

    internal static Tilemap BuscarTilemap(string nome)
    {
        foreach (Tilemap t in Object.FindObjectsByType<Tilemap>())
        {
            if (t.gameObject.name == nome)
            {
                return t;
            }
        }
        return null;
    }

    internal static Transform CriarGrupo(string nome)
    {
        var go = new GameObject(nome);
        go.transform.SetParent(raiz, false);
        return go.transform;
    }

    internal static Vector2 PontoAleatorio(Rect zona)
    {
        return new Vector2(
            zona.xMin + (float)rng.NextDouble() * zona.width,
            zona.yMin + (float)rng.NextDouble() * zona.height);
    }

    internal static bool MuitoPerto(Vector2 p, List<Vector2> pontos, float distancia)
    {
        foreach (Vector2 q in pontos)
        {
            if ((p - q).sqrMagnitude < distancia * distancia)
            {
                return true;
            }
        }
        return false;
    }

    internal static string NomeArquivo(string caminho)
    {
        return System.IO.Path.GetFileNameWithoutExtension(caminho);
    }
}
#endif
