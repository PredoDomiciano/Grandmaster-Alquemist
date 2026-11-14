#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// Poses de pesca da jogadora, tiradas das animações do machado (braços para
// trás no alto, para a frente, para baixo): apaga o machado (as cores que só
// existem na ferramenta: cabo marrom e lâmina azul-acinzentada) e os rastros
// soltos do golpe (pedaços desligados do corpo), e anota onde a mão segurava o
// cabo — é de lá que a Pescaria desenha a vara. Salva em Resources/Pesca/Poses
// e monta Resources/Pesca/PosesPesca.
// Menu: Ferramentas/Itens/Criar Poses de Pesca.
public static class ArtePescaPersonagem
{
    private const string PastaAxe = "Assets/Sprites/MCFem/Axe";
    private const string PastaSaida = "Assets/Resources/Pesca/Poses";
    private const int PPU = 16;

    private static readonly HashSet<Color32> CoresDaFerramenta = new HashSet<Color32>
    {
        new Color32(172, 109, 27, 255), new Color32(104, 57, 24, 255), new Color32(139, 80, 24, 255),
        new Color32(83, 82, 122, 255), new Color32(115, 119, 160, 255),
    };

    [MenuItem("Ferramentas/Itens/Criar Poses de Pesca")]
    public static void Criar()
    {
        Directory.CreateDirectory(PastaSaida);
        var poses = AssetDatabase.LoadAssetAtPath<PosesPesca>("Assets/Resources/Pesca/PosesPesca.asset");
        if (poses == null)
        {
            poses = ScriptableObject.CreateInstance<PosesPesca>();
            AssetDatabase.CreateAsset(poses, "Assets/Resources/Pesca/PosesPesca.asset");
        }
        (poses.lado, poses.maoLado) = Direcao("Right", "Lado");
        (poses.lado, poses.maoLado) = OlhoAberto(poses.lado, poses.maoLado);
        (poses.baixo, poses.maoBaixo) = Direcao("Down", "Baixo");
        (poses.cima, poses.maoCima) = Direcao("Up", "Cima");
        EditorUtility.SetDirty(poses);
        AssetDatabase.SaveAssets();
        Debug.Log("[Pesca] Poses de pesca da jogadora criadas em " + PastaSaida + ".");
    }

    private static (Sprite[], Vector2[]) Direcao(string sufixo, string nome)
    {
        string caminho = $"{PastaAxe}/MCF Axe {sufixo}.png";
        var folha = new Texture2D(2, 2);
        folha.LoadImage(File.ReadAllBytes(caminho));

        var quadros = new List<Sprite>();
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(caminho))
        {
            if (o is Sprite s) quadros.Add(s);
        }
        quadros.Sort((a, b) => a.rect.x.CompareTo(b.rect.x));

        var sprites = new Sprite[quadros.Count];
        var maos = new Vector2[quadros.Count];
        for (int i = 0; i < quadros.Count; i++)
        {
            Rect r = quadros[i].rect;
            int l = (int)r.width, a = (int)r.height;
            Color32[] px = folha.GetPixels32();
            var q = new Color32[l * a];
            for (int y = 0; y < a; y++)
                for (int x = 0; x < l; x++)
                    q[y * l + x] = px[((int)r.y + y) * folha.width + (int)r.x + x];

            Vector2 mao = Limpar(q, l, a);
            Vector2 pivo = quadros[i].pivot;   // em pixels, dentro do quadro
            maos[i] = (mao - pivo) / PPU;

            string png = $"{PastaSaida}/{nome}_{i}.png";
            var tex = new Texture2D(l, a, TextureFormat.RGBA32, false);
            tex.SetPixels32(q);
            tex.Apply();
            File.WriteAllBytes(png, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(png);
            var imp = (TextureImporter)AssetImporter.GetAtPath(png);
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = PPU;
            imp.filterMode = FilterMode.Point;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.mipmapEnabled = false;
            var config = new TextureImporterSettings();
            imp.ReadTextureSettings(config);
            config.spriteAlignment = (int)SpriteAlignment.Custom;
            config.spritePivot = new Vector2(pivo.x / l, pivo.y / a);
            imp.SetTextureSettings(config);
            imp.SaveAndReimport();
            sprites[i] = AssetDatabase.LoadAssetAtPath<Sprite>(png);
        }
        Object.DestroyImmediate(folha);
        return (sprites, maos);
    }

    // De lado, o quadro de braços baixos (3) vem do fim do golpe e tem os olhos
    // fechados de esforço: bom para a mordida, estranho para a espera. Cria o
    // quadro 5 = o 3 com o olho aberto do quadro 2 (cílio, íris e brilho), que
    // no 3 fica 2 pixels mais abaixo (a cabeça abaixa no golpe).
    // Coordenadas medidas nos quadros 96x96 (x 51-53; linhas de cima 42-44 no 2, 44-46 no 3).
    private static (Sprite[], Vector2[]) OlhoAberto(Sprite[] quadros, Vector2[] maos)
    {
        if (quadros == null || quadros.Length < 4) return (quadros, maos);
        Texture2D Ler(int i) { var t = new Texture2D(2, 2); t.LoadImage(File.ReadAllBytes($"{PastaSaida}/Lado_{i}.png")); return t; }
        Texture2D aberto = Ler(2), alvo = Ler(3);
        int a = alvo.height;
        for (int x = 51; x <= 53; x++)
            for (int linha = 0; linha < 3; linha++)
            {
                // Texture2D conta y de baixo para cima.
                Color c = aberto.GetPixel(x, a - 1 - (42 + linha));
                alvo.SetPixel(x, a - 1 - (44 + linha), c);
            }
        alvo.Apply();
        string png = $"{PastaSaida}/Lado_5.png";
        File.WriteAllBytes(png, alvo.EncodeToPNG());
        Object.DestroyImmediate(aberto);
        Object.DestroyImmediate(alvo);

        AssetDatabase.ImportAsset(png);
        var imp = (TextureImporter)AssetImporter.GetAtPath(png);
        var original = (TextureImporter)AssetImporter.GetAtPath($"{PastaSaida}/Lado_3.png");
        var config = new TextureImporterSettings();
        original.ReadTextureSettings(config);
        imp.SetTextureSettings(config);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.SaveAndReimport();

        var novos = new Sprite[6];
        var novasMaos = new Vector2[6];
        for (int i = 0; i < quadros.Length && i < 5; i++) { novos[i] = quadros[i]; novasMaos[i] = maos[i]; }
        novos[5] = AssetDatabase.LoadAssetAtPath<Sprite>(png);
        novasMaos[5] = maos[3];
        return (novos, novasMaos);
    }

