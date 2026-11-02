#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

// Portal da masmorra (fica no paredão norte da pedreira, no lugar da antiga
// pedra-selo): portão lunar de pedra com veios de jade sobre uma base redonda
// em 3/4, placa de talismã no topo e um redemoinho de energia violeta/jade
// girando dentro (4 quadros lado a lado, recortados como sprites).
public static class ArtePortal
{
    public const string Caminho = "Assets/Tiles/Art/Mina Xianxia/Passagens/Portal_Masmorra.png";
    private const int L = 56, A = 72, Quadros = 4;

    private static readonly Color32 Vazio = new Color32(0, 0, 0, 0);
    private static readonly Color32[] Pedra = { new Color32(58, 62, 66, 255), new Color32(88, 96, 98, 255), new Color32(122, 132, 128, 255), new Color32(160, 170, 160, 255), new Color32(198, 206, 192, 255) };
    private static readonly Color32[] Energia = { new Color32(34, 16, 58, 255), new Color32(76, 36, 128, 255), new Color32(124, 72, 186, 255), new Color32(110, 206, 170, 255), new Color32(214, 255, 236, 255) };
    private static readonly Color32 JadeVeio = new Color32(96, 176, 136, 255);
    private static readonly Color32 Ouro = new Color32(226, 184, 88, 255);
    private static readonly Color32 OuroEscuro = new Color32(150, 108, 44, 255);
    private static readonly Color32 Vermelho = new Color32(176, 38, 32, 255);
    private static readonly Color32 VermelhoClaro = new Color32(220, 80, 60, 255);

