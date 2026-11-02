#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

// Ícones dos itens (32x32) no estilo da arte nova. Cada ícone é descrito por
// formas (polígonos, traços grossos, elipses), cada uma com o seu
// sombreamento (luz em cima à esquerda), desenhado em 4x a resolução e
// reduzido escolhendo a cor que mais aparece em cada pixel: as silhuetas e
// curvas ficam limpas e o resultado continua sendo pixel art de verdade, com
// contorno na cor escura do próprio material.
//  - ferramentas da hotbar + os itens ItemFerramenta em
//    Assets/Resources/Ferramentas (o InventoryManager põe nos slots 1-5);
//  - drops de madeira e pedra, aplicados no item e no objeto que cai no chão.
public static class ArteFerramentas
{
    private const string PastaIcones = "Assets/Sprites/Ferramentas";
    private const string PastaItens = "Assets/Resources/Ferramentas";
    private const int T = 32;

    // Rampas de cor (escuro -> claro).
    private static readonly Color32[][] Rampas =
    {
        /* 0 madeira */ new[] { C(70, 42, 26), C(108, 68, 40), C(148, 100, 60), C(188, 138, 86), C(222, 180, 124) },
        /* 1 metal   */ new[] { C(56, 64, 82), C(92, 104, 126), C(138, 152, 174), C(188, 200, 216), C(240, 246, 255) },
        /* 2 ouro    */ new[] { C(120, 80, 30), C(170, 124, 48), C(214, 170, 72), C(240, 206, 110), C(255, 240, 180) },
        /* 3 laca    */ new[] { C(92, 18, 18), C(142, 30, 28), C(188, 44, 36), C(226, 82, 62), C(250, 140, 110) },
        /* 4 jade    */ new[] { C(34, 92, 72), C(56, 132, 102), C(90, 176, 138), C(140, 214, 178), C(204, 246, 222) },
        /* 5 cobre   */ new[] { C(40, 78, 70), C(62, 116, 100), C(92, 158, 134), C(136, 200, 170), C(196, 238, 214) },
        /* 6 couro   */ new[] { C(54, 30, 22), C(84, 48, 34), C(116, 70, 48), C(150, 98, 68), C(182, 130, 94) },
        /* 7 pedra   */ new[] { C(58, 60, 68), C(92, 96, 104), C(130, 134, 140), C(170, 174, 176), C(210, 212, 210) },
        /* 8 casca   */ new[] { C(52, 34, 24), C(82, 54, 36), C(112, 76, 50), C(140, 100, 66), C(170, 128, 88) },
    };
    private const int Madeira = 0, Metal = 1, Ouro = 2, Laca = 3, Jade = 4, Cobre = 5, Couro = 6, Pedra = 7, Casca = 8;

    [MenuItem("Ferramentas/Itens/Criar Ferramentas da Hotbar")]
    public static void Criar()
    {
        Directory.CreateDirectory(PastaIcones);
        Directory.CreateDirectory(PastaItens);
        CriarFerramenta("Machado", "machado", TipoFerramenta.Machado, Machado());
        CriarFerramenta("Enxada", "enxada", TipoFerramenta.Enxada, Enxada());
        CriarFerramenta("Picareta", "picareta", TipoFerramenta.Picareta, Picareta());
        CriarFerramenta("Regador", "regador", TipoFerramenta.Regador, Regador());
        CriarFerramenta("Espada", "espada", TipoFerramenta.Espada, Espada());

        Sprite madeira = SalvarIcone("Icone_Madeira", Toras(), 40);
        Sprite pedra = SalvarIcone("Icone_Pedra", PedraBruta(), 40);
        AtualizarDrop("Assets/Items/Wood.asset", "Assets/Sprites/Drops/Prefab/Wood.prefab", madeira, "Madeira");
        AtualizarDrop("Assets/Items/Stone.asset", "Assets/Sprites/Drops/Prefab/Stone.prefab", pedra, "Pedra");

        AssetDatabase.SaveAssets();
        Debug.Log("[Itens] Ícones das ferramentas e dos drops de madeira/pedra atualizados.");
    }

