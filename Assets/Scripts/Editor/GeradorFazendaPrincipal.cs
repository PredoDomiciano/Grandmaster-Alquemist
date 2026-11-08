#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using V = GeradorVilaPrincipal;

// Refaz a cena MainFarm (fazenda principal) usando as mesmas ferramentas da
// vila: estradas com autotile, rio com margem e água animada, colocação de
// objetos com checagem de espaço.
//
// Layout: casa da jogadora a oeste e uma estrada só, até a saída para a vila
// (leste, é o único caminho para fora), campo de cultivo grande ao sul da casa
// (com um canteiro já arado), rio descendo pelo leste até um lago, ponte de
// pedra levando ao pomar e ao celeiro, muito mato e coisas para quebrar.
//
// Menu: Ferramentas/Fazenda/Gerar Fazenda Principal (fora do Play).
// Mantém jogadora, câmera, HUD, FarmSystem e limites do mapa.
public static class GeradorFazendaPrincipal
{
    private const string Cena = "Assets/Scenes/MainFarm.unity";
    private const string NomeGrupo = "Fazenda_Gerada";
    private const string NomePonte = "Ponte";
    private const int Semente = 2027;

    private const string Celeiro = V.casa1;        // casa pequena de madeira
    private const string CasaJogadora = V.casa4;   // casa da fazenda (estilo chinês)

    // Campo de cultivo: fica sem objetos para a jogadora arar à vontade.
    private static readonly RectInt Campo = new RectInt(-45, -8, 26, 17);       // x -45..-20, y -8..8
    // Ponte de pedra sobre o rio, na estrada principal.
    private static readonly RectInt Ponte = new RectInt(15, 11, 12, 4);

