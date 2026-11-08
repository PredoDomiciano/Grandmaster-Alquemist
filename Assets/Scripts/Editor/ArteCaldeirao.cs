#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using static ArteInteriorChines;

// Alquimia básica: desenho do caldeirão e o móvel dele, as pílulas em quatro
// qualidades e as receitas (Resources/Receitas). Também libera o baú para ser
// colocado fora de casa. Pode rodar de novo: atualiza o que já existe.
// Menu: Ferramentas/Itens/Criar Caldeirao e Pilulas.
public static class ArteCaldeirao
{
    private const string PastaItens = "Assets/Items/Pilulas";
    private const string PastaReceitas = "Assets/Resources/Receitas";
    private const string ItemCaldeirao = "Assets/Items/Moveis/" + CaldeiraoCasa.NomeItem + ".asset";
    private const string ItemBau = "Assets/Items/Moveis/" + BauCasa.NomeItem + ".asset";
    private const string PrefabCaldeirao = "Assets/Prefab/Moveis/" + CaldeiraoCasa.NomeItem + ".prefab";
    private const string PrefabBau = "Assets/Prefab/Moveis/" + BauCasa.NomeItem + ".prefab";
    private const string Previa = "Temp/previa_alquimia.png";
    private const string PreviaQuadros = "Temp/previa_caldeirao.png";
    private const int Quadros = 8;
    private const float QuadrosPorSegundo = 8f;

    private const string Ginseng = "Assets/Crops/Ginseng/Item_Ginseng.asset";
    private const string Arroz = "Assets/Crops/ArrozJade/Item_ArrozJade.asset";
    private const string Lingzhi = "Assets/Crops/LingzhiPurpura/Item_LingzhiPurpura.asset";
    private const string Lotus = "Assets/Crops/LotusCarmesim/Item_LotusCarmesim.asset";
    private const string Erva = "Assets/Crops/ErvaLua/Item_ErvaLua.asset";

    private static readonly Color32[] Rubi = { C(104, 18, 24), C(160, 30, 34), C(212, 52, 46), C(244, 100, 80), C(255, 190, 160) };
    private static readonly Color32[] Esmeralda = { C(24, 84, 60), C(38, 124, 84), C(66, 170, 110), C(120, 214, 150), C(200, 246, 210) };
    private static readonly Color32[] Safira = { C(30, 40, 112), C(46, 66, 164), C(76, 104, 212), C(130, 160, 240), C(206, 222, 255) };
    private static readonly Color32[] Perola = { C(110, 118, 130), C(154, 162, 172), C(198, 204, 210), C(232, 236, 238), C(255, 255, 255) };

    private static readonly string[] Qualidades = { "Inferior", "Comum", "Superior", "Perfeita" };
    private static readonly float[] Forca = { 0.6f, 1f, 1.4f, 2f };
    private static readonly float[] Toxina = { 1.5f, 1f, 0.7f, 0.4f };

    private class Pilula
    {
        public string Arquivo, Nome, Efeito;
        public Color32[] Cor;
        public int Cura, Vigor, Qi;
        public float Purifica, Toxina;
        public string[] Ordem;
    }

    private static readonly Pilula[] Pilulas =
    {
        new Pilula { Arquivo = "Cura", Nome = "Pílula de Cura", Efeito = "Recupera a vida", Cor = Rubi, Cura = 40, Toxina = 6f,
            Ordem = new[] { Ginseng, Ginseng, Arroz } },
        new Pilula { Arquivo = "Vigor", Nome = "Pílula de Vigor", Efeito = "Recupera a estamina", Cor = Esmeralda, Vigor = 80, Toxina = 4f,
            Ordem = new[] { Arroz, Arroz, Ginseng } },
        new Pilula { Arquivo = "Qi", Nome = "Pílula de Qi", Efeito = "Recupera o Qi", Cor = Safira, Qi = 40, Toxina = 8f,
            Ordem = new[] { Erva, Lingzhi, Erva } },
        new Pilula { Arquivo = "Purificadora", Nome = "Pílula Purificadora", Efeito = "Reduz a toxicidade", Cor = Perola, Purifica = 25f,
            Ordem = new[] { Lotus, Erva, Lotus } },
    };

