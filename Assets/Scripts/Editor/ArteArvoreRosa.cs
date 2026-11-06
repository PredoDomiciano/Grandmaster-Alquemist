#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using static ArteNaturezaChinesa;

// Árvores rosa animadas. Em vez de empurrar a copa inteira, cada tufo de
// flores é redesenhado em cada quadro com o seu próprio balanço (os de cima
// mexem mais, cada um numa fase), as flores penduradas oscilam com atraso e
// alguns pontos da copa cintilam. O tronco e os galhos ficam parados.
// São 8 quadros em laço; quem toca é o BalancoRosa, e o PetalasCaindo solta as
// pétalas. Serve à Cerejeira (grande), à Cerejeira Média e à Ameixeira da vila.
public static class ArteArvoreRosa
{
    private const int Quadros = 8;
    private const string Pasta = "Rosa";

    public const string CerejeiraGrande = PastaPrefab + "/Cerejeira_Grande.prefab";
    public const string CerejeiraMedia = PastaPrefab + "/Cerejeira_Media.prefab";

    private class Modelo
    {
        public string Nome;
        public int L, A, Seed;
        public System.Action<Tela> Tronco;
        public int[,] Tras, Frente;     // tufos: x, y, raio
        public int Pingentes;
    }

    private static readonly Modelo Grande = new Modelo
    {
        Nome = "Cerejeira_Grande", L = 112, A = 116, Seed = 21, Pingentes = 22,
        Tronco = t =>
        {
            SombraChao(t, 56, 3, 34, 5);
            Tronco3D(t, 56, 44, 6.5f, 3.5f, 2f);
            Galho(t, 55, 40, 30, 66, 5);
            Galho(t, 56, 40, 84, 64, 5);
            Galho(t, 30, 66, 16, 82, 3);
            Galho(t, 30, 66, 42, 92, 3);
            Galho(t, 84, 64, 96, 80, 3);
            Galho(t, 84, 64, 70, 94, 3);
            Galho(t, 56, 40, 57, 84, 4);
        },
        Tras = new[,] { { 28, 96, 13 }, { 56, 102, 13 }, { 84, 96, 13 }, { 42, 104, 10 }, { 70, 104, 10 } },
        Frente = new[,]
        {
            { 14, 82, 12 }, { 98, 80, 12 }, { 32, 74, 13 }, { 80, 72, 13 }, { 56, 78, 15 },
            { 22, 92, 10 }, { 90, 91, 10 }, { 42, 92, 11 }, { 70, 92, 11 }, { 56, 98, 10 },
        },
    };

    private static readonly Modelo Media = new Modelo
    {
        Nome = "Cerejeira_Media", L = 64, A = 76, Seed = 7, Pingentes = 12,
        Tronco = t =>
        {
            SombraChao(t, 32, 2, 18, 3);
            Tronco3D(t, 32, 28, 4f, 2.5f, 1.5f);
            Galho(t, 31, 26, 18, 46, 4);
            Galho(t, 31, 26, 45, 44, 4);
            Galho(t, 18, 46, 10, 58, 3);
            Galho(t, 18, 46, 26, 62, 3);
            Galho(t, 45, 44, 53, 58, 3);
            Galho(t, 45, 44, 38, 64, 3);
            Galho(t, 31, 26, 32, 54, 3);
        },
        Tras = new[,] { { 22, 62, 9 }, { 40, 64, 9 }, { 32, 66, 8 } },
        Frente = new[,] { { 11, 56, 9 }, { 52, 56, 9 }, { 21, 48, 9 }, { 44, 47, 9 }, { 32, 54, 10 }, { 26, 60, 7 }, { 39, 59, 7 } },
    };

    public static void CriarTudo()
    {
        if (!AssetDatabase.IsValidFolder($"{PastaArte}/{Pasta}")) AssetDatabase.CreateFolder(PastaArte, Pasta);

        Sprite[] grande = DesenharQuadros(Grande);
        Sprite[] media = DesenharQuadros(Media);
        Prefab(CerejeiraGrande, grande, 1.1f, 0.34f);
        Prefab(CerejeiraMedia, media, 0.8f, 0.42f);
        AtualizarAmeixeira(media);

        // Pétalas caídas: desenhos soltos para espalhar no chão.
        for (int i = 0; i < 3; i++) Salvar($"{Pasta}/Petalas_Chao_{i}", PetalasNoChao(i));

        AssetDatabase.SaveAssets();
    }

    public static string PetalasChao(int i) => $"{PastaArte}/{Pasta}/Petalas_Chao_{i}.png";

    private static Sprite[] DesenharQuadros(Modelo m)
    {
        var quadros = new Sprite[Quadros];
        for (int f = 0; f < Quadros; f++)
        {
            string png = Salvar($"{Pasta}/{m.Nome}_{f}", Desenhar(m, f));
            quadros[f] = AssetDatabase.LoadAssetAtPath<Sprite>(png);
        }
        return quadros;
    }

