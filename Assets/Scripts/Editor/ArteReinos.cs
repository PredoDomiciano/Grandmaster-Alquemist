#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static ArteNaturezaChinesa;

// Itens e arte do que os reinos do Houtian liberam (ver Docs/Plano_Reinos_Houtian.md):
//  - reino 2: colheita mutante de cada cultura (cor puxada para o carmim/roxo,
//    veios vermelhos e brilho), ligada em CropData.colheitaMutante;
//  - reino 3: machado e picareta de 5 níveis (cabeça na cor do minério; do
//    nível 3 em diante, com brilho espiritual), Madeira Antiga (item + drop) e
//    o prefab do tronco antigo;
//  - reino 5: canalizador de Qi (móvel da fazenda) e Bateria de Qi.
// Menus:
//  - Ferramentas/Itens/Criar Itens dos Reinos: cria/atualiza tudo e a prévia;
//  - Ferramentas/Itens/Previa dos Itens dos Reinos: só a prévia
//    (Prints/previa_reinos.png), sem criar nada;
//  - Ferramentas/Fazenda/Colocar Troncos Antigos: 3 na MainFarm e 4 na
//    Floresta, ao lado de árvores, em lugar livre (só salva essas 2 cenas).
public static class ArteReinos
{
    private const string PastaSprites = "Assets/Sprites/Reinos";
    private const string PastaFerramentas = "Assets/Items/Ferramentas";
    private const string PastaMutantes = "Assets/Items/Mutantes";
    private const string IconeMachado = "Assets/Sprites/Ferramentas/Recortes/Icone_Machado.png";
    private const string IconePicareta = "Assets/Sprites/Ferramentas/Recortes/Icone_Picareta.png";
    private const string IconeMadeira = "Assets/Sprites/Ferramentas/Icone_Madeira.png";
    private const string ItemMadeiraAntiga = "Assets/Items/Madeira_Antiga.asset";
    private const string DropMadeira = "Assets/Sprites/Drops/Prefab/Wood.prefab";
    private const string DropMadeiraAntiga = "Assets/Sprites/Drops/Prefab/Madeira_Antiga.prefab";
    private const string PrefabTronco = "Assets/Prefab/Chines/Tronco_Antigo.prefab";
    private const string ItemBateria = "Assets/Items/" + CanalizadorQi.NomeBateria + ".asset";
    private const string ItemCanalizador = "Assets/Items/Moveis/" + CanalizadorQi.NomeItem + ".asset";
    private const string PrefabBau = "Assets/Prefab/Moveis/" + BauCasa.NomeItem + ".prefab";
    private const string PrefabCanalizador = "Assets/Prefab/Moveis/" + CanalizadorQi.NomeItem + ".prefab";
    private const string Previa = "Prints/previa_reinos.png";

    // Nível 1 a 5: nome do minério e rampa de cor (escuro -> claro).
    private static readonly (string nome, int reino, Color32[] rampa)[] Niveis =
    {
        ("de Cobre Azul", 0, new[] { C(28, 64, 74), C(44, 104, 112), C(68, 146, 150), C(116, 194, 186), C(186, 234, 222) }),
        ("de Ferro Estelar", 0, new[] { C(36, 40, 66), C(62, 70, 108), C(100, 112, 156), C(152, 166, 208), C(218, 226, 250) }),
        ("Espiritual de Prata Lunar", 3, new[] { C(66, 68, 94), C(114, 118, 148), C(166, 170, 198), C(212, 216, 236), C(250, 252, 255) }),
        ("de Ouro Espiritual", 4, new[] { C(112, 74, 26), C(166, 120, 44), C(212, 168, 70), C(240, 206, 110), C(255, 242, 186) }),
        ("de Meteorito Celeste", 5, new[] { C(28, 18, 46), C(58, 38, 90), C(98, 68, 148), C(148, 118, 208), C(206, 196, 255) }),
    };

    [MenuItem("Ferramentas/Itens/Criar Itens dos Reinos")]
    public static void CriarTudo()
    {
        Pasta(PastaSprites);
        Pasta(PastaFerramentas);
        Pasta(PastaMutantes);

        CriarFerramentas();
        ItemData madeira = CriarMadeiraAntiga();
        CriarPrefabTronco();
        CriarBateria();
        CriarCanalizador();
        int mutantes = CriarMutantes();

        AssetDatabase.SaveAssets();
        ConstruirRegistroItens.Construir();
        SalvarPrevia();
        Debug.Log($"[Reinos] 10 ferramentas, Madeira Antiga, tronco antigo, canalizador, bateria e {mutantes} colheitas mutantes criados. Prévia em {Previa}.");
    }