    // ------------------------------------------------------------------
    // Desenhos (coordenadas 0..32, y = 0 embaixo)
    // ------------------------------------------------------------------

    // Cabo de madeira com luz no lado de cima e empunhadura de couro trançada.
    private static void Cabo(Pincel p, Vector2 de, Vector2 ate, float largura, float couroAte)
    {
        p.Linha(de, ate, largura, largura * 0.9f, (u, v) =>
        {
            if (u < couroAte) return (Couro, ((int)(u * 30f) % 2 == 0 ? 3 : 2) - (v > 0.4f ? 1 : 0));
            int tom = v < -0.35f ? 4 : v < 0.1f ? 3 : v < 0.55f ? 2 : 1;
            if ((int)(u * 22f) % 5 == 0 && tom > 1) tom--;                        // veio
            return (Madeira, tom);
        });
    }

    private static Color32[] Machado()
    {
        var p = new Pincel(T);
        Cabo(p, new Vector2(4.5f, 3.5f), new Vector2(20f, 22f), 3.4f, 0.32f);
        // Lâmina em leque, gume claro na borda curva.
        p.Poligono(new[] { V(17.5f, 19.5f), V(21f, 26f), V(25f, 30.5f), V(29.5f, 28.5f), V(30f, 22f), V(28f, 16.5f), V(23.5f, 14.5f), V(20f, 16.5f) },
            (x, y) =>
            {
                float borda = Mathf.Max(0f, (x - 17f) * 0.55f + Mathf.Abs(y - 22f) * 0.25f);
                int tom = borda > 6.3f ? 4 : (y - x * 0.4f) > 13f ? 3 : (y - x * 0.4f) > 9f ? 2 : 1;
                return (Metal, tom);
            });
        // Costas da cabeça (talão) e anel dourado.
        p.Poligono(new[] { V(15f, 21f), V(17.5f, 24.5f), V(20f, 22.5f), V(17.5f, 19f) }, (x, y) => (Metal, y > 22f ? 2 : 1));
        p.Elipse(18.6f, 20.6f, 1.6f, 1.6f, (dx, dy) => (Ouro, dy - dx > 0.2f ? 4 : 2));
        return p.Finalizar();
    }

    private static Color32[] Enxada()
    {
        var p = new Pincel(T);
        Cabo(p, new Vector2(4.5f, 3.5f), new Vector2(20f, 23f), 3.4f, 0.32f);
        // Pescoço de ferro saindo do topo e lâmina larga virada para baixo.
        p.Linha(new Vector2(18.5f, 23.5f), new Vector2(26.5f, 25.5f), 2.6f, 2.4f, (u, v) => (Metal, v < 0f ? 3 : 2));
        p.Poligono(new[] { V(24.5f, 27f), V(30f, 27f), V(30.5f, 14f), V(24f, 13f) },
            (x, y) =>
            {
                int tom = y < 15f ? 4 : x < 26f ? 3 : x > 29f ? 1 : 2;           // fio brilhando embaixo
                return (Metal, tom);
            });
        p.Elipse(19.2f, 23.2f, 1.6f, 1.6f, (dx, dy) => (Ouro, dy - dx > 0.2f ? 4 : 2));
        return p.Finalizar();
    }

    private static Color32[] Picareta()
    {
        var p = new Pincel(T);
        Cabo(p, new Vector2(6f, 3.5f), new Vector2(17f, 21f), 3.4f, 0.34f);
        // Cabeça em meia-lua: grossa no meio e afinando até duas pontas.
        p.Arco(16.5f, 12.5f, 13.5f, 22f, 158f, 3.6f, 0.6f, (u, v) =>
        {
            float ponta = Mathf.Abs(u - 0.5f);
            int tom = ponta > 0.42f ? 4 : v < -0.2f ? 3 : v < 0.4f ? 2 : 1;
            return (Metal, tom);
        });
        p.Elipse(16.8f, 21.3f, 1.8f, 1.6f, (dx, dy) => (Ouro, dy - dx > 0.2f ? 4 : 2));
        return p.Finalizar();
    }