    [MenuItem("Ferramentas/Itens/Criar Caldeirao e Pilulas")]
    public static void CriarTudo()
    {
        if (!AssetDatabase.IsValidFolder(PastaItens)) AssetDatabase.CreateFolder("Assets/Items", "Pilulas");
        if (!AssetDatabase.IsValidFolder(PastaReceitas)) AssetDatabase.CreateFolder("Assets/Resources", "Receitas");

        CriarCaldeirao();

        ItemMovel bau = AssetDatabase.LoadAssetAtPath<ItemMovel>(ItemBau);
        bau.foraDeCasa = true;
        EditorUtility.SetDirty(bau);

        for (int i = 0; i < Pilulas.Length; i++) CriarPilula(Pilulas[i], i + 1);

        AssetDatabase.SaveAssets();
        ConstruirRegistroItens.Construir();
        SalvarPrevia();
        SalvarQuadros();
    }

    private static void CriarCaldeirao()
    {
        // O primeiro quadro também é o ícone do item.
        var quadros = new Sprite[Quadros];
        for (int i = 0; i < Quadros; i++)
        {
            string nome = i == 0 ? "Caldeirao_Alquimia" : $"Caldeirao_Alquimia_{i}";
            Salvar(nome, Caldeirao(i));
            quadros[i] = AssetDatabase.LoadAssetAtPath<Sprite>($"{Pasta}/{nome}.png");
        }
        Sprite desenho = quadros[0];

        ItemMovel item = Carregar<ItemMovel>(ItemCaldeirao);
        item.id = "movel_caldeirao";
        item.itemName = "Caldeirão de Alquimia";
        item.icon = desenho;
        item.isStackable = true;
        item.maxStack = 20;
        item.foraDeCasa = true;

        // Parte do prefab do baú, que já tem o colisor e a ordem de desenho certos.
        GameObject movel = PrefabUtility.LoadPrefabContents(PrefabBau);
        movel.name = CaldeiraoCasa.NomeItem;
        movel.GetComponent<SpriteRenderer>().sprite = desenho;
        movel.GetComponent<MovelCasa>().item = item;
        var colisor = movel.GetComponent<BoxCollider2D>();
        colisor.size = new Vector2(2.1f, 0.7f);
        colisor.offset = new Vector2(0f, 0.4f);
        movel.AddComponent<AnimacaoSprite>().Configurar(quadros, QuadrosPorSegundo);
        item.prefab = PrefabUtility.SaveAsPrefabAsset(movel, PrefabCaldeirao);
        PrefabUtility.UnloadPrefabContents(movel);
        EditorUtility.SetDirty(item);
    }

    private static void CriarPilula(Pilula p, int posicao)
    {
        var pilulas = new ItemPilula[Qualidades.Length];
        for (int q = 0; q < Qualidades.Length; q++)
        {
            string arquivo = $"Pilula_{p.Arquivo}_{Qualidades[q]}";
            Salvar(arquivo, Icone(p.Cor, q));

            ItemPilula item = Carregar<ItemPilula>($"{PastaItens}/{arquivo}.asset");
            item.id = arquivo.ToLowerInvariant();
            item.itemName = $"{p.Nome} {Qualidades[q]}";
            item.icon = AssetDatabase.LoadAssetAtPath<Sprite>($"{Pasta}/{arquivo}.png");
            item.isStackable = true;
            item.maxStack = 20;
            item.qualidade = (QualidadePilula)q;
            item.cura = Mathf.RoundToInt(p.Cura * Forca[q]);
            item.vigor = Mathf.RoundToInt(p.Vigor * Forca[q]);
            item.qi = Mathf.RoundToInt(p.Qi * Forca[q]);
            item.purifica = p.Purifica * Forca[q];
            item.toxina = p.Toxina * Toxina[q];
            EditorUtility.SetDirty(item);
            pilulas[q] = item;
        }

        ReceitaPilula receita = Carregar<ReceitaPilula>($"{PastaReceitas}/{posicao}_{p.Arquivo}.asset");
        receita.nome = p.Nome;
        receita.efeito = p.Efeito;
        receita.pilulas = pilulas;
        receita.ordem = new ItemData[p.Ordem.Length];
        for (int i = 0; i < p.Ordem.Length; i++) receita.ordem[i] = AssetDatabase.LoadAssetAtPath<ItemData>(p.Ordem[i]);
        EditorUtility.SetDirty(receita);
    }

    private static T Carregar<T>(string caminho) where T : ScriptableObject
    {
        T asset = AssetDatabase.LoadAssetAtPath<T>(caminho);
        if (asset != null) return asset;

        asset = ScriptableObject.CreateInstance<T>();
        AssetDatabase.CreateAsset(asset, caminho);
        return asset;
    }

    // ------------------------------------------------------------------
    // Desenhos
    // ------------------------------------------------------------------