    // Apaga a ferramenta e os pedaços soltos; devolve o ponto da mão (pixels).
    private static Vector2 Limpar(Color32[] q, int l, int a)
    {
        bool Opaco(int x, int y) => x >= 0 && y >= 0 && x < l && y < a && q[y * l + x].a > 0;
        bool Ferramenta(int x, int y) => Opaco(x, y) && CoresDaFerramenta.Contains(new Color32(q[y * l + x].r, q[y * l + x].g, q[y * l + x].b, 255));

        // Onde o cabo encosta no corpo = a mão.
        bool Pele(int x, int y)
        {
            if (!Opaco(x, y) || Ferramenta(x, y)) return false;
            Color32 c = q[y * l + x];
            return c.r > 190 && c.g > 130 && c.g < 225 && c.b > 90 && c.b < 205 && c.r > c.g && c.g > c.b;
        }
        var pega = new List<Vector2>();
        var pegaPele = new List<Vector2>();
        for (int x = 0; x < l; x++)
            for (int y = 0; y < a; y++)
            {
                if (!Ferramenta(x, y)) continue;
                foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                    if (Opaco(x + dx, y + dy) && !Ferramenta(x + dx, y + dy))
                    {
                        pega.Add(new Vector2(x + 0.5f, y + 0.5f));
                        if (Pele(x + dx, y + dy)) pegaPele.Add(new Vector2(x + dx + 0.5f, y + dy + 0.5f));
                        break;
                    }
            }
        for (int i = 0; i < q.Length; i++)
        {
            int x = i % l, y = i / l;
            if (Ferramenta(x, y)) q[i] = new Color32(0, 0, 0, 0);
        }

        // Pedaços conectados (8 vizinhos): fica o maior (o corpo) e o que estiver dentro dele.
        var comp = new int[l * a];
        var tamanhos = new List<int> { 0 };
        var caixas = new List<RectInt> { default };
        for (int i = 0; i < q.Length; i++)
        {
            if (q[i].a == 0 || comp[i] != 0) continue;
            int id = tamanhos.Count, n = 0;
            int xMin = l, yMin = a, xMax = 0, yMax = 0;
            var pilha = new Stack<int>();
            pilha.Push(i);
            comp[i] = id;
            while (pilha.Count > 0)
            {
                int j = pilha.Pop(), x = j % l, y = j / l;
                n++;
                xMin = Mathf.Min(xMin, x); yMin = Mathf.Min(yMin, y); xMax = Mathf.Max(xMax, x); yMax = Mathf.Max(yMax, y);
                for (int dx = -1; dx <= 1; dx++)
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        int nx = x + dx, ny = y + dy;
                        if (nx < 0 || ny < 0 || nx >= l || ny >= a) continue;
                        int k = ny * l + nx;
                        if (q[k].a > 0 && comp[k] == 0) { comp[k] = id; pilha.Push(k); }
                    }
            }
            tamanhos.Add(n);
            caixas.Add(new RectInt(xMin, yMin, xMax - xMin, yMax - yMin));
        }
        int maior = 1;
        for (int c = 2; c < tamanhos.Count; c++) if (tamanhos[c] > tamanhos[maior]) maior = c;
        RectInt corpo = caixas.Count > 1 ? caixas[maior] : default;
        for (int i = 0; i < q.Length; i++)
        {
            int c = comp[i];
            if (c == 0 || c == maior) continue;
            RectInt b = caixas[c];
            bool dentro = b.xMin >= corpo.xMin && b.xMax <= corpo.xMax && b.yMin >= corpo.yMin && b.yMax <= corpo.yMax;
            if (!dentro) q[i] = new Color32(0, 0, 0, 0);
        }

        if (pegaPele.Count > 0)
        {
            // A mão: média dos pixels de pele que seguram o cabo.
            Vector2 soma = Vector2.zero;
            foreach (Vector2 v in pegaPele) soma += v;
            return soma / pegaPele.Count;
        }
        if (pega.Count == 0) return new Vector2(corpo.center.x, corpo.center.y);
        // A mão é o ponto de pega mais perto do corpo (o cabo pode encostar em vários lugares).
        Vector2 centro = new Vector2(corpo.center.x, corpo.center.y);
        pega.Sort((p1, p2) => (p1 - centro).sqrMagnitude.CompareTo((p2 - centro).sqrMagnitude));
        return pega[0];
    }
}
#endif