    private static Color32[] Regador()
    {
        var p = new Pincel(T);
        // Alça em arco atrás do corpo.
        p.Arco(13f, 17f, 7.5f, 10f, 170f, 2.4f, 2.4f, (u, v) => (Cobre, v < 0f ? 2 : 1));
        // Bico subindo para a direita (afinando) e o crivo na ponta.
        p.Linha(new Vector2(19f, 8.5f), new Vector2(27.5f, 18f), 3.2f, 1.8f, (u, v) => (Cobre, v < -0.2f ? 3 : 2));
        p.Elipse(28.3f, 19.2f, 2.4f, 1.6f, (dx, dy) => (Cobre, dy > 0.2f ? 4 : 2));
        // Corpo arredondado (cilindro deitado na luz), faixa dourada, tampa.
        p.Poligono(new[] { V(5.5f, 4f), V(21f, 4f), V(22f, 6f), V(22f, 15f), V(20.5f, 17f), V(6.5f, 17f), V(5f, 15f), V(4.5f, 6f) },
            (x, y) =>
            {
                float u = (x - 13.3f) / 8.7f;
                int tom = u < -0.6f ? 3 : u < 0.15f ? 4 : u < 0.6f ? 2 : 1;
                if (y < 5f) tom = 1;
                if (y > 11.6f && y < 13.4f) return (Ouro, u < 0f ? 4 : 2);
                return (Cobre, tom);
            });
        p.Elipse(13.3f, 17.2f, 4.5f, 1.2f, (dx, dy) => (Cobre, 1));
        p.Elipse(13.3f, 17.6f, 3.2f, 0.8f, (dx, dy) => (Cobre, 3));
        return p.Finalizar();
    }

    // Jian: lâmina reta com sulco central e ponta, guarda dourada, cabo de
    // laca vermelha com voltas douradas, pomo de jade e borla.
    private static Color32[] Espada()
    {
        var p = new Pincel(T);
        p.Linha(new Vector2(9.5f, 9.5f), new Vector2(28.5f, 28.5f), 3.6f, 0.4f, (u, v) =>
        {
            if (Mathf.Abs(v) < 0.22f) return (Metal, 2);                          // sulco
            return (Metal, v < 0f ? 4 : 3);
        });
        p.Linha(new Vector2(4f, 11f), new Vector2(11f, 4f), 2.6f, 2.6f, (u, v) => (Ouro, Mathf.Abs(u - 0.5f) < 0.14f ? 1 : v < 0f ? 4 : 3));
        p.Linha(new Vector2(7f, 7f), new Vector2(2.8f, 2.8f), 2.6f, 2.4f, (u, v) => ((int)(u * 8f) % 3 == 1 ? Ouro : Laca, v < 0f ? 3 : 2));
        p.Elipse(2.3f, 2.3f, 1.7f, 1.7f, (dx, dy) => (Jade, dy - dx > 0.2f ? 4 : 2));
        p.Linha(new Vector2(1.6f, 1.2f), new Vector2(0.4f, -2f), 1.4f, 1.2f, (u, v) => (Laca, 3));
        return p.Finalizar();
    }

