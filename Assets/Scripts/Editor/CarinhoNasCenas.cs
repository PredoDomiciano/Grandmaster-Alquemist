#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using G = GeradorVilaPrincipal;
using N = ArteNaturezaChinesa;

// Acabamento das cenas já montadas, sem regerar nada: pode rodar quantas vezes quiser.
//  - as estradas seguem para além de onde a câmera alcança (antes acabavam no meio da grama)
//    e as pontas soltas terminam em algum lugar (pátio da casa, clareira, margem do lago);
//  - cerejeira e ameixeira só são fartas na Floresta (área da espada): nas outras cenas
//    sobra uma de enfeite num ponto bonito, e as demais viram árvores verdes;
//  - sem caixas, tonéis e sacos largados pelo mapa (Diogo: "só poluem"): ficam só os que têm
//    motivo (porta da loja, cesto do pescador, feno do celeiro);
//  - quadro de avisos novo na praça e placas que se leem com E nas saídas da vila;
//  - mata mais fechada na borda dos mapas, lótus nos lagos, flores.
// Os geradores da vila, da fazenda, da pedreira e das escolas chamam isto no fim.
//
// Menu: Ferramentas/Vila/Carinho nas Cenas (estradas, arvores e lagos)
public static class CarinhoNasCenas
{
    private const string NomeGrupo = "Carinho";
    private const string Props = "Assets/Tiles/Art/Props/";

    private static Transform grupo;
    private static HashSet<Vector2Int> rua, agua, ruaAntes;
    private static List<Vector2> arvores;      // pés das árvores
    private static List<Vector2> miudos;       // pés do resto
    private static List<Vector2> postes;       // luzes e placas: não ficam escondidas atrás de copa
    private static List<Rect> predios;
    private static StringBuilder relato;