    // Caldeirão de bronze em três pés, visto de 3/4: bojo redondo com a luz vindo
    // de cima e da esquerda, boca aberta com o líquido de jade, alças e fogo embaixo.
    // Cada quadro muda só o fogo, as bolhas e o vapor; o bronze fica parado.
    private static Tela Caldeirao(int quadro)
    {
        var t = new Tela(44, 44);
        SombraChao(t, 3, 0, 40, 4);
        Fogueira(t, quadro);

        // Pés: os dois da frente mais claros, o de trás na sombra.
        t.Ret(20, 3, 4, 7, Bronze[0]);
        foreach (int x in new[] { 8, 31 })
        {
            t.Ret(x, 1, 5, 11, Bronze[1]);
            t.LinhaV(x + 1, 2, 9, Bronze[2]);
            t.Ret(x - 1, 1, 7, 2, Bronze[0]);
        }

        // Bojo, faixa dourada com cravos e a sombra que ele faz na parte de baixo.
        Esfera(t, 22, 20, 17, 12, Bronze);
        t.LinhaH(6, 20, 32, Ouro);
        t.LinhaH(6, 19, 32, OuroEscuro);
        for (int x = 9; x < 37; x += 5) t.P(x, 17, Ouro);

        // Alças laterais, com o furo vazado.
        foreach (int x in new[] { 3, 37 })
        {
            t.Ret(x, 28, 4, 8, Bronze[2]);
            t.LinhaV(x, 28, 8, Bronze[3]);
            t.Ret(x + 1, 30, 2, 4, new Color32(0, 0, 0, 0));
        }

        // Boca: aro claro, interior escuro e o líquido brilhando.
        Elipse(t, 22, 31, 16, 5, Bronze[3]);
        t.LinhaH(10, 35, 24, Bronze[4]);
        Elipse(t, 22, 31, 13, 3, Ferro[0]);
        Elipse(t, 22, 30, 11, 2, Jade[2]);
        Elipse(t, 19 + Mathf.RoundToInt(Mathf.Sin(Fase(quadro, 0f)) * 2f), 30, 5, 1, Jade[3]);
        Bolha(t, 15, 30, quadro);
        Bolha(t, 22, 31, quadro + 3);
        Bolha(t, 28, 29, quadro + 6);

        ContornarCor(t);
        Vapor(t, quadro);   // depois do contorno: o vapor é translúcido e não tem borda
        return t;
    }

    private static float Fase(int quadro, float atraso) => quadro * Mathf.PI * 2f / Quadros + atraso;

    // Línguas de fogo de alturas diferentes, que sobem e descem fora de compasso.
    // O ciclo fecha em 8 quadros, sem pulo na volta.
    private static void Fogueira(Tela t, int quadro)
    {
        int brasa = quadro % 2 == 0 ? 6 : 5;
        Elipse(t, 22, 3, brasa + 3, 1, C(176, 74, 30));

        int[] colunas = { 15, 17, 19, 21, 23, 25, 27, 29 };
        for (int i = 0; i < colunas.Length; i++)
        {
            float onda = Mathf.Sin(Fase(quadro, i * 1.9f)) + 0.5f * Mathf.Sin(Fase(quadro * 2, i * 0.7f));
            int centro = 3 - Mathf.Abs(i - 3) / 2;   // mais alto no meio
            int altura = Mathf.Max(2, 3 + centro + Mathf.RoundToInt(onda * 1.6f));
            int x = colunas[i];

            t.Ret(x, 3, 2, altura, Fogo);
            t.Ret(x, 3, 2, Mathf.Max(1, altura - 2), FogoAmarelo);
            t.P(x + (quadro + i) % 2, 3 + altura, C(216, 72, 36));
        }
    }

    // Bolha que nasce, cresce e estoura no líquido.
    private static void Bolha(Tela t, int x, int y, int quadro)
    {
        switch (quadro % Quadros)
        {
            case 2:
                t.P(x, y, Jade[3]);
                break;
            case 3:
            case 4:
                t.P(x, y, Jade[4]);
                t.P(x + 1, y, Jade[3]);
                t.P(x, y + 1, Jade[3]);
                break;
            case 5:
                t.P(x - 1, y, Jade[4]);
                t.P(x + 2, y, Jade[4]);
                t.P(x, y + 1, Jade[4]);
                break;
        }
    }

    // Quatro fiapos subindo e sumindo, um atrás do outro.
    private static void Vapor(Tela t, int quadro)
    {
        for (int i = 0; i < 4; i++)
        {
            int passo = (quadro + i * 2) % Quadros;
            int y = 35 + passo;
            int x = 17 + i * 3 + Mathf.RoundToInt(Mathf.Sin(passo * 0.9f + i) * 1.5f);
            var cor = new Color32(232, 242, 236, (byte)(190 - passo * 22));
            t.P(x, y, cor);
            t.P(x + 1, y, cor);
            if (passo % 2 == 0) t.P(x, y + 1, cor);
        }
    }