    // Duas toras deitadas uma sobre a outra, pontas cortadas com anéis e casca
    // com veio, amarradas com corda.
    private static Color32[] Toras()
    {
        var p = new Pincel(T);
        foreach (var (y0, dx) in new[] { (9f, 0f), (17f, 2.5f) })
        {
            p.Linha(new Vector2(9f + dx, y0), new Vector2(27f + dx, y0 + 3f), 7.4f, 7.4f, (u, v) =>
            {
                int tom = v < -0.5f ? 4 : v < 0f ? 3 : v < 0.55f ? 2 : 1;
                if ((int)(u * 26f + v * 3f) % 4 == 0 && tom > 0) tom--;              // sulcos da casca
                return (Casca, tom);
            });
            // Ponta cortada: anéis claros e escuros alternados.
            p.Elipse(8.4f + dx, y0 - 0.1f, 3f, 3.8f, (ex, ey) =>
            {
                float r = Mathf.Sqrt(ex * ex + ey * ey);
                int tom = r > 0.85f ? 2 : ((int)(r * 6f) % 2 == 0 ? 4 : 3);
                if (r < 0.18f) tom = 2;
                return (Madeira, tom);
            });
        }
        p.Linha(new Vector2(19f, 4.5f), new Vector2(21.5f, 24.5f), 1.6f, 1.6f, (u, v) => (Couro, v < 0f ? 4 : 3));
        return p.Finalizar();
    }

    // Pedra bruta facetada: topo claro, face da esquerda média, da direita
    // escura, rachadura e uma pedrinha ao lado.
    private static Color32[] PedraBruta()
    {
        var p = new Pincel(T);
        // Facetas: topo (mais claro), esquerda, frente e direita (mais escura).
        Vector2 a = V(9f, 20f), b = V(15f, 26f), c = V(23f, 25f), d = V(28f, 19f), e = V(21f, 15f), f = V(12f, 15.5f);
        Vector2 g = V(4f, 11f), h = V(7f, 5f), i = V(14f, 3.5f), j = V(23f, 4f), k = V(27f, 9f);
        p.Poligono(new[] { g, a, f, i, h }, (x, y) => (Pedra, 3));                 // esquerda
        p.Poligono(new[] { f, e, j, i }, (x, y) => (Pedra, y > 12f ? 2 : 1));      // frente
        p.Poligono(new[] { e, d, k, j }, (x, y) => (Pedra, 1));                     // direita (sombra)
        p.Poligono(new[] { a, b, c, d, e, f }, (x, y) => (Pedra, x < 20f ? 4 : 3)); // topo
        // Arestas: as de cima pegam luz, a entre frente e direita é funda.
        p.Linha(f, e, 0.8f, 0.8f, (u, v) => (Pedra, 4));
        p.Linha(a, f, 0.7f, 0.7f, (u, v) => (Pedra, 4));
        p.Linha(e, j, 0.8f, 0.6f, (u, v) => (Pedra, 0));
        p.Linha(V(17f, 13f), V(15f, 7f), 0.6f, 0.5f, (u, v) => (Pedra, 0));       // rachadura
        p.Elipse(13f, 22f, 1.2f, 0.8f, (dx, dy) => (Pedra, 3));                    // pontinho no topo
        // Pedrinha solta ao lado.
        p.Poligono(new[] { V(26.5f, 2f), V(30.5f, 2.5f), V(31f, 5.5f), V(28f, 6.5f), V(25.5f, 4.5f) }, (x, y) => (Pedra, y > 4.5f ? 3 : 1));
        return p.Finalizar();
    }

    // ------------------------------------------------------------------
    // Pincel: desenha em 4x, reduz por "voto" da cor mais comum e contorna.
    // ------------------------------------------------------------------

    private class Pincel
    {
        private const int S = 4;
        private readonly int l;
        private readonly int[] codigo;   // -1 = vazio; senão rampa * 16 + tom

        public Pincel(int lado)
        {
            l = lado;
            codigo = new int[lado * S * lado * S];
            for (int i = 0; i < codigo.Length; i++) codigo[i] = -1;
        }

        private void Por(int sx, int sy, (int rampa, int tom) cor)
        {
            if (sx < 0 || sy < 0 || sx >= l * S || sy >= l * S) return;
            codigo[sy * l * S + sx] = cor.rampa * 16 + Mathf.Clamp(cor.tom, 0, 4);
        }

        private Vector2 Ponto(int sx, int sy) => new Vector2((sx + 0.5f) / S, (sy + 0.5f) / S);

