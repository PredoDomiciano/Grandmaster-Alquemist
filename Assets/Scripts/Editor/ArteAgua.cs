#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;
using G = GeradorVilaPrincipal;

// Água da vila e da fazenda em 8 quadros. Aproveita da folha antiga só o
// recorte de cada peça (margem e contorno) e pinta a água por cima: ondulação
// suave que emenda de um tile no outro, marolas soltas, água mais clara no raso,
// espuma indo e vindo na margem e brilhos soltos nas peças de água aberta.
// As cenas usam os tiles Animados/Agua_N; trocando os quadros deles a água muda
// sem repintar o mapa. A colisão continua vindo do recorte, que é o mesmo.
public static class ArteAgua
{
    private const int T = 16;
    private const int Quadros = 8;
    private const int Pecas = 51;
    private const float Velocidade = 4f;
    private const string Folha = G.pastaAguaAnimada + "/Agua_Quadros.png";

    private static readonly Color32[] Tons =
    {
        new Color32(44, 108, 158, 255), new Color32(56, 128, 176, 255), new Color32(70, 148, 192, 255),
        new Color32(102, 178, 210, 255), new Color32(172, 224, 236, 255),
    };
    private static readonly Color32 Espuma = new Color32(232, 246, 248, 255);
    private static readonly Color32 Brilho = new Color32(255, 255, 255, 255);

    public static void Desenhar()
    {
        var origem = new Texture2D(2, 2);
        origem.LoadImage(File.ReadAllBytes(G.texturaAgua));
        Color32[] px = origem.GetPixels32();
        int largura = origem.width, altura = origem.height;
        Object.DestroyImmediate(origem);

        int larguraFolha = T * Quadros, alturaFolha = T * Pecas;
        var folha = new Color32[larguraFolha * alturaFolha];
        var fatias = new List<SpriteMetaData>();

        for (int indice = 0; indice < Pecas; indice++)
        {
            Color32[] peca = LerPeca(px, largura, altura, indice);
            if (Vazia(peca)) continue;

            int[] distancia = DistanciaDaMargem(peca);
            int y0 = (Pecas - 1 - indice) * T;
            for (int f = 0; f < Quadros; f++)
            {
                Color32[] quadro = Pintar(peca, distancia, indice, f);
                for (int y = 0; y < T; y++)
                {
                    for (int x = 0; x < T; x++)
                    {
                        folha[(y0 + y) * larguraFolha + f * T + x] = quadro[y * T + x];
                    }
                }
                fatias.Add(new SpriteMetaData
                {
                    name = Nome(indice, f),
                    rect = new Rect(f * T, y0, T, T),
                    alignment = (int)SpriteAlignment.Center,
                    pivot = new Vector2(0.5f, 0.5f),
                });
            }
        }

        var tex = new Texture2D(larguraFolha, alturaFolha, TextureFormat.RGBA32, false);
        tex.SetPixels32(folha);
        tex.Apply();
        File.WriteAllBytes(Folha, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(Folha);
        var importador = (TextureImporter)AssetImporter.GetAtPath(Folha);
        importador.textureType = TextureImporterType.Sprite;
        importador.spriteImportMode = SpriteImportMode.Multiple;
        importador.spritePixelsPerUnit = T;
        importador.filterMode = FilterMode.Point;
        importador.textureCompression = TextureImporterCompression.Uncompressed;
        importador.mipmapEnabled = false;
#pragma warning disable 0618
        importador.spritesheet = fatias.ToArray();
#pragma warning restore 0618
        // Os tiles de água têm colisão "Sprite": ela vem da forma gerada pelo recorte de cada peça.
        // Sem gerar essa forma, nenhum tile tinha colisão e dava para andar sobre o rio.
        var cfg = new TextureImporterSettings();
        importador.ReadTextureSettings(cfg);
        cfg.spriteGenerateFallbackPhysicsShape = true;
        importador.SetTextureSettings(cfg);
        importador.SaveAndReimport();

        AplicarNosTiles();
    }

    // O gerador da vila recria os tiles com a folha antiga: isto põe os novos
    // quadros de volta (e os desenha, se ainda não existirem).
    public static void AplicarNosTiles()
    {
        if (!File.Exists(Folha))
        {
            Desenhar();
            return;
        }

        var sprites = new Dictionary<string, Sprite>();
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(Folha))
        {
            if (o is Sprite s) sprites[s.name] = s;
        }

        for (int indice = 0; indice < Pecas; indice++)
        {
            AnimatedTile tile = AssetDatabase.LoadAssetAtPath<AnimatedTile>($"{G.pastaAguaAnimada}/Agua_{indice}.asset");
            if (tile == null || !sprites.ContainsKey(Nome(indice, 0))) continue;

            var quadros = new Sprite[Quadros];
            for (int f = 0; f < Quadros; f++) quadros[f] = sprites[Nome(indice, f)];
            tile.m_AnimatedSprites = quadros;
            tile.m_MinSpeed = Velocidade;
            tile.m_MaxSpeed = Velocidade;
            EditorUtility.SetDirty(tile);
        }
        AssetDatabase.SaveAssets();
    }