    private static Tela Desenhar(Modelo m, int quadro)
    {
        var t = new Tela(m.L, m.A);
        float fase = quadro * Mathf.PI * 2f / Quadros;
        float baseCopa = m.A * 0.42f;

        m.Tronco(t);

        // Deslocamento de um tufo: mais forte no alto, cada um na sua fase. O
        // sorteio de textura é fixo por tufo, para o desenho dele não "ferver".
        void Tufo(int cx, int cy, int r, int indice, int desloc)
        {
            float altura = Mathf.Clamp01((cy - baseCopa) / (m.A - baseCopa));
            float amplitude = 0.7f + altura * 1.5f;
            float ph = fase + indice * 0.85f;
            int dx = Mathf.RoundToInt(Mathf.Sin(ph) * amplitude);
            int dy = Mathf.RoundToInt(Mathf.Sin(ph * 2f + 1f) * amplitude * 0.35f);
            Bolha(t, cx + dx, cy + dy, r, r - 2, Flor, new System.Random(m.Seed * 100 + indice), desloc);
        }

        int n = 0;
        for (int i = 0; i < m.Tras.GetLength(0); i++) Tufo(m.Tras[i, 0], m.Tras[i, 1], m.Tras[i, 2], n++, -1);
        for (int i = 0; i < m.Frente.GetLength(0); i++) Tufo(m.Frente[i, 0], m.Frente[i, 1], m.Frente[i, 2], n++, 0);

        ContornarCor(t);

        // Depois do contorno, sem contorno próprio: flores penduradas e brilho.
        var rnd = new System.Random(m.Seed);
        var copa = new List<Vector2Int>();
        for (int x = 0; x < m.L; x++)
            for (int y = (int)baseCopa; y < m.A; y++)
                if (t.Pegar(x, y).a > 128 && t.Pegar(x, y - 1).a < 128) copa.Add(new Vector2Int(x, y));

        for (int i = 0; i < m.Pingentes && copa.Count > 0; i++)
        {
            Vector2Int ponta = copa[rnd.Next(copa.Count)];
            int comprimento = rnd.Next(3, 8);
            float ph = fase + rnd.Next(100) * 0.06f - 0.6f;   // atrasado em relação à copa
            for (int j = 0; j < comprimento; j++)
            {
                int x = ponta.x + Mathf.RoundToInt(Mathf.Sin(ph) * 2f * j / comprimento);
                t.P(x, ponta.y - j, Flor[j % 3 == 2 ? 4 : 3]);
            }
        }

        for (int i = 0; i < m.Frente.GetLength(0) * 6; i++)
        {
            int x = rnd.Next(4, m.L - 4), y = rnd.Next((int)baseCopa, m.A - 2);
            if (t.Pegar(x, y).a > 128 && Mathf.Sin(fase + i * 1.7f) > 0.55f) t.P(x, y, Flor[4]);
        }
        return t;
    }

    private static Tela PetalasNoChao(int variacao)
    {
        var t = new Tela(56, 28);
        var rnd = new System.Random(50 + variacao);
        for (int i = 0; i < 38; i++)
        {
            float a = (float)rnd.NextDouble() * 6.28f, r = (float)rnd.NextDouble();
            int x = 28 + (int)(Mathf.Cos(a) * r * 26f), y = 14 + (int)(Mathf.Sin(a) * r * 12f);
            Color32 c = Flor[rnd.Next(2, 5)];
            t.P(x, y, c);
            if (rnd.NextDouble() < 0.6) t.P(x + 1, y, Flor[rnd.Next(2, 4)]);
        }
        return t;
    }

    // Árvore que não se corta (o jardim da escola fica sempre bonito): só o
    // desenho, a colisão no tronco, o balanço e as pétalas.
    private static void Prefab(string destino, Sprite[] quadros, float larguraTronco, float velocidade)
    {
        var go = new GameObject(Path.GetFileNameWithoutExtension(destino));
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = quadros[0];
        sr.sortingOrder = 5;
        GameObject ameixeira = AssetDatabase.LoadAssetAtPath<GameObject>(Ameixeira);
        SpriteRenderer modelo = ameixeira != null ? ameixeira.GetComponentInChildren<SpriteRenderer>() : null;
        if (modelo != null) sr.sharedMaterial = modelo.sharedMaterial;

        var caixa = go.AddComponent<BoxCollider2D>();
        caixa.size = new Vector2(larguraTronco, 0.5f);
        caixa.offset = new Vector2(0f, 0.25f);

        var balanco = go.AddComponent<BalancoRosa>();
        balanco.quadros = quadros;
        balanco.velocidade = velocidade;
        go.AddComponent<PetalasCaindo>();

        PrefabUtility.SaveAsPrefabAsset(go, destino);
        Object.DestroyImmediate(go);
    }

    // A ameixeira da vila e da fazenda ganha a mesma animação (continua
    // podendo ser cortada: só troca o que faz ela balançar).
    private static void AtualizarAmeixeira(Sprite[] quadros)
    {
        GameObject raiz = PrefabUtility.LoadPrefabContents(Ameixeira);
        SpriteRenderer sr = raiz.GetComponentInChildren<SpriteRenderer>();
        AnimacaoSprite antiga = sr.GetComponent<AnimacaoSprite>();
        if (antiga != null) Object.DestroyImmediate(antiga);

        BalancoRosa balanco = sr.GetComponent<BalancoRosa>();
        if (balanco == null) balanco = sr.gameObject.AddComponent<BalancoRosa>();
        balanco.quadros = quadros;
        if (sr.GetComponent<PetalasCaindo>() == null) sr.gameObject.AddComponent<PetalasCaindo>();

        PrefabUtility.SaveAsPrefabAsset(raiz, Ameixeira);
        PrefabUtility.UnloadPrefabContents(raiz);
    }
}
#endif