    // Pílula redonda de 16x16. A qualidade aparece no brilho: a inferior é
    // apagada e manchada, a superior tem um brilho e a perfeita um halo dourado.
    private static Tela Icone(Color32[] cor, int qualidade)
    {
        var t = new Tela(16, 16);
        Color32[] tons = qualidade == 0 ? Apagar(cor) : cor;

        Esfera(t, 8, 8, 6, 6, tons);
        t.LinhaH(4, 7, 8, tons[1]);   // emenda do molde da pílula

        if (qualidade == 0)
        {
            t.P(6, 5, tons[0]); t.P(10, 10, tons[0]); t.P(9, 4, tons[0]);
        }
        ContornarCor(t);

        if (qualidade >= 2)
        {
            t.P(12, 13, Ouro); t.P(13, 12, FogoAmarelo); t.P(13, 14, Ouro); t.P(14, 13, Ouro);
        }
        if (qualidade == 3)
        {
            foreach (var (x, y) in new[] { (1, 8), (8, 15), (8, 0), (15, 8), (3, 3), (3, 13), (13, 3) }) t.P(x, y, Ouro);
            t.P(2, 2, FogoAmarelo); t.P(2, 12, FogoAmarelo);
        }
        return t;
    }

    private static Color32[] Apagar(Color32[] cor)
    {
        var apagada = new Color32[cor.Length];
        for (int i = 0; i < cor.Length; i++)
        {
            byte cinza = (byte)((cor[i].r + cor[i].g + cor[i].b) / 3);
            apagada[i] = Color32.Lerp(cor[i], new Color32(cinza, cinza, cinza, 255), 0.55f);
        }
        return apagada;
    }

    // Prévia ampliada para aprovar a arte: caldeirão e as pílulas em cada qualidade.
    private static void SalvarPrevia()
    {
        const int Zoom = 8, Celula = 20, Esquerda = 48;
        int largura = (Esquerda + Celula * Qualidades.Length) * Zoom, altura = Celula * Pilulas.Length * Zoom;
        var px = new Color32[largura * altura];
        for (int i = 0; i < px.Length; i++) px[i] = C(96, 140, 74);

        Colar(px, largura, Caldeirao(0), 2 * Zoom, (altura - 44 * Zoom) / 2, Zoom);
        for (int linha = 0; linha < Pilulas.Length; linha++)
        {
            for (int q = 0; q < Qualidades.Length; q++)
            {
                int x = (Esquerda + q * Celula + 2) * Zoom;
                int y = ((Pilulas.Length - 1 - linha) * Celula + 2) * Zoom;
                Colar(px, largura, Icone(Pilulas[linha].Cor, q), x, y, Zoom);
            }
        }

        var tex = new Texture2D(largura, altura, TextureFormat.RGBA32, false);
        tex.SetPixels32(px);
        tex.Apply();
        File.WriteAllBytes(Previa, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }

    // Os quadros do caldeirão lado a lado, em duas linhas.
    private static void SalvarQuadros()
    {
        const int Zoom = 5, Celula = 48, Colunas = Quadros / 2;
        int largura = Celula * Colunas * Zoom, altura = Celula * 2 * Zoom;
        var px = new Color32[largura * altura];
        for (int i = 0; i < px.Length; i++) px[i] = C(96, 140, 74);

        for (int i = 0; i < Quadros; i++)
        {
            int x = (i % Colunas * Celula + 2) * Zoom;
            int y = ((1 - i / Colunas) * Celula + 2) * Zoom;
            Colar(px, largura, Caldeirao(i), x, y, Zoom);
        }

        var tex = new Texture2D(largura, altura, TextureFormat.RGBA32, false);
        tex.SetPixels32(px);
        tex.Apply();
        File.WriteAllBytes(PreviaQuadros, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }

    private static void Colar(Color32[] px, int largura, Tela t, int x0, int y0, int zoom)
    {
        for (int x = 0; x < t.L * zoom; x++)
        {
            for (int y = 0; y < t.A * zoom; y++)
            {
                Color32 c = t.Pegar(x / zoom, y / zoom);
                if (c.a > 0) px[(y0 + y) * largura + x0 + x] = Color32.Lerp(px[(y0 + y) * largura + x0 + x], new Color32(c.r, c.g, c.b, 255), c.a / 255f);
            }
        }
    }
}
#endif