        public void Poligono(Vector2[] pts, Func<float, float, (int, int)> cor)
        {
            for (int sx = 0; sx < l * S; sx++)
                for (int sy = 0; sy < l * S; sy++)
                {
                    Vector2 q = Ponto(sx, sy);
                    if (Dentro(pts, q)) Por(sx, sy, cor(q.x, q.y));
                }
        }

        // Traço grosso de a até b (largura pode afinar); cor(u ao longo 0..1, v de -1 a 1 na largura).
        public void Linha(Vector2 a, Vector2 b, float larguraIni, float larguraFim, Func<float, float, (int, int)> cor)
        {
            Vector2 d = b - a;
            float comp = d.magnitude;
            Vector2 dir = d / comp, normal = new Vector2(-dir.y, dir.x);
            for (int sx = 0; sx < l * S; sx++)
                for (int sy = 0; sy < l * S; sy++)
                {
                    Vector2 q = Ponto(sx, sy) - a;
                    float u = Vector2.Dot(q, dir) / comp;
                    if (u < 0f || u > 1f) continue;
                    float meia = Mathf.Lerp(larguraIni, larguraFim, u) / 2f;
                    float v = Vector2.Dot(q, normal) / Mathf.Max(0.01f, meia);
                    if (Mathf.Abs(v) > 1f) continue;
                    Por(sx, sy, cor(u, -v));   // v negativo = lado de cima/esquerda (luz)
                }
        }

        public void Elipse(float cx, float cy, float rx, float ry, Func<float, float, (int, int)> cor)
        {
            for (int sx = 0; sx < l * S; sx++)
                for (int sy = 0; sy < l * S; sy++)
                {
                    Vector2 q = Ponto(sx, sy);
                    float dx = (q.x - cx) / rx, dy = (q.y - cy) / ry;
                    if (dx * dx + dy * dy <= 1f) Por(sx, sy, cor(dx, dy));
                }
        }

        // Arco grosso (de grau0 a grau1), largura do meio e das pontas; cor(u 0..1, v -1..1, -1 = fora do arco).
        public void Arco(float cx, float cy, float raio, float grau0, float grau1, float larguraMeio, float larguraPonta, Func<float, float, (int, int)> cor)
        {
            for (int sx = 0; sx < l * S; sx++)
                for (int sy = 0; sy < l * S; sy++)
                {
                    Vector2 q = Ponto(sx, sy);
                    float dx = q.x - cx, dy = q.y - cy;
                    float ang = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
                    if (ang < 0f) ang += 360f;
                    if (ang < grau0 || ang > grau1) continue;
                    float u = (ang - grau0) / (grau1 - grau0);
                    float meia = Mathf.Lerp(larguraPonta, larguraMeio, Mathf.Sin(u * Mathf.PI)) / 2f;
                    float v = (Mathf.Sqrt(dx * dx + dy * dy) - raio) / meia;
                    if (Mathf.Abs(v) > 1f) continue;
                    Por(sx, sy, cor(u, -v));   // -1 = lado de fora (de cima)
                }
        }

        private static bool Dentro(Vector2[] pts, Vector2 q)
        {
            bool dentro = false;
            for (int i = 0, j = pts.Length - 1; i < pts.Length; j = i++)
            {
                if ((pts[i].y > q.y) != (pts[j].y > q.y) &&
                    q.x < (pts[j].x - pts[i].x) * (q.y - pts[i].y) / (pts[j].y - pts[i].y) + pts[i].x)
                    dentro = !dentro;
            }
            return dentro;
        }