    [MenuItem("Ferramentas/Vila/Carinho nas Cenas (estradas, arvores e lagos)")]
    public static void Todas()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Cenas", "Saia do modo Play antes.", "Ok");
            return;
        }
        ArteArvoresVerdes.CriarTudo();
        ArtePlacas.CriarQuadro();
        foreach (string cena in new[] { "MainFarm", "MainVillage", "Floresta", "LagoLuaAzul", "Mines" }) Aplicar(cena);
    }

    public static void Aplicar(string cena)
    {
        if (!GeradorInteriores.AbrirCena($"Assets/Scenes/{cena}.unity")) return;
        if (AssetDatabase.LoadAssetAtPath<GameObject>(ArteArvoresVerdes.Canforeira) == null) ArteArvoresVerdes.CriarTudo();
        if (AssetDatabase.LoadAssetAtPath<GameObject>(ArtePlacas.Quadro) == null) ArtePlacas.CriarQuadro();
        relato = new StringBuilder($"[Carinho] {cena}: ");

        GameObject antigo = GameObject.Find(NomeGrupo);
        if (antigo != null) Object.DestroyImmediate(antigo);
        grupo = new GameObject(NomeGrupo).transform;

        G.rng = new System.Random(7700 + cena.Length);
        G.materialSprites = G.BuscarMaterialSprites();
        G.raiz = grupo;
        G.arvoresColocadas = new List<Vector2>();
        Tilemap mapaRua = Mapa("Road") ?? Mapa("Trilha");
        Tilemap mapaAgua = Mapa("Water");
        rua = Celulas(mapaRua);
        agua = Celulas(mapaAgua);
        ruaAntes = new HashSet<Vector2Int>(rua);
        G.celulasRua = rua;
        G.celulasAgua = agua;
        G.tilemapAgua = mapaAgua;

        TirarTralha(cena);
        switch (cena)
        {
            case "MainFarm": Fazenda(mapaRua); break;
            case "MainVillage": Vila(mapaRua); break;
            case "Floresta": Floresta(mapaRua); break;
            case "LagoLuaAzul": Lago(mapaRua); break;
            case "Mines": Pedreira(); break;
        }

        G.TornarMatoCortavel(grupo);
        G.TornarPedrinhasQuebraveis(grupo);
        ArteBalancoArvores.AnimarObjetosDaCena();
        GeradorInteriores.SalvarCena();
        Debug.Log(relato.ToString());
    }

    // ------------------------------------------------------------------
    // Fazenda
    // ------------------------------------------------------------------

    private static void Fazenda(Tilemap mapa)
    {
        EstenderGrama(4);
        G.RetanguloRua(66, 11, 79, 14);                       // a estrada passa da borda
        Elipse(new Vector2(-42.6f, 13.2f), 6.2f, 2.5f);       // pátio na frente da casa
        Trilha(1.3f, new Vector2(46.2f, 13f), new Vector2(46.6f, 18f), new Vector2(45.6f, 22f));   // celeiro
        Trilha(1.5f, new Vector2(37f, 12f), new Vector2(39f, 5f), new Vector2(36.5f, -2f), new Vector2(41f, -9f), new Vector2(40.5f, -14f));
        Elipse(new Vector2(40.5f, -13.6f), 4.2f, 2.8f);           // clareira na beira do lago
        TirarRuaDaAgua(mapa.name == "Road");
        Pintar(mapa);

        Rect campo = Rect.MinMaxRect(-46f, -9f, -19f, 10f);
        Levantar();
        LimparDaRua();
        Levantar();
        // A única cerejeira da fazenda fica na clareira do lago.
        TrocarRosas(new[] { N.Pinheiro, ArteArvoresVerdes.Canforeira, N.PinheiroJovem, ArteArvoresVerdes.Canforeira }, ArteArvoresVerdes.Pessegueiro);
        Arvore(ArteArvoreRosa.CerejeiraGrande, new Vector2(45.6f, -14.2f), 3f);
        Sprite(Props + "Chines_Banco_Pedra.png", new Vector2(38.6f, -12.4f), true);
        Salgueiros(8, 7f);
        Borda(Rect.MinMaxRect(-55.6f, -39.4f, 72f, 35.6f), 2.3f, campo);
        Lotus(0.5f, p => p.y < -14f);
        Flores(Rect.MinMaxRect(-52f, -36f, 70f, 34f), 26, campo);
    }

    // ------------------------------------------------------------------
    // Vila
    // ------------------------------------------------------------------

    private static void Vila(Tilemap mapa)
    {
        EstenderGrama(4);
        G.RetanguloRua(-62, 13, -50, 16);      // oeste (fazenda)
        G.RetanguloRua(-64, -2, -50, 1);       // rio (lago)
        G.RetanguloRua(60, 13, 80, 16);        // leste (pedreira)
        G.RetanguloRua(-40, 30, -37, 44);      // norte (floresta)

        // Quadro de avisos e as placas das quatro saídas (a da fazenda não precisa, pedido do Diogo).
        G.ColocarPrefab(ArtePlacas.Quadro, new Vector2(-1.1f, 18.6f), grupo);
        LimparArea(Rect.MinMaxRect(-47f, 26f, -41f, 31.5f));   // o pinheiro tapava a placa
        Placa("floresta", new Vector2(-43.2f, 31.6f));
        Placa("pedreira", new Vector2(68.4f, 17.3f));
        Placa("montanha", new Vector2(33.7f, -30.4f));
        Placa("lago", new Vector2(-47.2f, 2.4f));

        // A estrada da montanha era uma régua: agora desce em curva até a borda.
        rua.RemoveWhere(c => c.x >= 25 && c.x <= 39 && c.y <= -7);
        Trilha(2f, new Vector2(31.5f, -5f), new Vector2(32f, -11f), new Vector2(35f, -17f), new Vector2(33.5f, -24f),
            new Vector2(30f, -30f), new Vector2(31.5f, -36f), new Vector2(31.5f, -46f));

        // Caminho do acampamento: termina numa clareira em volta da fogueira e na beira do lago.
        Elipse(new Vector2(-38.4f, -18.2f), 6.4f, 3.4f);
        Trilha(1.4f, new Vector2(-39.5f, -19f), new Vector2(-39.5f, -22f));
        // Trilha para o jardim da cerejeira, no meio do campo do sul.
        Trilha(1.4f, new Vector2(33f, -22f), new Vector2(26f, -21f), new Vector2(20f, -24f), new Vector2(13f, -23f));
        Elipse(new Vector2(10f, -23.5f), 5.4f, 3.4f);
        TirarRuaDaAgua(true);
        Pintar(mapa);

        Levantar();
        LimparDaRua();
        LimparArea(Rect.MinMaxRect(3.5f, -27.5f, 16.5f, -16f));
        Levantar();
        TrocarRosas(new[] { ArteArvoresVerdes.Canforeira, N.Pinheiro, ArteArvoresVerdes.Canforeira, N.PinheiroJovem }, null);

        // Jardim: a única cerejeira da vila, com bancos e lanternas em volta.
        Arvore(ArteArvoreRosa.CerejeiraGrande, new Vector2(10f, -22.6f), 0f);
        Sprite(Props + "Chines_Banco_Pedra.png", new Vector2(6.4f, -24.6f), true);
        Sprite(Props + "Chines_Banco_Pedra.png", new Vector2(13.6f, -24.6f), true);
        foreach (float x in new[] { 4.6f, 15.4f })
            GeradorAreasEscolas.Fogo(GeradorAreasEscolas.Peca(GeradorAreasEscolas.LanternaPedra, new Vector2(x, -20.6f), grupo), 1.2f, 4.5f);
        foreach (Vector2 p in new[] { new Vector2(6f, -19.4f), new Vector2(14f, -19.4f), new Vector2(4f, -26.6f), new Vector2(16f, -26.8f) })
            Sprite(N.Azaleia, p, true);
        for (int i = 0; i < 3; i++)
            G.ColocarSprite(ArteArvoreRosa.PetalasChao(i), new Vector2(7.6f + i * 2.4f, -24.8f + (i % 2) * 1.6f), grupo, 3, false);

        Salgueiros(7, 6.5f);
        Borda(Rect.MinMaxRect(-54.6f, -38.4f, 73f, 37f), 2.3f, new Rect(0, 0, 0, 0));
        Lotus(0.5f, p => p.x < -18f && p.y < -20f);
        Flores(Rect.MinMaxRect(-52f, -36f, 70f, 33f), 26, new Rect(0, 0, 0, 0));
    }

    // ------------------------------------------------------------------
    // Floresta (área da espada): aqui as cerejeiras são fartas
    // ------------------------------------------------------------------

    private static void Floresta(Tilemap mapa)
    {
        Trilha(2.4f, new Vector2(28f, 0f), new Vector2(28f, -6f), new Vector2(26f, -16f), new Vector2(28f, -30f));
        Pintar(mapa);
        Levantar();
        LimparDaRua();
        Levantar();

        EscreverNaPlaca("escola_espada");
        Rect frenteDaPlaca = Rect.MinMaxRect(29f, 63.5f, 35.6f, 70.6f);   // nada de copa tapando a placa da escola
        LimparArea(frenteDaPlaca);
        Levantar();

        // Trilha ladeada de cerejeiras: poucas na entrada, e cada vez mais perto da escola.
        int postas = 0;
        for (int i = 0; i < 4000; i++)
        {
            Vector2 p = Sorteio(Rect.MinMaxRect(4f, 2f, 52f, 72f));
            int d = DistanciaDaRua(p, 8);
            float chance = Mathf.Lerp(0.12f, 1f, p.y / 60f);
            if (d < 2 || d > 8 || frenteDaPlaca.Contains(p) || G.rng.NextDouble() > chance) continue;
            if (arvores.Any(o => (o - p).sqrMagnitude < 2.6f * 2.6f) || miudos.Any(o => (o - p).sqrMagnitude < 1f)) continue;
            bool grande = G.rng.Next(3) == 0;
            if (CobreARua(p, grande ? 5 : 3, grande ? 2 : 1)) continue;
            Arvore(grande ? ArteArvoreRosa.CerejeiraGrande : ArteArvoreRosa.CerejeiraMedia, p, 0f);
            postas++;
        }
        // Parte dos pinheiros da metade de cima também floresce.
        foreach (Transform t in Objetos().Where(t => t.name.StartsWith("Pinheiro") && t.position.y > 36f && t.position.y < 76f).ToList())
        {
            Vector2 pe = Pe(t);
            if (Mathf.Repeat(Mathf.Sin(pe.x * 12.99f + pe.y * 78.23f) * 43.7f, 1f) > 0.45f) continue;   // sorteio pela posição: rodar de novo não muda mais nada
            Transform pai = t.parent;
            Object.DestroyImmediate(t.gameObject);
            G.ColocarPrefab(ArteArvoreRosa.CerejeiraMedia, pe, pai);
            postas++;
        }
        for (int i = 0; i < 60; i++)
        {
            Vector2 p = Sorteio(Rect.MinMaxRect(10f, 20f, 46f, 74f));
            if (DistanciaDaRua(p, 3) <= 3) G.ColocarSprite(ArteArvoreRosa.PetalasChao(i % 3), p, grupo, -2, false);
        }
        relato.Append($"{postas} cerejeiras na trilha; ");
    }

    // ------------------------------------------------------------------
    // Lago da Lua Azul
    // ------------------------------------------------------------------

    private static void Lago(Tilemap mapa)
    {
        Elipse(new Vector2(18.4f, 35.2f), 3.4f, 2.6f);        // o caminho do mirante acaba numa clareira redonda
        TirarRuaDaAgua(true);
        Pintar(mapa);
        Levantar();
        LimparDaRua();
        Levantar();
        TrocarRosas(new[] { ArteArvoresVerdes.Canforeira, N.Pinheiro, ArteArvoresVerdes.Canforeira, N.Bambuzal }, null);
        Arvore(ArteArvoreRosa.CerejeiraGrande, new Vector2(21.6f, 38.6f), 4.4f);   // a do mirante
        Salgueiros(9, 6f);
        Lotus(0.46f, p => p.y > 16f || p.x > 30f);
    }

    // Pinheiros em cima dos paredões, como na Montanha de Ferro: as duas são a mesma serra.
    private static void Pedreira()
    {
        EscreverNaPlaca("masmorra");
        Tilemap chao = Mapa("Chao");
        HashSet<Vector2Int> piso = Celulas(chao);
        arvores = new List<Vector2>();
        int x0 = piso.Min(c => c.x), x1 = piso.Max(c => c.x), y0 = piso.Min(c => c.y), y1 = piso.Max(c => c.y);
        for (int i = 0; i < 2600; i++)
        {
            Vector2 p = Sorteio(Rect.MinMaxRect(x0, y0 - 9f, x1 + 8f, y1 + 10f));
            Vector2Int c = Vector2Int.FloorToInt(p);
            int dist = 9;
            for (int dx = -8; dx <= 8; dx++)
                for (int dy = -8; dy <= 8; dy++)
                    if (piso.Contains(new Vector2Int(c.x + dx, c.y + dy))) dist = Mathf.Min(dist, Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)));
            if (dist < 3 || dist > 8) continue;
            bool embaixo = Enumerable.Range(1, 7).Any(k => piso.Contains(new Vector2Int(c.x, c.y + k)));   // a copa cobriria o chão
            if (embaixo && dist < 5) continue;
            if (arvores.Any(o => (o - p).sqrMagnitude < 3.2f * 3.2f)) continue;
            arvores.Add(p);
            G.ColocarPrefab(embaixo || G.rng.Next(3) == 0 ? N.PinheiroJovem : N.Pinheiro, p, grupo);
        }
        relato.Append($"{arvores.Count} pinheiros nos paredões; ");
    }

    // ------------------------------------------------------------------
    // Estradas
    // ------------------------------------------------------------------

    private static Tilemap Mapa(string nome) => Object.FindObjectsByType<Tilemap>().FirstOrDefault(t => t.name == nome);

    private static HashSet<Vector2Int> Celulas(Tilemap mapa)
    {
        var celulas = new HashSet<Vector2Int>();
        if (mapa == null) return celulas;
        foreach (Vector3Int c in mapa.cellBounds.allPositionsWithin)
            if (mapa.HasTile(c)) celulas.Add(new Vector2Int(c.x, c.y));
        return celulas;
    }

    private static void Trilha(float raio, params Vector2[] pontos)
    {
        for (int i = 0; i + 1 < pontos.Length; i++)
        {
            // Curva suave passando pelos pontos (Catmull-Rom).
            Vector2 a = pontos[Mathf.Max(0, i - 1)], b = pontos[i], c = pontos[i + 1], d = pontos[Mathf.Min(pontos.Length - 1, i + 2)];
            for (float t = 0f; t <= 1f; t += 0.02f)
            {
                Vector2 p = 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (3f * b - a - 3f * c + d) * t * t * t);
                Elipse(p, raio, raio);
            }
        }
    }

    private static void Elipse(Vector2 centro, float rx, float ry)
    {
        for (int x = Mathf.FloorToInt(centro.x - rx); x <= Mathf.CeilToInt(centro.x + rx); x++)
            for (int y = Mathf.FloorToInt(centro.y - ry); y <= Mathf.CeilToInt(centro.y + ry); y++)
            {
                float dx = (x + 0.5f - centro.x) / rx, dy = (y + 0.5f - centro.y) / ry;
                if (dx * dx + dy * dy <= 1f) rua.Add(new Vector2Int(x, y));
            }
    }

    // Deixa uma faixa de grama entre a estrada nova e a água (menos na ponte, que já era assim).
    private static void TirarRuaDaAgua(bool olharOQueExistia)
    {
        rua.RemoveWhere(c => !(olharOQueExistia && ruaAntes.Contains(c)) && PertoDaAgua(c, 1));
    }

    private static bool PertoDaAgua(Vector2Int c, int d)
    {
        for (int x = -d; x <= d; x++)
            for (int y = -d; y <= d; y++)
                if (agua.Contains(new Vector2Int(c.x + x, c.y + y))) return true;
        return false;
    }

    private static int DistanciaDaRua(Vector2 p, int max)
    {
        Vector2Int c = Vector2Int.FloorToInt(p);
        for (int d = 0; d <= max; d++)
            for (int x = -d; x <= d; x++)
                for (int y = -d; y <= d; y++)
                    if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)) == d && rua.Contains(new Vector2Int(c.x + x, c.y + y))) return d;
        return max + 1;
    }

    // A copa de uma árvore plantada logo abaixo da estrada esconderia quem passa nela.
    private static bool CobreARua(Vector2 p, int altura, int meia)
    {
        Vector2Int c = Vector2Int.FloorToInt(p);
        for (int x = -meia; x <= meia; x++)
            for (int y = 0; y <= altura; y++)
                if (rua.Contains(new Vector2Int(c.x + x, c.y + y))) return true;
        return false;
    }

    private static void Pintar(Tilemap mapa)
    {
        // Pontas de 1 célula e buracos deixam o desenho da borda quebrado.
        for (int k = 0; k < 3; k++)
        {
            bool Tem(int x, int y) => rua.Contains(new Vector2Int(x, y));
            foreach (Vector2Int c in rua.SelectMany(c => new[] { c + Vector2Int.up, c + Vector2Int.down, c + Vector2Int.left, c + Vector2Int.right }).Distinct().ToList())
                if (!rua.Contains(c) && !PertoDaAgua(c, 0) && ((Tem(c.x - 1, c.y) && Tem(c.x + 1, c.y)) || (Tem(c.x, c.y - 1) && Tem(c.x, c.y + 1)))) rua.Add(c);
            rua.RemoveWhere(c => (!Tem(c.x - 1, c.y) && !Tem(c.x + 1, c.y)) || (!Tem(c.x, c.y - 1) && !Tem(c.x, c.y + 1)));
        }
        G.PintarRuas(mapa, G.CarregarTilesRua());
    }

    // A câmera alcança um pouco além da grama: repete a fileira da borda para fora.
    private static void EstenderGrama(int n)
    {
        foreach (string nome in new[] { "Background", "Tilemap_Grass" })
        {
            Tilemap t = Mapa(nome);
            if (t == null) continue;
            t.CompressBounds();
            BoundsInt b = t.cellBounds;
            const int L = -57, B = -41, R = 72, T = 36;      // a grama original
            TileBase miolo = t.GetTile(new Vector3Int(L + 4, B + 4, 0));
            if (miolo == null) continue;
            for (int x = L - n; x <= R + n; x++)
                for (int y = B - n; y <= T + n; y++)
                    if (x <= L || x >= R || y <= B || y >= T) t.SetTile(new Vector3Int(x, y, 0), miolo);
            relato.Append($"{nome} tinha {b.size.x}x{b.size.y}; ");
        }
    }

    // ------------------------------------------------------------------
    // Objetos
    // ------------------------------------------------------------------

    private static readonly string[] Natureza =
    {
        "Pinheiro", "Bambu", "Ameixeira", "Cerejeira", "Canforeira", "Salgueiro", "Pessegueiro", "Arbusto", "Azaleia", "Capim", "Mato",
        "Pedrinhas", "Pedra_Jardim", "Rocha", "Flor", "Lirio", "Crisantemo", "Orquidea", "Camelia", "Peonia",
    };
    private static readonly string[] NomesArvore = { "Pinheiro", "Bambuzal", "Ameixeira", "Cerejeira", "Canforeira", "Salgueiro", "Pessegueiro", "Tronco" };

    private static bool Comeca(string nome, string[] lista) => lista.Any(nome.StartsWith);

    // Objetos da área aberta (interiores ficam em 300,300), pela raiz de cada um.
    private static List<Transform> Objetos()
    {
        var lista = new HashSet<Transform>();
        foreach (SpriteRenderer sr in Object.FindObjectsByType<SpriteRenderer>())
        {
            Transform t = sr.transform;
            if (t.position.x > 200f || sr.GetComponentInParent<Player>() != null) continue;
            GameObject prefab = PrefabUtility.GetOutermostPrefabInstanceRoot(t.gameObject);
            lista.Add(prefab != null ? prefab.transform : t);
        }
        return lista.ToList();
    }

    private static Vector2 Pe(Transform t)
    {
        SpriteRenderer sr = t.GetComponentInChildren<SpriteRenderer>();
        return sr == null ? t.position : new Vector2(sr.bounds.center.x, sr.bounds.min.y);
    }

    private static void Levantar()
    {
        arvores = new List<Vector2>();
        miudos = new List<Vector2>();
        postes = new List<Vector2>();
        predios = new List<Rect>();
        G.ocupados = new List<Rect>();
        foreach (Transform t in Objetos())
        {
            SpriteRenderer sr = t.GetComponentInChildren<SpriteRenderer>();
            if (sr == null || sr.sprite == null) continue;
            Bounds b = sr.bounds;
            var r = new Rect(b.min.x, b.min.y, b.size.x, b.size.y);
            G.ocupados.Add(r);
            if (t.name.StartsWith("Poste") || t.name.StartsWith("Lanterna") || t.name.StartsWith("Placa")) postes.Add(Pe(t));
            if (Comeca(t.name, NomesArvore)) arvores.Add(Pe(t));
            else if (b.size.x > 4.5f && sr.sortingOrder >= 4) predios.Add(r);
            else miudos.Add(Pe(t));
        }
    }

    // Tira plantas e pedras de cima das estradas novas.
    private static void LimparDaRua()
    {
        int tirados = 0;
        foreach (Transform t in Objetos())
        {
            Vector2 pe = Pe(t);
            bool poste = t.name.StartsWith("Poste");
            if (!poste && !Comeca(t.name, Natureza)) continue;
            bool arvore = Comeca(t.name, NomesArvore);
            float folga = arvore ? 0.9f : 0.35f;
            bool em = false;
            for (float dx = -folga; dx <= folga + 0.01f; dx += folga)
                for (float dy = 0f; dy <= 0.5f; dy += 0.5f)
                {
                    Vector2Int c = Vector2Int.FloorToInt(pe + new Vector2(dx, dy + 0.05f));
                    em |= rua.Contains(c) && (!poste || !ruaAntes.Contains(c));   // os postes da praça ficam no chão dela
                }
            if (!em) continue;
            if (poste) relato.Append($"poste tirado em {pe}; ");
            Object.DestroyImmediate(t.gameObject);
            tirados++;
        }
        relato.Append($"{tirados} tirados da estrada; ");
    }

    private static void LimparArea(Rect area)
    {
        foreach (Transform t in Objetos())
            if (Comeca(t.name, Natureza) && area.Contains(Pe(t))) Object.DestroyImmediate(t.gameObject);
    }

    private static void TirarTralha(string cena)
    {
        string[] tralha = { "Chines_Saco_Arroz", "Chines_Caixote", "Chines_Tonel", "Chines_Cesto_Bambu", "Caixote", "Tonel", "BulletinBoard" };
        int n = 0;
        foreach (Transform t in Objetos())
        {
            Vector2 pe = Pe(t);
            bool tirar = Comeca(t.name, tralha);
            if (cena == "MainVillage")
            {
                bool loja = t.parent != null && t.parent.name == "Loja_Exterior" && (t.name.StartsWith("Chines_Tonel") || t.name.StartsWith("Chines_Cesto"));
                bool pescador = t.name.StartsWith("Chines_Cesto") && (pe - new Vector2(-43.2f, -18.6f)).magnitude < 1f;
                if (loja || pescador) tirar = false;
                if (t.name.StartsWith("Feixe_Arroz")) tirar = true;      // feno só no celeiro da fazenda
            }
            if (t.name.StartsWith("Placa_Chinesa") && (cena == "MainVillage" || cena == "MainFarm")) tirar = true;   // as novas têm texto
            if (!tirar) continue;
            Object.DestroyImmediate(t.gameObject);
            n++;
        }
        relato.Append($"{n} objetos soltos tirados; ");
    }

    private static void Placa(string id, Vector2 pe)
    {
        GameObject placa = G.ColocarPrefab(N.Placa, pe, grupo);
        if (placa != null) placa.AddComponent<PlacaInformativa>().id = id;
    }

    // Floresta e pedreira já têm a placa no lugar certo (escola e portal): só ganha o texto.
    private static void EscreverNaPlaca(string id)
    {
        foreach (Transform t in Objetos())
        {
            if (PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject) != N.Placa) continue;
            PlacaInformativa texto = t.GetComponent<PlacaInformativa>();
            if (texto == null) texto = t.gameObject.AddComponent<PlacaInformativa>();
            texto.id = id;
            PrefabUtility.RecordPrefabInstancePropertyModifications(texto);
            relato.Append($"placa {id}; ");
        }
    }

    // Ameixeiras viram árvores verdes no mesmo lugar (as do grupo Pomar, a fruteira).
    private static void TrocarRosas(string[] opcoes, string pomar)
    {
        int n = 0;
        foreach (Transform t in Objetos().Where(t => t.name.StartsWith("Ameixeira") || t.name.StartsWith("Cerejeira")).OrderBy(t => t.position.x).ThenBy(t => t.position.y).ToList())
        {
            Vector2 pe = Pe(t);
            Transform pai = t.parent;
            string novo = pomar != null && pai != null && pai.name == "Pomar" ? pomar : PertoDaAgua(Vector2Int.FloorToInt(pe), 4) ? ArteArvoresVerdes.Salgueiro : opcoes[n % opcoes.Length];
            Object.DestroyImmediate(t.gameObject);
            G.ColocarPrefab(novo, pe, pai);
            n++;
        }
        relato.Append($"{n} árvores rosa trocadas; ");
    }

    private static void Arvore(string prefab, Vector2 pe, float distancia)
    {
        if (distancia > 0f)
        {
            foreach (Transform t in Objetos().Where(t => Comeca(t.name, Natureza) && (Pe(t) - pe).magnitude < distancia).ToList())
                Object.DestroyImmediate(t.gameObject);
        }
        G.ColocarPrefab(prefab, pe, grupo);
        arvores.Add(pe);
    }

    private static void Sprite(string arquivo, Vector2 pe, bool colisor) => G.ColocarSprite(arquivo, pe, grupo, 5, colisor);

    private static Vector2 Sorteio(Rect r) => new Vector2(r.x + (float)G.rng.NextDouble() * r.width, r.y + (float)G.rng.NextDouble() * r.height);

    private static bool Cabe(Vector2 p, float entreArvores, int daRua)
    {
        Vector2Int c = Vector2Int.FloorToInt(p);
        if (DistanciaDaRua(p, daRua) <= daRua || PertoDaAgua(c, 1) || CobreARua(p, 4, 1)) return false;
        if (arvores.Any(o => (o - p).sqrMagnitude < entreArvores * entreArvores)) return false;
        if (miudos.Any(o => (o - p).sqrMagnitude < 1.2f * 1.2f)) return false;
        if (postes.Any(o => Mathf.Abs(o.x - p.x) < 2.6f && p.y < o.y + 0.5f && p.y > o.y - 5.5f)) return false;
        // Nem colada num prédio, nem com a copa na frente dele.
        return !predios.Any(r => p.x > r.xMin - 2.4f && p.x < r.xMax + 2.4f && p.y > r.yMin - 6f && p.y < r.yMax + 0.5f);
    }

    // Duas ou três fileiras desencontradas de mata fechando a borda do mapa.
    private static void Borda(Rect mapa, float passo, Rect livre)
    {
        string[] tipos = { N.Pinheiro, ArteArvoresVerdes.Canforeira, N.PinheiroJovem, N.Bambuzal, N.Pinheiro, ArteArvoresVerdes.Canforeira };
        int n = 0;
        void Por(Vector2 p)
        {
            p += new Vector2((float)G.rng.NextDouble() - 0.5f, (float)G.rng.NextDouble() - 0.5f) * 1.1f;
            if (livre.Contains(p) || !Cabe(p, passo * 0.82f, 1)) return;
            string tipo = PertoDaAgua(Vector2Int.FloorToInt(p), 4) && G.rng.Next(2) == 0 ? ArteArvoresVerdes.Salgueiro : tipos[G.rng.Next(tipos.Length)];
            G.ColocarPrefab(tipo, p, grupo);
            arvores.Add(p);
            n++;
        }
        for (int f = 0; f < 3; f++)
        {
            float d = f * 1.9f, des = f % 2 * passo / 2f;
            // A fileira de dentro falha de vez em quando, para a mata não virar um muro reto.
            for (float x = mapa.xMin + des; x <= mapa.xMax; x += passo)
            {
                if (f < 2 || G.rng.Next(2) == 0) Por(new Vector2(x, mapa.yMax - d));
                if (f < 2 || G.rng.Next(2) == 0) Por(new Vector2(x, mapa.yMin + d));
            }
            for (float y = mapa.yMin + des; y <= mapa.yMax; y += passo)
            {
                if (f < 2 || G.rng.Next(2) == 0) Por(new Vector2(mapa.xMin + d, y));
                if (f < 2 || G.rng.Next(2) == 0) Por(new Vector2(mapa.xMax - d, y));
            }
        }
        relato.Append($"{n} árvores na borda; ");
    }

    // Salgueiros na margem, espalhados.
    private static void Salgueiros(int quantos, float distancia)
    {
        var postos = new List<Vector2>();
        List<Vector2Int> margem = agua.SelectMany(c => new[] { c + new Vector2Int(2, 0), c + new Vector2Int(-3, 0), c + new Vector2Int(0, 2) })
            .Distinct().Where(c => !PertoDaAgua(c, 1)).OrderBy(c => c.x).ThenBy(c => c.y).ToList();
        for (int i = 0; i < 600 && postos.Count < quantos && margem.Count > 0; i++)
        {
            Vector2 p = margem[G.rng.Next(margem.Count)] + new Vector2(0.5f, 0.2f);
            if (p.x < -52f || p.x > 70f || p.y < -36f || p.y > 60f) continue;
            if (!Cabe(p, 2.4f, 2) || postos.Any(o => (o - p).magnitude < distancia)) continue;
            postos.Add(p);
            arvores.Add(p);
            G.ColocarPrefab(ArteArvoresVerdes.Salgueiro, p, grupo);
        }
        relato.Append($"{postos.Count} salgueiros; ");
    }

    // Lótus em manchas (Perlin), longe da margem e sem colisão.
    private static void Lotus(float corte, System.Func<Vector2, bool> onde)
    {
        var postos = new List<Vector2>();
        foreach (Vector2Int c in agua.OrderBy(c => c.x * 1000 + c.y))
        {
            var p = new Vector2(c.x + 0.5f, c.y + 0.1f);
            if (!onde(p) || Mathf.PerlinNoise(c.x * 0.17f + 3f, c.y * 0.17f + 9f) < corte) continue;
            bool miolo = true;
            for (int x = -2; x <= 2 && miolo; x++)
                for (int y = -1; y <= 2; y++) miolo &= agua.Contains(new Vector2Int(c.x + x, c.y + y));
            if (!miolo || G.rng.NextDouble() > 0.4 || postos.Any(o => Mathf.Abs(o.x - p.x) < 2.3f && Mathf.Abs(o.y - p.y) < 1.5f)) continue;
            postos.Add(p);
            G.ColocarSprite(ArteArvoresVerdes.Lotus(G.rng.Next(ArteArvoresVerdes.QuantosLotus)), p, grupo, Mapa("Water").GetComponent<TilemapRenderer>().sortingOrder + 1, false);
        }
        relato.Append($"{postos.Count} lótus; ");
    }

    private static void Flores(Rect zona, int canteiros, Rect livre)
    {
        for (int i = 0; i < canteiros; i++)
        {
            Vector2 p = Sorteio(zona);
            if (!livre.Contains(p)) G.CanteiroFlores(p, 6, 1.6f, grupo);
        }
    }
}
#endif