    [MenuItem("Ferramentas/Itens/Previa dos Itens dos Reinos")]
    public static void SalvarPrevia()
    {
        Directory.CreateDirectory("Prints");
        var quadros = new List<(Tela tela, int coluna, int linha)>();
        int linhaAtual = 0;

        // Linha 0/1: machados e picaretas (inicial + níveis 1-5).
        for (int f = 0; f < 2; f++)
        {
            Tela baseIcone = LerPng(f == 0 ? IconeMachado : IconePicareta);
            if (baseIcone == null) continue;
            quadros.Add((baseIcone, 0, linhaAtual));
            for (int n = 0; n < Niveis.Length; n++) quadros.Add((IconeDoNivel(baseIcone, n), n + 1, linhaAtual));
            linhaAtual++;
        }

        // Linha: madeira antiga, bateria, obsidiana (3 estágios).
        Tela mad = LerPng(IconeMadeira);
        if (mad != null) quadros.Add((MadeiraAntiga(mad), 0, linhaAtual));
        quadros.Add((Bateria(), 1, linhaAtual));
        Sprite[] obs = ObsidianaSelada.Sprites();
        for (int i = 0; i < obs.Length; i++) quadros.Add((DoSprite(obs[i]), 2 + i, linhaAtual));
        linhaAtual++;

        // Linha: tronco antigo e canalizador (maiores, ocupam 2 células).
        quadros.Add((Tronco(), 0, linhaAtual));
        quadros.Add((Canalizador(), 2, linhaAtual));
        linhaAtual += 2;

        // Mutantes: comum e mutante lado a lado, 3 pares por linha.
        int par = 0;
        foreach (CropData planta in TodasAsPlantas())
        {
            Tela comum = DoSprite(planta.HarvestedItem != null ? planta.HarvestedItem.icon : null);
            if (comum == null) continue;
            quadros.Add((comum, (par % 3) * 2, linhaAtual + par / 3));
            quadros.Add((Mutante(comum), (par % 3) * 2 + 1, linhaAtual + par / 3));
            par++;
        }
        int linhas = linhaAtual + (par + 2) / 3;

        const int Zoom = 5, Celula = 36;
        int largura = 6 * Celula * Zoom, altura = Mathf.Max(1, linhas) * Celula * Zoom;
        var px = new Color32[largura * altura];
        for (int i = 0; i < px.Length; i++) px[i] = C(96, 140, 74);
        foreach (var (tela, coluna, linha) in quadros)
        {
            int x = (coluna * Celula + (Celula - Mathf.Min(tela.L, Celula * 2)) / 2) * Zoom;
            int y = ((linhas - 1 - linha) * Celula + 2) * Zoom;
            if (tela.A > Celula) y = ((linhas - 2 - linha) * Celula + 2) * Zoom;
            Colar(px, largura, altura, tela, Mathf.Max(0, x), Mathf.Max(0, y), Zoom);
        }

        var tex = new Texture2D(largura, altura, TextureFormat.RGBA32, false);
        tex.SetPixels32(px);
        tex.Apply();
        File.WriteAllBytes(Previa, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        Debug.Log($"[Reinos] Prévia salva em {Previa}.");
    }

    // ------------------------------------------------------------------
    // Reino 3: ferramentas por minério
    // ------------------------------------------------------------------

    private static void CriarFerramentas()
    {
        foreach (var (nome, caminho, tipo) in new[] { ("Machado", IconeMachado, TipoFerramenta.Machado), ("Picareta", IconePicareta, TipoFerramenta.Picareta) })
        {
            Tela baseIcone = LerPng(caminho);
            if (baseIcone == null) { Debug.LogWarning("[Reinos] Ícone base não encontrado: " + caminho); continue; }
            for (int n = 0; n < Niveis.Length; n++)
            {
                string arquivo = $"{nome}_{n + 1}";
                Sprite icone = SalvarSprite(arquivo, IconeDoNivel(baseIcone, n), new Vector2(0.5f, 0.5f));
                var item = Carregar<ItemFerramenta>($"{PastaFerramentas}/{arquivo}.asset");
                item.id = "ferramenta_" + arquivo.ToLowerInvariant();
                item.itemName = $"{nome} {Niveis[n].nome}";
                item.icon = icone;
                item.isStackable = false;
                item.maxStack = 1;
                item.tipo = tipo;
                item.nivel = n + 1;
                item.reinoExigido = Niveis[n].reino;
                EditorUtility.SetDirty(item);
            }
        }
    }

    // Repinta o metal da ferramenta inicial com a rampa do minério; o cabo de
    // madeira (cores quentes) fica igual. Do nível 3 em diante, brilhos.
    private static Tela IconeDoNivel(Tela baseIcone, int nivel)
    {
        var t = new Tela(baseIcone.L, baseIcone.A);
        Color32[] rampa = Niveis[nivel].rampa;
        float min = 1f, max = 0f;
        var metal = new bool[t.Px.Length];
        for (int i = 0; i < t.Px.Length; i++)
        {
            Color32 c = baseIcone.Px[i];
            t.Px[i] = c;
            if (c.a < 100 || c.r > c.b + 14) continue;   // transparente ou madeira/couro
            metal[i] = true;
            float l = Luz(c);
            min = Mathf.Min(min, l);
            max = Mathf.Max(max, l);
        }
        for (int i = 0; i < t.Px.Length; i++)
        {
            if (!metal[i]) continue;
            float k = max > min ? (Luz(baseIcone.Px[i]) - min) / (max - min) : 0.5f;
            t.Px[i] = rampa[Mathf.Clamp(Mathf.RoundToInt(k * (rampa.Length - 1)), 0, rampa.Length - 1)];
        }

        if (Niveis[nivel].reino > 0)
        {
            // Brilho espiritual: 2 faíscas sobre os pontos mais claros do metal.
            int postos = 0;
            for (int i = t.Px.Length - 1; i >= 0 && postos < 2; i--)
            {
                if (!metal[i] || Luz(baseIcone.Px[i]) < max - 0.02f) continue;
                int x = i % t.L, y = i / t.L;
                t.P(x, y, C(255, 255, 255));
                if (t.Pegar(x + 1, y + 1).a == 0) t.P(x + 1, y + 1, new Color32(rampa[4].r, rampa[4].g, rampa[4].b, 200));
                postos++;
                i -= t.L * 3;
            }
        }
        return t;
    }

    // ------------------------------------------------------------------
    // Reino 3: Madeira Antiga e tronco antigo
    // ------------------------------------------------------------------

    private static ItemData CriarMadeiraAntiga()
    {
        Tela baseIcone = LerPng(IconeMadeira);
        Sprite icone = baseIcone != null ? SalvarSprite("Madeira_Antiga", MadeiraAntiga(baseIcone), new Vector2(0.5f, 0.5f)) : null;
        var item = Carregar<ItemData>(ItemMadeiraAntiga);
        item.id = "madeira_antiga";
        item.itemName = "Madeira Antiga";
        item.icon = icone;
        item.isStackable = true;
        item.maxStack = 99;
        EditorUtility.SetDirty(item);

        if (AssetDatabase.LoadAssetAtPath<GameObject>(DropMadeiraAntiga) == null) AssetDatabase.CopyAsset(DropMadeira, DropMadeiraAntiga);
        GameObject drop = PrefabUtility.LoadPrefabContents(DropMadeiraAntiga);
        drop.name = "Madeira_Antiga";
        SpriteRenderer sr = drop.GetComponentInChildren<SpriteRenderer>();
        if (sr != null && icone != null) sr.sprite = icone;
        var coletavel = new SerializedObject(drop.GetComponent<CollectibleItem>());
        coletavel.FindProperty("itemData").objectReferenceValue = item;
        coletavel.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.SaveAsPrefabAsset(drop, DropMadeiraAntiga);
        PrefabUtility.UnloadPrefabContents(drop);
        return item;
    }

    // Toras comuns com o cerne escurecido (vinho/roxo) e manchas de musgo.
    private static Tela MadeiraAntiga(Tela baseIcone)
    {
        var t = new Tela(baseIcone.L, baseIcone.A);
        var rampa = new[] { C(40, 20, 26), C(70, 36, 42), C(104, 56, 58), C(140, 84, 78), C(182, 126, 108) };
        float min = 1f, max = 0f;
        foreach (Color32 c in baseIcone.Px) if (c.a > 100) { min = Mathf.Min(min, Luz(c)); max = Mathf.Max(max, Luz(c)); }
        for (int i = 0; i < t.Px.Length; i++)
        {
            Color32 c = baseIcone.Px[i];
            if (c.a <= 100) continue;
            float k = max > min ? (Luz(c) - min) / (max - min) : 0.5f;
            t.Px[i] = rampa[Mathf.Clamp(Mathf.RoundToInt(k * 4f), 0, 4)];
            int x = i % t.L, y = i / t.L;
            if (k > 0.45f && k < 0.8f && (x * 7 + y * 3) % 11 == 0) t.Px[i] = C(96, 146, 70);   // musgo
        }
        return t;
    }

    private static void CriarPrefabTronco()
    {
        Sprite desenho = SalvarSprite("Tronco_Antigo", Tronco(), new Vector2(0.5f, 0f));
        Pasta("Assets/Prefab/Chines");
        var raiz = new GameObject("Tronco Antigo");
        int camada = LayerMask.NameToLayer("Tree");
        if (camada >= 0) raiz.layer = camada;
        var filho = new GameObject("Desenho");
        filho.transform.SetParent(raiz.transform, false);
        filho.layer = raiz.layer;
        var sr = filho.AddComponent<SpriteRenderer>();
        sr.sprite = desenho;
        sr.sortingOrder = 5;
        var colisor = raiz.AddComponent<BoxCollider2D>();
        colisor.size = new Vector2(1.4f, 0.8f);
        colisor.offset = new Vector2(0f, 0.45f);
        raiz.AddComponent<TroncoAntigo>();
        var arvore = new SerializedObject(raiz.GetComponent<TroncoAntigo>());
        arvore.FindProperty("dropItemPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(DropMadeiraAntiga);
        arvore.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.SaveAsPrefabAsset(raiz, PrefabTronco);
        Object.DestroyImmediate(raiz);
    }

    // Tronco velho e largo em 3/4: raízes abertas, casca com sulcos, o topo
    // partido mostrando os anéis, musgo na face iluminada e um galho seco.
    private static Tela Tronco()
    {
        var t = new Tela(32, 44);
        var casca = new[] { C(46, 30, 22), C(74, 50, 34), C(104, 72, 48), C(136, 98, 64), C(166, 126, 86) };
        var cerne = new[] { C(150, 104, 66), C(186, 140, 92), C(214, 176, 124) };
        var musgo = new[] { C(56, 96, 44), C(86, 136, 60), C(128, 176, 84) };

        // Raízes: base mais larga, abrindo para os lados.
        for (int y = 2; y < 8; y++)
        {
            int meia = 13 - (y - 2);
            for (int x = 16 - meia; x <= 15 + meia; x++)
            {
                int tom = x < 12 ? 3 : x < 18 ? 2 : 1;
                if ((x + y) % 6 == 0) tom = Mathf.Max(0, tom - 1);
                t.P(x, y, casca[tom]);
            }
        }
        // Corpo do tronco.
        for (int y = 6; y < 34; y++)
        {
            int esquerda = 8 + (y > 28 ? 1 : 0), direita = 23 - (y > 30 ? 1 : 0);
            for (int x = esquerda; x <= direita; x++)
            {
                int tom = x < 11 ? 4 : x < 15 ? 3 : x < 20 ? 2 : 1;
                if ((x - 9) % 3 == 0 && (y + x) % 7 != 0) tom = Mathf.Max(0, tom - 1);   // sulcos da casca
                t.P(x, y, casca[tom]);
            }
        }
        // Topo partido com os anéis (elipse vista de cima).
        for (int x = 8; x <= 23; x++)
            for (int y = 30; y <= 38; y++)
            {
                float dx = (x - 15.5f) / 8f, dy = (y - 34f) / 4f;
                float d = dx * dx + dy * dy;
                if (d > 1f) continue;
                int anel = Mathf.FloorToInt(Mathf.Sqrt(d) * 4f);
                t.P(x, y, anel % 2 == 0 ? cerne[2] : cerne[1]);
                if (d > 0.82f) t.P(x, y, casca[3]);
            }
        t.P(15, 34, cerne[0]); t.P(16, 34, cerne[0]);
        // Lascas pontudas na borda partida.
        t.P(10, 38, casca[3]); t.P(11, 39, casca[3]); t.P(20, 38, casca[2]); t.P(21, 39, casca[2]); t.P(21, 40, casca[1]);
        // Galho seco à esquerda.
        t.LinhaGrossa(8, 22, 3, 27, casca[2], 2);
        t.P(2, 28, casca[3]);
        // Musgo na face de luz e nas raízes.
        int[,] manchas = { { 9, 26 }, { 10, 27 }, { 9, 18 }, { 10, 17 }, { 11, 18 }, { 6, 6 }, { 7, 5 }, { 8, 6 }, { 22, 4 }, { 24, 5 }, { 12, 31 }, { 13, 32 }, { 11, 31 } };
        for (int i = 0; i < manchas.GetLength(0); i++)
        {
            int x = manchas[i, 0], y = manchas[i, 1];
            t.P(x, y, musgo[1]); t.P(x + 1, y, musgo[2]); t.P(x, y - 1, musgo[0]);
        }
        ContornarCor(t);
        SombraChao(t, 16, 2, 14, 2);
        return t;
    }

    // ------------------------------------------------------------------
    // Reino 5: canalizador de Qi e bateria
    // ------------------------------------------------------------------

    private static void CriarBateria()
    {
        Sprite icone = SalvarSprite(CanalizadorQi.NomeBateria, Bateria(), new Vector2(0.5f, 0.5f));
        var item = Carregar<ItemData>(ItemBateria);
        item.id = "bateria_qi";
        item.itemName = "Bateria de Qi";
        item.icon = icone;
        item.isStackable = true;
        item.maxStack = 20;
        EditorUtility.SetDirty(item);
    }

    // Cristal azul preso numa moldura octogonal de ouro.
    private static Tela Bateria()
    {
        var t = new Tela(16, 16);
        var ouro = new[] { C(120, 80, 30), C(186, 138, 56), C(236, 196, 104) };
        var azul = new[] { C(40, 80, 170), C(80, 140, 230), C(150, 200, 255), C(230, 245, 255) };
        for (int x = 2; x <= 13; x++)
            for (int y = 2; y <= 13; y++)
            {
                if (x + y < 6 || x + y > 24 || x - y > 9 || y - x > 9) continue;
                bool borda = x == 2 || x == 13 || y == 2 || y == 13 || x + y == 6 || x + y == 24 || x - y == 9 || y - x == 9;
                t.P(x, y, borda ? (y > 8 || x < 7 ? ouro[2] : ouro[1]) : ouro[0]);
            }
        // Cristal em losango no meio.
        for (int x = 4; x <= 11; x++)
            for (int y = 3; y <= 12; y++)
            {
                float d = Mathf.Abs(x - 7.5f) / 3.5f + Mathf.Abs(y - 7.5f) / 4.5f;
                if (d > 1f) continue;
                int tom = x < 7 && y > 7 ? 2 : x < 8 ? 1 : 0;
                if (d < 0.35f) tom = 2;
                t.P(x, y, azul[tom]);
            }
        t.P(6, 10, azul[3]); t.P(6, 9, azul[3]); t.P(7, 11, azul[2]);
        ContornarCor(t);
        return t;
    }

    private static void CriarCanalizador()
    {
        Sprite desenho = SalvarSprite(CanalizadorQi.NomeItem, Canalizador(), new Vector2(0.5f, 0f));
        var item = Carregar<ItemMovel>(ItemCanalizador);
        item.id = "movel_canalizador";
        item.itemName = "Canalizador de Qi";
        item.icon = desenho;
        item.isStackable = true;
        item.maxStack = 10;
        item.foraDeCasa = true;

        // Parte do prefab do baú, como o caldeirão: colisor e ordem certos.
        GameObject movel = PrefabUtility.LoadPrefabContents(PrefabBau);
        movel.name = CanalizadorQi.NomeItem;
        movel.GetComponent<SpriteRenderer>().sprite = desenho;
        movel.GetComponent<MovelCasa>().item = item;
        var colisor = movel.GetComponent<BoxCollider2D>();
        colisor.size = new Vector2(1.2f, 0.55f);
        colisor.offset = new Vector2(0f, 0.3f);
        item.prefab = PrefabUtility.SaveAsPrefabAsset(movel, PrefabCanalizador);
        PrefabUtility.UnloadPrefabContents(movel);
        EditorUtility.SetDirty(item);
    }

    // Pilar de jade sobre um pedestal de pedra, anéis e bocais de ouro e o
    // cristal azul no topo (o brilho por cima é feito no jogo, CanalizadorQi).
    private static Tela Canalizador()
    {
        var t = new Tela(24, 46);
        var pedra = new[] { C(70, 72, 80), C(104, 106, 112), C(140, 142, 146), C(176, 178, 180) };
        var jade = new[] { C(34, 92, 72), C(56, 132, 102), C(90, 176, 138), C(140, 214, 178), C(204, 246, 222) };
        var ouro = new[] { C(120, 80, 30), C(186, 138, 56), C(236, 196, 104) };
        var azul = new[] { C(40, 80, 170), C(80, 140, 230), C(150, 200, 255), C(235, 248, 255) };

        // Pedestal em 3/4: face da frente e o topo mais claro.
        t.Ret(3, 2, 18, 4, pedra[1]);
        t.Ret(3, 2, 5, 4, pedra[2]);
        t.Ret(3, 6, 18, 3, pedra[3]);
        t.LinhaH(3, 6, 18, pedra[2]);
        // Coluna de jade (luz à esquerda).
        for (int y = 8; y < 33; y++)
            for (int x = 7; x <= 16; x++)
            {
                int tom = x < 9 ? 4 : x < 11 ? 3 : x < 14 ? 2 : 1;
                if ((y - 10) % 6 == 0 && x > 8 && x < 15) tom = Mathf.Max(0, tom - 1);   // veio entalhado
                t.P(x, y, jade[tom]);
            }
        // Anéis de ouro e bocais nos lados.
        foreach (int y in new[] { 12, 26 })
        {
            t.Ret(6, y, 12, 2, ouro[1]);
            t.LinhaH(6, y + 1, 5, ouro[2]);
        }
        t.Ret(4, 19, 3, 2, ouro[1]); t.P(4, 20, ouro[2]);
        t.Ret(17, 19, 3, 2, ouro[0]); t.P(19, 20, ouro[1]);
        // Prato de lótus no topo.
        t.Ret(5, 33, 14, 2, ouro[1]);
        t.LinhaH(5, 34, 6, ouro[2]);
        t.P(4, 35, ouro[1]); t.P(19, 35, ouro[0]); t.P(8, 35, ouro[2]); t.P(15, 35, ouro[1]);
        // Cristal azul.
        for (int x = 7; x <= 16; x++)
            for (int y = 35; y <= 45; y++)
            {
                float d = Mathf.Abs(x - 11.5f) / 4f + Mathf.Abs(y - 40f) / 5.2f;
                if (d > 1f) continue;
                int tom = x < 11 && y > 39 ? 2 : x < 12 ? 1 : 0;
                if (d < 0.3f) tom = 2;
                t.P(x, y, azul[tom]);
            }
        t.P(9, 42, azul[3]); t.P(9, 41, azul[3]); t.P(10, 43, azul[2]);
        ContornarCor(t);
        SombraChao(t, 12, 1, 11, 2);
        return t;
    }

    // ------------------------------------------------------------------
    // Reino 2: colheitas mutantes
    // ------------------------------------------------------------------

    private static IEnumerable<CropData> TodasAsPlantas()
    {
        var lista = new List<CropData>();
        foreach (string guid in AssetDatabase.FindAssets("t:CropData"))
        {
            var planta = AssetDatabase.LoadAssetAtPath<CropData>(AssetDatabase.GUIDToAssetPath(guid));
            if (planta != null && planta.HarvestedItem != null) lista.Add(planta);
        }
        lista.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        return lista;
    }

    private static int CriarMutantes()
    {
        int criadas = 0;
        foreach (CropData planta in TodasAsPlantas())
        {
            ItemData comum = planta.HarvestedItem;
            Tela desenho = DoSprite(comum.icon);
            if (desenho == null) continue;
            string arquivo = comum.name + "_Mutante";
            Sprite icone = SalvarSprite("Mutantes/" + arquivo, Mutante(desenho), new Vector2(0.5f, 0.5f));
            var item = Carregar<ItemData>($"{PastaMutantes}/{arquivo}.asset");
            item.id = arquivo.ToLowerInvariant();
            item.itemName = comum.itemName + " Mutante";
            item.icon = icone;
            item.isStackable = true;
            item.maxStack = comum.maxStack;
            EditorUtility.SetDirty(item);

            var so = new SerializedObject(planta);
            so.FindProperty("colheitaMutante").objectReferenceValue = item;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(planta);
            criadas++;
        }
        return criadas;
    }

    // A mesma colheita com a cor puxada para o carmim/roxo, veios vermelhos
    // que seguem o desenho e 2 brilhos no alto. O contorno muda junto (fica
    // na cor escura do próprio objeto).
    private static Tela Mutante(Tela comum)
    {
        var t = new Tela(comum.L, comum.A);
        for (int i = 0; i < t.Px.Length; i++)
        {
            Color32 c = comum.Px[i];
            if (c.a == 0) continue;
            Color.RGBToHSV(c, out float h, out float s, out float v);
            float alvo = 0.93f;   // carmim puxado ao roxo
            float diferenca = Mathf.DeltaAngle(h * 360f, alvo * 360f) / 360f;
            h = Mathf.Repeat(h + diferenca * 0.6f, 1f);
            s = Mathf.Clamp01(s * 1.15f + 0.08f);
            Color nova = Color.HSVToRGB(h, s, v);
            Color32 n = nova;
            n.a = c.a;
            t.Px[i] = n;
        }
        // Veios: diagonais finas só no miolo (onde há cor dos dois lados).
        for (int x = 1; x < t.L - 1; x++)
            for (int y = 1; y < t.A - 1; y++)
            {
                if ((x + 2 * y) % 6 != 0) continue;
                if (t.Pegar(x - 1, y).a == 0 || t.Pegar(x + 1, y).a == 0 || t.Pegar(x, y - 1).a == 0 || t.Pegar(x, y + 1).a == 0) continue;
                if (Luz(t.Pegar(x, y)) < 0.18f) continue;   // não pinta o contorno
                t.P(x, y, C(214, 36, 64));
            }
        // Brilhos.
        int postos = 0;
        for (int y = t.A - 1; y >= 0 && postos < 2; y--)
            for (int x = t.L - 1; x >= 0 && postos < 2; x--)
            {
                if (t.Pegar(x, y).a == 0 || Luz(t.Pegar(x, y)) < 0.3f) continue;
                t.P(x, y, C(255, 214, 236));
                postos++;
                y -= 3;
                break;
            }
        return t;
    }

    // ------------------------------------------------------------------
    // Troncos antigos na fazenda e na floresta
    // ------------------------------------------------------------------

    [MenuItem("Ferramentas/Fazenda/Colocar Troncos Antigos")]
    public static void ColocarTroncos()
    {
        if (Application.isPlaying) { Debug.LogWarning("[Reinos] Saia do Play antes de colocar os troncos."); return; }
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabTronco);
        if (prefab == null) { Debug.LogWarning("[Reinos] Rode antes Ferramentas/Itens/Criar Itens dos Reinos."); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        string cenaAntes = EditorSceneManager.GetActiveScene().path;
        foreach (var (cena, quantos) in new[] { ("MainFarm", 3), ("Floresta", 4) })
        {
            string caminho = CaminhoCena(cena);
            if (caminho == null) { Debug.LogWarning("[Reinos] Cena não encontrada: " + cena); continue; }
            var aberta = EditorSceneManager.OpenScene(caminho, OpenSceneMode.Single);
            int postos = ColocarNaCena(prefab, quantos);
            EditorSceneManager.MarkSceneDirty(aberta);
            EditorSceneManager.SaveScene(aberta);
            Debug.Log($"[Reinos] {postos} troncos antigos em {cena}.");
        }
        if (!string.IsNullOrEmpty(cenaAntes)) EditorSceneManager.OpenScene(cenaAntes, OpenSceneMode.Single);
    }

    private static string CaminhoCena(string nome)
    {
        foreach (string guid in AssetDatabase.FindAssets(nome + " t:Scene"))
        {
            string caminho = AssetDatabase.GUIDToAssetPath(guid);
            if (Path.GetFileNameWithoutExtension(caminho) == nome) return caminho;
        }
        return null;
    }

    // Ao lado de árvores comuns, em lugar sem colisor, espalhados (pelo menos
    // 8 unidades entre um tronco e outro). Refaz do zero a cada vez.
    private static int ColocarNaCena(GameObject prefab, int quantos)
    {
        foreach (TroncoAntigo antigo in Object.FindObjectsByType<TroncoAntigo>(FindObjectsInactive.Include))
            Object.DestroyImmediate(antigo.gameObject);
        Physics2D.SyncTransforms();

        var arvores = new List<TreeObject>(Object.FindObjectsByType<TreeObject>(FindObjectsInactive.Exclude));
        arvores.Sort((a, b) => a.transform.position.x.CompareTo(b.transform.position.x));
        var postos = new List<Vector2>();
        Vector2[] lados = { new Vector2(2.5f, -0.5f), new Vector2(-2.5f, -0.5f), new Vector2(0f, -2.5f), new Vector2(3.5f, 1f) };

        // Percorre as árvores de forma espalhada (passo grande na lista).
        int passo = Mathf.Max(1, arvores.Count / (quantos * 2));
        for (int volta = 0; volta < passo && postos.Count < quantos; volta++)
        {
            for (int i = volta; i < arvores.Count && postos.Count < quantos; i += passo)
            {
                Vector2 baseArvore = arvores[i].transform.position;
                foreach (Vector2 lado in lados)
                {
                    Vector2 p = baseArvore + lado;
                    if (postos.Exists(o => Vector2.Distance(o, p) < 8f)) break;
                    if (!LivreAqui(p)) continue;
                    postos.Add(p);
                    break;
                }
            }
        }

        Debug.Log($"[Reinos] {arvores.Count} árvores comuns na cena; {postos.Count} lugares livres ao lado delas.");
        GameObject raiz = GameObject.Find("Troncos Antigos") ?? new GameObject("Troncos Antigos");
        for (int i = 0; i < postos.Count; i++)
        {
            var tronco = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            tronco.name = $"Tronco Antigo {i + 1}";   // o nome é a id no save
            tronco.transform.SetParent(raiz.transform, true);
            tronco.transform.position = new Vector3(postos[i].x, postos[i].y, 0f);
        }
        return postos.Count;
    }

    // Sem colisor sólido no lugar do tronco (gatilhos, como a área da fazenda
    // ou da câmera, não contam).
    private static bool LivreAqui(Vector2 p)
    {
        foreach (Collider2D c in Physics2D.OverlapBoxAll(p + new Vector2(0f, 0.8f), new Vector2(2.2f, 2f), 0f))
            if (c != null && !c.isTrigger) return false;
        return true;
    }

    // ------------------------------------------------------------------
    // Auxiliares
    // ------------------------------------------------------------------

    private static float Luz(Color32 c) => (c.r * 0.3f + c.g * 0.59f + c.b * 0.11f) / 255f;

    private static void Pasta(string caminho)
    {
        if (AssetDatabase.IsValidFolder(caminho)) return;
        string pai = Path.GetDirectoryName(caminho).Replace('\\', '/');
        Pasta(pai);
        AssetDatabase.CreateFolder(pai, Path.GetFileName(caminho));
    }

    private static T Carregar<T>(string caminho) where T : ScriptableObject
    {
        T asset = AssetDatabase.LoadAssetAtPath<T>(caminho);
        if (asset != null) return asset;
        asset = ScriptableObject.CreateInstance<T>();
        AssetDatabase.CreateAsset(asset, caminho);
        return asset;
    }

    // Lê um PNG do disco (não precisa da textura estar marcada como legível).
    private static Tela LerPng(string caminho)
    {
        if (!File.Exists(caminho)) return null;
        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        tex.LoadImage(File.ReadAllBytes(caminho));
        var t = new Tela(tex.width, tex.height);
        System.Array.Copy(tex.GetPixels32(), t.Px, t.Px.Length);
        Object.DestroyImmediate(tex);
        return t;
    }

    // Recorte de um sprite (de PNG importado ou textura criada em memória).
    private static Tela DoSprite(Sprite sprite)
    {
        if (sprite == null) return null;
        Texture2D origem = sprite.texture;
        string caminho = AssetDatabase.GetAssetPath(origem);
        Color32[] todos;
        int largura;
        if (!string.IsNullOrEmpty(caminho) && File.Exists(caminho))
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.LoadImage(File.ReadAllBytes(caminho));
            todos = tex.GetPixels32();
            largura = tex.width;
            Object.DestroyImmediate(tex);
        }
        else if (origem.isReadable)
        {
            todos = origem.GetPixels32();
            largura = origem.width;
        }
        else return null;

        Rect r = sprite.rect;
        var t = new Tela((int)r.width, (int)r.height);
        for (int x = 0; x < t.L; x++)
            for (int y = 0; y < t.A; y++)
            {
                int i = ((int)r.y + y) * largura + (int)r.x + x;
                if (i >= 0 && i < todos.Length) t.P(x, y, todos[i]);
            }
        return t;
    }

    private static Sprite SalvarSprite(string nome, Tela t, Vector2 pivo)
    {
        string png = $"{PastaSprites}/{nome}.png";
        Directory.CreateDirectory(Path.GetDirectoryName(png));
        var tex = new Texture2D(t.L, t.A, TextureFormat.RGBA32, false);
        tex.SetPixels32(t.Px);
        tex.Apply();
        if (!ArteItens.Nova(png)) File.WriteAllBytes(png, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(png);
        var imp = (TextureImporter)AssetImporter.GetAtPath(png);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.spritePixelsPerUnit = 16;
        imp.filterMode = FilterMode.Point;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.mipmapEnabled = false;
        var config = new TextureImporterSettings();
        imp.ReadTextureSettings(config);
        config.spriteAlignment = (int)SpriteAlignment.Custom;
        config.spritePivot = pivo;
        imp.SetTextureSettings(config);
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(png);
    }

    private static void Colar(Color32[] destino, int largura, int altura, Tela t, int x0, int y0, int zoom)
    {
        for (int x = 0; x < t.L; x++)
            for (int y = 0; y < t.A; y++)
            {
                Color32 c = t.Pegar(x, y);
                if (c.a == 0) continue;
                for (int i = 0; i < zoom; i++)
                    for (int j = 0; j < zoom; j++)
                    {
                        int px = x0 + x * zoom + i, py = y0 + y * zoom + j;
                        if (px < 0 || py < 0 || px >= largura || py >= altura) continue;
                        Color32 fundo = destino[py * largura + px];
                        float a = c.a / 255f;
                        destino[py * largura + px] = new Color32(
                            (byte)(c.r * a + fundo.r * (1 - a)), (byte)(c.g * a + fundo.g * (1 - a)), (byte)(c.b * a + fundo.b * (1 - a)), 255);
                    }
            }
    }
}
#endif