    [MenuItem("Ferramentas/Pedreira/Desenhar Portal da Masmorra")]
    public static void Criar()
    {
        var px = new Color32[L * Quadros * A];
        for (int q = 0; q < Quadros; q++)
        {
            Color32[] quadro = DesenharQuadro(q);
            for (int x = 0; x < L; x++)
                for (int y = 0; y < A; y++)
                    px[y * L * Quadros + q * L + x] = quadro[y * L + x];
        }

        var tex = new Texture2D(L * Quadros, A, TextureFormat.RGBA32, false);
        tex.SetPixels32(px);
        tex.Apply();
        File.WriteAllBytes(Caminho, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(Caminho);
        var imp = (TextureImporter)AssetImporter.GetAtPath(Caminho);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Multiple;
        imp.spritePixelsPerUnit = 16;
        imp.filterMode = FilterMode.Point;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.mipmapEnabled = false;
        var fatias = new SpriteMetaData[Quadros];
        for (int q = 0; q < Quadros; q++)
        {
            fatias[q] = new SpriteMetaData
            {
                name = $"Portal_Masmorra_{q}",
                rect = new Rect(q * L, 0, L, A),
                alignment = (int)SpriteAlignment.BottomCenter,
                pivot = new Vector2(0.5f, 0f),
            };
        }
#pragma warning disable 0618
        imp.spritesheet = fatias;
#pragma warning restore 0618
        imp.SaveAndReimport();
        Debug.Log("[Portal] Portal da masmorra desenhado em " + Caminho);
    }

    private static Color32[] DesenharQuadro(int q)
    {
        var px = new Color32[L * A];
        for (int i = 0; i < px.Length; i++) px[i] = Vazio;
        int cx = L / 2;

        // Sombra no chão e base redonda (topo claro visto de cima, frente escura).
        Elipse(px, cx, 6, 26, 6, new Color32(14, 12, 18, 90), true);
        for (int y = 3; y <= 7; y++) Elipse(px, cx, y, 24, 6, y < 6 ? Pedra[1] : Pedra[2], false);
        Elipse(px, cx, 8, 24, 6, Pedra[3], false);
        Elipse(px, cx, 8, 20, 4, Pedra[2], false);
        Anel(px, cx, 8, 17, 3, JadeVeio);                       // anel entalhado com jade
        for (int x = cx - 24; x <= cx + 24; x += 6) { P(px, x, 3, Pedra[0]); }   // juntas da frente

        // Portão lunar: anel de pedra (luz em cima à esquerda) e moldura.
        int gy = 38, rOut = 22, rIn = 16;
        for (int x = cx - rOut - 1; x <= cx + rOut + 1; x++)
            for (int y = gy - rOut - 1; y <= gy + rOut + 1; y++)
            {
                float dx = x - cx, dy = y - gy, r = Mathf.Sqrt(dx * dx + dy * dy);
                if (r > rOut || r < rIn || y < 10) continue;
                float luz = (-dx * 0.6f + dy * 0.7f) / rOut;
                int tom = luz > 0.45f ? 4 : luz > 0.1f ? 3 : luz > -0.3f ? 2 : 1;
                if (r > rOut - 1 || r < rIn + 1) tom = Mathf.Max(0, tom - 1);       // arestas
                if (((int)(Mathf.Atan2(dy, dx) * 9f) % 3 == 0) && r > rIn + 2 && r < rOut - 2) tom = Mathf.Max(0, tom - 1); // blocos
                P(px, x, y, Pedra[tom]);
            }
        // Veios de jade e pés do portão apoiados na base.
        for (int k = 0; k < 24; k++)
        {
            float a = k / 24f * Mathf.PI * 2f;
            P(px, cx + Mathf.RoundToInt(Mathf.Cos(a) * (rIn + 3)), gy + Mathf.RoundToInt(Mathf.Sin(a) * (rIn + 3)), JadeVeio);
        }
        foreach (int lado in new[] { -1, 1 })
        {
            int x0 = cx + lado * 17;
            for (int y = 9; y < 20; y++)
                for (int x = x0 - 3; x <= x0 + 3; x++)
                    P(px, x, y, x - x0 < -1 ? Pedra[3] : x - x0 > 1 ? Pedra[1] : Pedra[2]);
            for (int x = x0 - 4; x <= x0 + 4; x++) { P(px, x, 9, Pedra[0]); P(px, x, 20, Pedra[3]); }
        }

        // Redemoinho de energia dentro do anel (gira a cada quadro).
        float fase = q * Mathf.PI / 2f;
        for (int x = cx - rIn; x <= cx + rIn; x++)
            for (int y = gy - rIn; y <= gy + rIn; y++)
            {
                float dx = x - cx, dy = y - gy, r = Mathf.Sqrt(dx * dx + dy * dy);
                if (r >= rIn || y < 10) continue;
                float a = Mathf.Atan2(dy, dx);
                float v = Mathf.Sin(a * 3f + r * 0.55f - fase) + (1f - r / rIn) * 1.4f;
                int tom = v > 1.9f ? 4 : v > 1.1f ? 3 : v > 0.3f ? 2 : v > -0.5f ? 1 : 0;
                if (r < 3f) tom = 4;
                P(px, x, y, Energia[tom]);
            }
        // Faíscas que sobem.
        var rnd = new System.Random(q * 13 + 5);
        for (int i = 0; i < 6; i++)
        {
            int x = cx - 12 + rnd.Next(24), y = gy - 10 + rnd.Next(22);
            float dx = x - cx, dy = y - gy;
            if (dx * dx + dy * dy < (rIn - 2) * (rIn - 2)) P(px, x, y, Energia[4]);
        }

        // Placa de talismã no topo do portão.
        int ty = gy + rOut - 2;
        for (int x = cx - 7; x <= cx + 7; x++)
            for (int y = ty; y <= ty + 9; y++)
            {
                bool borda = x == cx - 7 || x == cx + 7 || y == ty || y == ty + 9;
                P(px, x, y, borda ? Ouro : (y > ty + 6 ? VermelhoClaro : Vermelho));
            }
        for (int y = ty + 2; y <= ty + 7; y++) P(px, cx, y, Ouro);  // caractere
        for (int x = cx - 3; x <= cx + 3; x++) { P(px, x, ty + 6, Ouro); P(px, x, ty + 3, OuroEscuro); }
        P(px, cx - 8, ty + 4, Ouro); P(px, cx + 8, ty + 4, Ouro);  // borlas

        Contornar(px);
        return px;
    }

    private static void P(Color32[] px, int x, int y, Color32 c)
    {
        if (x >= 0 && y >= 0 && x < L && y < A) px[y * L + x] = c;
    }

    private static void Elipse(Color32[] px, int cx, int cy, int rx, int ry, Color32 c, bool soVazio)
    {
        for (int x = cx - rx; x <= cx + rx; x++)
            for (int y = cy - ry; y <= cy + ry; y++)
            {
                float dx = (x - cx) / (float)rx, dy = (y - cy) / (float)ry;
                if (dx * dx + dy * dy > 1f) continue;
                if (soVazio && x >= 0 && y >= 0 && x < L && y < A && px[y * L + x].a > 0) continue;
                P(px, x, y, c);
            }
    }

    private static void Anel(Color32[] px, int cx, int cy, int rx, int ry, Color32 c)
    {
        for (int k = 0; k < 80; k++)
        {
            float a = k / 80f * Mathf.PI * 2f;
            P(px, cx + Mathf.RoundToInt(Mathf.Cos(a) * rx), cy + Mathf.RoundToInt(Mathf.Sin(a) * ry), c);
        }
    }

    // Contorno escuro na cor do próprio objeto, só em volta do que é sólido.
    private static void Contornar(Color32[] px)
    {
        var copia = (Color32[])px.Clone();
        for (int x = 0; x < L; x++)
            for (int y = 0; y < A; y++)
            {
                if (copia[y * L + x].a > 128) continue;
                foreach (var (vx, vy) in new[] { (x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1) })
                {
                    if (vx < 0 || vy < 0 || vx >= L || vy >= A) continue;
                    Color32 v = copia[vy * L + vx];
                    if (v.a <= 128) continue;
                    px[y * L + x] = new Color32((byte)(v.r * 0.3f + 6), (byte)(v.g * 0.3f + 6), (byte)(v.b * 0.34f + 10), 255);
                    break;
                }
            }
    }
}
#endif