        // Reduz para o tamanho final (cada pixel = a cor mais votada dos 16
        // subpixels; vazio se a maioria for vazia) e contorna.
        public Color32[] Finalizar()
        {
            var px = new Color32[l * l];
            var votos = new System.Collections.Generic.Dictionary<int, int>();
            for (int x = 0; x < l; x++)
                for (int y = 0; y < l; y++)
                {
                    votos.Clear();
                    int vazios = 0;
                    for (int i = 0; i < S; i++)
                        for (int j = 0; j < S; j++)
                        {
                            int c = codigo[(y * S + j) * l * S + x * S + i];
                            if (c < 0) { vazios++; continue; }
                            votos[c] = votos.TryGetValue(c, out int n) ? n + 1 : 1;
                        }
                    if (vazios > S * S / 2) continue;
                    int melhor = -1, mais = 0;
                    foreach (var kv in votos) if (kv.Value > mais) { mais = kv.Value; melhor = kv.Key; }
                    px[y * l + x] = Rampas[melhor / 16][melhor % 16];
                }
            return Contornar(px, l);
        }
    }

    private static Color32[] Contornar(Color32[] px, int l)
    {
        var copia = (Color32[])px.Clone();
        for (int x = 0; x < l; x++)
            for (int y = 0; y < l; y++)
            {
                if (copia[y * l + x].a > 128) continue;
                Color32? escolhido = null;
                int menor = int.MaxValue;
                foreach (var (vx, vy) in new[] { (x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1) })
                {
                    if (vx < 0 || vy < 0 || vx >= l || vy >= l) continue;
                    Color32 v = copia[vy * l + vx];
                    if (v.a <= 128) continue;
                    int brilho = v.r + v.g + v.b;
                    if (brilho < menor) { menor = brilho; escolhido = v; }
                }
                if (escolhido is Color32 c)
                    px[y * l + x] = new Color32((byte)(c.r * 0.3f + 6), (byte)(c.g * 0.3f + 6), (byte)(c.b * 0.34f + 10), 255);
            }
        return px;
    }

    private static Vector2 V(float x, float y) => new Vector2(x, y);
    private static Color32 C(byte r, byte g, byte b) => new Color32(r, g, b, 255);

    // ------------------------------------------------------------------
    // Arquivos
    // ------------------------------------------------------------------

    private static Sprite SalvarIcone(string nome, Color32[] px, float ppu)
    {
        string png = $"{PastaIcones}/{nome}.png";
        var tex = new Texture2D(T, T, TextureFormat.RGBA32, false);
        tex.SetPixels32(px);
        tex.Apply();
        File.WriteAllBytes(png, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(png);
        var imp = (TextureImporter)AssetImporter.GetAtPath(png);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.spritePixelsPerUnit = ppu;
        imp.filterMode = FilterMode.Point;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.mipmapEnabled = false;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(png);
    }

    private static void CriarFerramenta(string nome, string id, TipoFerramenta tipo, Color32[] px)
    {
        Sprite icone = SalvarIcone("Icone_" + nome, px, 32);
        string caminho = $"{PastaItens}/{nome}.asset";
        var item = AssetDatabase.LoadAssetAtPath<ItemFerramenta>(caminho);
        if (item == null)
        {
            item = ScriptableObject.CreateInstance<ItemFerramenta>();
            AssetDatabase.CreateAsset(item, caminho);
        }
        item.id = "ferramenta_" + id;
        item.itemName = nome;
        item.icon = icone;
        item.isStackable = false;
        item.maxStack = 1;
        item.tipo = tipo;
        EditorUtility.SetDirty(item);
    }

    private static void AtualizarDrop(string caminhoItem, string caminhoPrefab, Sprite sprite, string nome)
    {
        var item = AssetDatabase.LoadAssetAtPath<ItemData>(caminhoItem);
        if (item != null)
        {
            item.icon = sprite;
            item.itemName = nome;
            EditorUtility.SetDirty(item);
        }

        if (AssetDatabase.LoadAssetAtPath<GameObject>(caminhoPrefab) == null) return;
        GameObject conteudo = PrefabUtility.LoadPrefabContents(caminhoPrefab);
        foreach (SpriteRenderer sr in conteudo.GetComponentsInChildren<SpriteRenderer>(true)) sr.sprite = sprite;
        PrefabUtility.SaveAsPrefabAsset(conteudo, caminhoPrefab);
        PrefabUtility.UnloadPrefabContents(conteudo);
    }
}
#endif