    private static string Nome(int indice, int quadro) => $"Agua_Quadro_{indice}_{quadro}";

    // Mesmo molde do gerador: 6 colunas por quadro, linhas contadas de cima.
    private static Color32[] LerPeca(Color32[] px, int largura, int altura, int indice)
    {
        int x0 = indice % 6 * T, y0 = altura - (indice / 6 + 1) * T;
        var peca = new Color32[T * T];
        for (int y = 0; y < T; y++)
        {
            for (int x = 0; x < T; x++)
            {
                peca[y * T + x] = px[(y0 + y) * largura + x0 + x];
            }
        }
        return peca;
    }

    private static bool Vazia(Color32[] peca)
    {
        foreach (Color32 c in peca)
        {
            if (c.a > 0) return false;
        }
        return true;
    }

    private static bool EhAgua(Color32 c) => c.a > 0 && c.b > c.r + 25;

    // Quantos pixels cada ponto de água está da margem (até 4; mais longe = 9).
    private static int[] DistanciaDaMargem(Color32[] peca)
    {
        var distancia = new int[T * T];
        for (int y = 0; y < T; y++)
        {
            for (int x = 0; x < T; x++)
            {
                distancia[y * T + x] = 9;
                for (int d = 1; d <= 4 && distancia[y * T + x] == 9; d++)
                {
                    for (int dx = -d; dx <= d; dx++)
                    {
                        for (int dy = -d; dy <= d; dy++)
                        {
                            int nx = x + dx, ny = y + dy;
                            if (nx < 0 || ny < 0 || nx >= T || ny >= T) continue;
                            if (!EhAgua(peca[ny * T + nx])) distancia[y * T + x] = d;
                        }
                    }
                }
            }
        }
        return distancia;
    }

    private static Color32[] Pintar(Color32[] peca, int[] distancia, int indice, int quadro)
    {
        const float Volta = Mathf.PI * 2f;
        float tempo = quadro / (float)Quadros;
        var saida = (Color32[])peca.Clone();

        for (int y = 0; y < T; y++)
        {
            for (int x = 0; x < T; x++)
            {
                int i = y * T + x;
                if (!EhAgua(peca[i])) continue;

                // Ondulação larga e fraca. Frequência inteira por tile: emenda no
                // tile vizinho e fecha o laço dos 8 quadros.
                float u = x / (float)T, v = y / (float)T;
                float faixa = Mathf.Sin(Volta * (v + 0.1f * Mathf.Sin(Volta * u) - tempo));
                int tom = faixa > 0.5f ? 2 : 1;
                int d = distancia[i];
                if (d <= 3) tom = 2;                          // raso: mais claro

                Color32 cor = Tons[tom];
                float vaiVem = Mathf.Sin(Volta * (tempo + u + v));
                if ((d == 1 && vaiVem > -0.2f) || (d == 2 && vaiVem > 0.7f)) cor = Espuma;
                saida[i] = cor;
            }
        }

        Marolas(saida, peca, distancia, indice, tempo);
        if (indice >= G.variacoesAgua[0]) Brilhos(saida, indice, quadro);
        return saida;
    }

    // Tracinhos de marola que vão e vêm, esticando e encolhendo. As variações de
    // água aberta têm cada uma os seus, o que quebra a repetição dos tiles.
    private static void Marolas(Color32[] saida, Color32[] peca, int[] distancia, int indice, float tempo)
    {
        const float Volta = Mathf.PI * 2f;
        var rnd = new System.Random(Mathf.Max(indice, G.variacoesAgua[0]) * 17);
        for (int n = 0; n < 4; n++)
        {
            int x0 = rnd.Next(T), y = rnd.Next(T);
            float fase = (float)rnd.NextDouble();
            float onda = Mathf.Sin(Volta * (tempo + fase));
            int inicio = x0 + Mathf.RoundToInt(onda * 2f);
            int comprimento = 3 + Mathf.RoundToInt((Mathf.Cos(Volta * (tempo + fase)) + 1f) * 1.5f);

            for (int k = 0; k < comprimento; k++)
            {
                int x = (inicio + k + T) % T;
                int i = y * T + x;
                if (!EhAgua(peca[i]) || distancia[i] <= 2) continue;
                saida[i] = Tons[k > 0 && k < comprimento - 1 ? 4 : 3];
            }
        }
    }


    // Cada variação de água aberta cintila em pontos e quadros diferentes.
    private static void Brilhos(Color32[] saida, int indice, int quadro)
    {
        var rnd = new System.Random(indice * 31);
        for (int n = 0; n < 3; n++)
        {
            int x = rnd.Next(3, T - 3), y = rnd.Next(3, T - 3), inicio = rnd.Next(Quadros);
            int idade = (quadro - inicio + Quadros) % Quadros;
            if (idade == 0 || idade == 2)
            {
                saida[y * T + x] = Tons[4];
            }
            else if (idade == 1)
            {
                saida[y * T + x] = Brilho;
                saida[y * T + x - 1] = Tons[4]; saida[y * T + x + 1] = Tons[4];
                saida[(y - 1) * T + x] = Tons[4]; saida[(y + 1) * T + x] = Tons[4];
            }
        }
    }
}
#endif