    [MenuItem("Ferramentas/Fazenda/Gerar Fazenda Principal")]
    public static void Gerar()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Fazenda", "Saia do modo Play antes de gerar.", "Ok");
            return;
        }

        Scene cena = SceneManager.GetActiveScene();
        if (cena.path != Cena)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }
            cena = EditorSceneManager.OpenScene(Cena);
        }

        Tilemap estrada = V.BuscarTilemap("Road");
        Tilemap agua = V.BuscarTilemap("Water");
        Tilemap grama = V.BuscarTilemap("Tilemap_Grass");
        if (estrada == null || agua == null || grama == null)
        {
            EditorUtility.DisplayDialog("Fazenda", "Não achei os Tilemaps Road / Water / Tilemap_Grass na MainFarm.", "Ok");
            return;
        }

        LimparFazendaAntiga(cena);

        V.rng = new System.Random(Semente);
        V.ocupados = new List<Rect>();
        V.arvoresColocadas = new List<Vector2>();
        V.materialSprites = V.BuscarMaterialSprites();
        V.tilemapAgua = agua;
        V.raiz = new GameObject(NomeGrupo).transform;

        // 1. Estradas
        V.celulasRua = new HashSet<Vector2Int>();
        V.RetanguloRua(-42, 11, 72, 14);  // estrada única: casa → ponte → saída para a vila
        V.AdicionarCaminhoAtePorta(CasaJogadora, -44f, 16f);
        estrada.transform.position = Vector3.zero;
        V.PintarRuas(estrada, V.CarregarTilesRua());

        // 2. Rio e lago
        agua.transform.position = Vector3.zero;
        V.celulasAgua = new HashSet<Vector2Int>();
        DesenharRio();
        V.PintarAgua(agua);
        PintarPonte(estrada);

        // 3. Campo de cultivo (reservado e livre: a jogadora ara onde quiser)
        V.ocupados.Add(new Rect(Campo.x, Campo.y, Campo.width, Campo.height));
        DesfazerTerraArada(grama);

        // 4. Construções e pontos de interesse
        Transform casas = V.CriarGrupo("Casas");
        V.ColocarCasa(CasaJogadora, -44f, 16f, casas);
        V.ColocarCasa(Celeiro, 42.75f, 23f, casas);

        MontarQuintal(V.CriarGrupo("Quintal"));
        MontarBordaDoCampo(V.CriarGrupo("Campo de Cultivo"));
        MontarPostes(V.CriarGrupo("Postes"));
        MontarCantoDePesca(V.CriarGrupo("Canto de Pesca"));

        // 5. Natureza
        Transform natureza = V.CriarGrupo("Natureza");
        PlantarPomar(V.CriarGrupo("Pomar"));
        V.EnfeitarMargens(natureza);
        V.EspalharArvoresEm(Rect.MinMaxRect(-53f, 26f, 12f, 34.5f), 110, 2.6f, 0f, natureza);   // norte (oeste do rio)
        V.EspalharArvoresEm(Rect.MinMaxRect(-53f, -37.5f, 24f, -13f), 140, 2.8f, 0f, natureza); // sul
        V.EspalharArvoresEm(Rect.MinMaxRect(52f, -37.5f, 71.5f, 8f), 70, 2.6f, 0f, natureza);   // sudeste
        V.EspalharArvoresEm(Rect.MinMaxRect(-12f, -12f, 12f, 8f), 40, 3.2f, 0f, natureza);      // bosque no meio
        V.EspalharArvoresEm(Rect.MinMaxRect(-12f, 16f, 13f, 26f), 25, 3.2f, 0f, natureza);      // bosque ao norte da estrada
        // Várias passadas: a fazenda é cheia de mato e de coisas para quebrar.
        for (int i = 0; i < 3; i++)
        {
            V.EspalharRochas(natureza);
            V.EspalharArbustos(natureza);
        }
        V.EspalharFlores(natureza);
        V.TornarMatoCortavel(V.raiz);
        V.TornarPedrinhasQuebraveis(V.raiz);
        ArteBalancoArvores.AnimarObjetosDaCena();
        GeradorEscola.Saida(V.raiz, "Saida para a Vila", new Vector2(70.5f, 12.5f), new Vector2(1.4f, 5f), "MainVillage");

        EditorSceneManager.MarkSceneDirty(cena);
        EditorSceneManager.SaveScene(cena);
        Debug.Log($"[Fazenda] Fazenda gerada: {V.celulasRua.Count} tiles de estrada, {V.celulasAgua.Count} de água, " +
                  $"{V.raiz.GetComponentsInChildren<Transform>().Length} objetos. Cena salva.");
    }

    private static void LimparFazendaAntiga(Scene cena)
    {
        string[] antigos = { "Trees", "Rocks", "Houses", "Decoration", "Bushes", "Enemies", "Objects", "Exit", "Exit (1)", NomeGrupo, NomePonte };
        foreach (GameObject obj in cena.GetRootGameObjects())
        {
            if (System.Array.IndexOf(antigos, obj.name) >= 0)
            {
                Object.DestroyImmediate(obj);
            }
        }

        foreach (string nome in new[] { NomePonte, NomePonte + " Frente", NomePonte + " Sombra" })
        {
            GameObject ponteAntiga;
            while ((ponteAntiga = GameObject.Find(nome)) != null)
            {
                Object.DestroyImmediate(ponteAntiga);
            }
        }
    }

    // ------------------------------------------------------------------
    // Água
    // ------------------------------------------------------------------

    private static void DesenharRio()
    {
        float ruido = (float)V.rng.NextDouble() * 100f;

        // Rio que entra pelo norte e desce serpenteando pelo leste.
        V.Rio(new[]
        {
            new Vector2(22f, 42f), new Vector2(19f, 31f), new Vector2(23f, 21f),
            new Vector2(20f, 9f), new Vector2(24f, -1f), new Vector2(29f, -11f),
            new Vector2(36f, -20f),
        }, 1.9f, ruido);

        // Lago no sudeste, com borda irregular.
        var lago = new (Vector2 centro, float raio)[]
        {
            (new Vector2(38f, -25f), 6.5f),
            (new Vector2(45f, -23f), 5f),
            (new Vector2(41f, -30f), 4.5f),
        };

        for (int x = 28; x <= 54; x++)
        {
            for (int y = -38; y <= -14; y++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f);
                float borda = (Mathf.PerlinNoise(p.x * 0.2f + ruido, p.y * 0.2f) - 0.5f) * 2.6f;
                foreach (var c in lago)
                {
                    if (Vector2.Distance(p, c.centro) < c.raio + borda)
                    {
                        V.celulasAgua.Add(new Vector2Int(x, y));
                        break;
                    }
                }
            }
        }

        // Saída do lago para o sul.
        V.Rio(new[] { new Vector2(43f, -31f), new Vector2(47f, -38f), new Vector2(49f, -46f) }, 1.6f, ruido + 40f);

        V.SuavizarAgua(2);

        // Na ponte a água chega até a borda da estrada; no resto, fica uma
        // faixa de margem. Também corta além dos limites da câmera.
        V.celulasAgua.RemoveWhere(c =>
            V.celulasRua.Contains(c) ||
            (!NaRegiaoDaPonte(c) && V.PertoDeRua(c, 1)) ||
            c.y < -42 || c.y > 40);
    }

    private static bool NaRegiaoDaPonte(Vector2Int c)
    {
        return c.x >= Ponte.xMin && c.x < Ponte.xMax && c.y >= Ponte.yMin - 2 && c.y < Ponte.yMax + 2;
    }

    // Piso de pedra por cima da estrada onde ela cruza o rio.
    private static void PintarPonte(Tilemap estrada)
    {
        // Trecho da estrada que passa sobre o rio (colunas com água logo acima ou abaixo).
        int x0 = int.MaxValue, x1 = int.MinValue;
        for (int x = Ponte.xMin; x < Ponte.xMax; x++)
        {
            for (int y = Ponte.yMin - 2; y <= Ponte.yMax + 1; y++)
            {
                if (V.celulasAgua.Contains(new Vector2Int(x, y)))
                {
                    x0 = Mathf.Min(x0, x);
                    x1 = Mathf.Max(x1, x);
                }
            }
        }

        if (x0 > x1)
        {
            return;
        }

        x0 -= 1; // a ponte apoia uma coluna em cada margem
        x1 += 1;

        ArtePonte.Pecas pecas = ArtePonte.Criar();

        // Tabuleiro e corrimão do fundo atrás da jogadora; corrimão da frente por cima dela.
        Tilemap tabuleiro = TilemapDaPonte(estrada, NomePonte, 3);
        Tilemap frente = TilemapDaPonte(estrada, NomePonte + " Frente", 6);
        Tilemap sombra = TilemapDaPonte(estrada, NomePonte + " Sombra", 3);

        int deckTopo = Ponte.yMax - 1;
        for (int x = x0; x <= x1; x++)
        {
            for (int y = Ponte.yMin; y <= deckTopo; y++)
            {
                // Alterna as duas variações de tábua para não repetir o padrão.
                tabuleiro.SetTile(new Vector3Int(x, y, 0), ((x * 7 + y * 3) & 1) == 0 ? pecas.TabuaA : pecas.TabuaB);
            }

            tabuleiro.SetTile(new Vector3Int(x, deckTopo + 1, 0), pecas.GradeFundo);
            frente.SetTile(new Vector3Int(x, Ponte.yMin - 1, 0), pecas.GradeFrente);

            if (V.celulasAgua.Contains(new Vector2Int(x, Ponte.yMin - 2)))
            {
                sombra.SetTile(new Vector3Int(x, Ponte.yMin - 2, 0), pecas.Sombra);
            }
        }

        // Pilares vermelhos nas quatro pontas, onde o corrimão termina.
        foreach (int x in new[] { x0 - 1, x1 + 1 })
        {
            tabuleiro.SetTile(new Vector3Int(x, deckTopo + 1, 0), pecas.Pilar);
            frente.SetTile(new Vector3Int(x, Ponte.yMin - 1, 0), pecas.Pilar);
        }
    }

    private static Tilemap TilemapDaPonte(Tilemap estrada, string nome, int ordem)
    {
        var go = new GameObject(nome, typeof(Tilemap), typeof(TilemapRenderer));
        go.transform.SetParent(estrada.transform.parent, false);
        go.transform.position = Vector3.zero;
        go.GetComponent<TilemapRenderer>().sortingOrder = ordem;
        return go.GetComponent<Tilemap>();
    }

    // ------------------------------------------------------------------
    // Campo de cultivo
    // ------------------------------------------------------------------

    // Volta para grama qualquer terra arada (seca ou molhada) que tenha
    // ficado salva na cena, como o antigo canteiro quadrado.
    private static void DesfazerTerraArada(Tilemap grama)
    {
        FarmManager fazenda = Object.FindAnyObjectByType<FarmManager>();
        if (fazenda == null)
        {
            return;
        }

        var so = new SerializedObject(fazenda);
        var solo = new HashSet<TileBase>();
        foreach (string lista in new[] { "dryDirtTiles", "wateredDirtTiles" })
        {
            SerializedProperty p = so.FindProperty(lista);
            for (int i = 0; p != null && i < p.arraySize; i++)
            {
                if (p.GetArrayElementAtIndex(i).objectReferenceValue is TileBase t) solo.Add(t);
            }
        }

        PlayerHoe enxada = Object.FindAnyObjectByType<PlayerHoe>();
        SerializedProperty gramas = enxada != null ? new SerializedObject(enxada).FindProperty("grassTiles") : null;
        TileBase gramaTile = gramas != null && gramas.arraySize > 0 ? gramas.GetArrayElementAtIndex(0).objectReferenceValue as TileBase : null;
        if (gramaTile == null)
        {
            return;
        }

        int desfeitas = 0;
        foreach (Vector3Int celula in grama.cellBounds.allPositionsWithin)
        {
            TileBase atual = grama.GetTile(celula);
            if (atual != null && (solo.Contains(atual) || (atual is Tile t && t.sprite != null && t.sprite.texture.name == "Tileset_Road")))
            {
                grama.SetTile(celula, gramaTile);
                desfeitas++;
            }
        }
        Debug.Log($"[Fazenda] {desfeitas} células de terra arada antigas voltaram a ser grama.");
    }

    private static void MontarBordaDoCampo(Transform pai)
    {
        // Feixes de arroz guardados ao lado do celeiro (antes ficavam nas
        // pontas do campo, perto da casa, atrapalhando o plantio).
        V.ColocarPrefab(V.fenoPrefab, new Vector2(41.2f, 23.3f), pai);
        V.ColocarPrefab(V.fenoPrefab, new Vector2(51.0f, 23.3f), pai);
        V.ColocarPrefab(V.fenoPrefab, new Vector2(52.4f, 22.3f), pai);
        V.ColocarPrefab(V.caixotePrefab, new Vector2(-17.5f, 0f), pai);
        V.ColocarSprite(V.pastaProps + "Chines_Tonel.png", new Vector2(-16f, 1.6f), pai, 5, true);
        V.ColocarSprite(V.pastaProps + "Chines_Saco_Arroz.png", new Vector2(-17.6f, -2f), pai, 5, true);
        V.ColocarSprite(V.pastaProps + "Chines_Cesto_Bambu.png", new Vector2(-28.5f, 7.6f), pai, 5, false);
    }

    // ------------------------------------------------------------------
    // Pontos de interesse
    // ------------------------------------------------------------------

    private static void MontarQuintal(Transform pai)
    {
        V.ColocarPrefab(V.pocoPrefab, new Vector2(-30.5f, 17f), pai);
        V.ColocarPrefab(V.placaPrefab, new Vector2(-33f, 16.2f), pai);
        V.ColocarSprite(V.pastaProps + "Chines_Banco_Pedra.png", new Vector2(-46.4f, 18.5f), pai, 5, true);
        V.ColocarSprite(V.pastaProps + "Chines_Mesa_Pedra.png", new Vector2(-27f, 19.5f), pai, 5, true);
        V.ColocarSprite(V.pastaProps + "Chines_Caixote_Aberto.png", new Vector2(-25f, 18.2f), pai, 5, true);
        V.CanteiroFlores(new Vector2(-46f, 22f), 5, 1.2f, pai);
        V.CanteiroFlores(new Vector2(-32f, 22f), 5, 1.2f, pai);

    }

    private static void MontarPostes(Transform pai)
    {
        foreach (float x in new[] { -51f, -36f, -22f, -6f, 8f, 32f })
        {
            V.TentarPoste(new Vector2(x, 15.3f), pai);
        }

        V.TentarPoste(new Vector2(49.5f, 18f), pai);
    }

    private static void MontarCantoDePesca(Transform pai)
    {
        // Procura um trecho de grama na margem norte do lago.
        for (int x = 32; x <= 46; x += 2)
        {
            for (int y = -16; y >= -22; y--)
            {
                if (V.celulasAgua.Contains(new Vector2Int(x, y - 2)) && !V.celulasAgua.Contains(new Vector2Int(x, y)))
                {
                    V.TentarSprite(V.pastaProps + "Chines_Tronco_Assento.png", new Vector2(x + 0.5f, y + 0.6f), pai, 5, true);
                    V.TentarSprite(V.pastaProps + "Chines_Cesto_Bambu.png", new Vector2(x + 2f, y + 0.6f), pai, 5, false);
                    V.TentarSprite(V.pastaProps + "Chines_Tonel.png", new Vector2(x - 1.6f, y + 0.8f), pai, 5, true);
                    return;
                }
            }
        }
    }

    // Árvores frutíferas em fileiras do outro lado da ponte.
    private static void PlantarPomar(Transform pai)
    {
        string[] arvores = { V.arvoresPrefab[0] }; // pomar de ameixeiras floridas
        int i = 0;
        for (float x = 30f; x <= 68f; x += 4.5f)
        {
            for (float y = 18f; y <= 32f; y += 4.5f)
            {
                var pe = new Vector2(x + (float)(V.rng.NextDouble() - 0.5) * 0.6f, y);
                string prefab = arvores[i++ % arvores.Length];
                Vector2 tamanho = V.TamanhoPrefab(prefab);
                var base_ = new Rect(pe.x - 0.9f, pe.y, 1.8f, 1.4f);
                var visual = new Rect(pe.x - tamanho.x * 0.35f, pe.y, tamanho.x * 0.7f, tamanho.y * 0.8f);

                if (V.Livre(base_, visual, 0.4f) && V.ColocarPrefab(prefab, pe, pai) != null)
                {
                    V.arvoresColocadas.Add(pe);
                }
            }
        }

        // Faixa de mato e flores entre as fileiras.
        for (int k = 0; k < 12; k++)
        {
            V.CanteiroFlores(V.PontoAleatorio(Rect.MinMaxRect(30f, 17f, 68f, 33f)), 3, 1f, pai);
        }
    }
}
#endif
