#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

// Os dojos das 3 escolas e os interiores do Punho e dos Cinco Elementos.
//
// A arte vem pronta dos geradores em node (rodar na raiz do projeto):
//   node Docs/Escolas/gerador/dojos.js --assets            → Dojo_Espada|Corpo|Elementos.png + Dojos_medidas.json
//   node Docs/Escolas/gerador/interiores_dojos.js --assets → móveis, Pisos/ e Interiores_dojos.json
// Este script só lê esses arquivos: monta o prefab de cada dojo (colisor nas
// paredes, porta pela medida em px), os tiles de piso e parede e a mobília de
// cada sala (posição, ordem, colisor e luz de cada peça vêm do json, que é o mesmo
// que desenha as prévias Prints/previa_interior_*.png).
public static class ArteDojos
{
    public const string PastaArte = "Assets/Tiles/Art/Dojos";
    public const string PastaPrefab = "Assets/Prefab/Dojos";
    public const string Espada = PastaPrefab + "/Dojo_Espada.prefab";
    public const string Corpo = PastaPrefab + "/Dojo_Corpo.prefab";
    public const string Elementos = PastaPrefab + "/Dojo_Elementos.prefab";

    // ------------------------------------------------------------------
    // Medidas (px, y de cima para baixo, como no gerador)
    // ------------------------------------------------------------------

    [Serializable]
    private class Medida
    {
        public string nome;
        public int L, A, x0, x1, D, yW0, yW1, meio;
    }

    [Serializable]
    private class Medidas
    {
        public Medida[] dojos;
    }

    private static Medida Ler(string nome)
    {
        string json = File.ReadAllText(PastaArte + "/Dojos_medidas.json");
        foreach (Medida m in JsonUtility.FromJson<Medidas>(json).dojos)
        {
            if (m.nome == nome) return m;
        }
        throw new Exception($"[Dojos] Sem medidas do dojo {nome} em {PastaArte}/Dojos_medidas.json");
    }

    private static string NomeDoPrefab(string prefab) => Path.GetFileNameWithoutExtension(prefab).Replace("Dojo_", "");

    // Onde fica o meio da porta, como fração da largura do desenho (0 = esquerda).
    public static float FracaoPorta(string prefab)
    {
        Medida m = Ler(NomeDoPrefab(prefab));
        return (m.meio + 0.5f) / m.L;
    }

    // Altura da soleira da porta (pé da parede da frente) acima da base do desenho, em unidades.
    public static float AlturaPorta(string prefab)
    {
        Medida m = Ler(NomeDoPrefab(prefab));
        return (m.A - 1 - m.yW1) / 16f;
    }

    // Gatilho da porta (lado de fora) e onde a jogadora aparece ao sair, para um
    // dojo posto com o meio da base em "pe" (G.ColocarPrefab).
    public static Vector2 PortaFora(string prefab, Vector2 pe)
    {
        Medida m = Ler(NomeDoPrefab(prefab));
        float x = pe.x - m.L / 32f + (m.meio + 0.5f) / 16f;
        return new Vector2(x, pe.y + AlturaPorta(prefab) - 0.3f);
    }

    public static Vector2 ChegadaFora(string prefab, Vector2 pe) => PortaFora(prefab, pe) + new Vector2(0f, -1.6f);

    // ------------------------------------------------------------------
    // Prefabs
    // ------------------------------------------------------------------

    [MenuItem("Ferramentas/Vila/Dojos/Criar Prefabs dos Dojos")]
    public static void CriarPrefabs()
    {
        Directory.CreateDirectory(PastaPrefab);
        foreach (string nome in new[] { "Espada", "Corpo", "Elementos" })
        {
            string png = $"{PastaArte}/Dojo_{nome}.png";
            if (!File.Exists(png))
            {
                Debug.LogError($"[Dojos] Falta {png}. Rode na raiz do projeto: node Docs/Escolas/gerador/dojos.js --assets");
                continue;
            }
            AssetDatabase.ImportAsset(png, ImportAssetOptions.ForceUpdate);
            Medida m = Ler(nome);

            // Colisor só nas paredes (frente + lateral): o terraço, o alicerce e os
            // degraus na frente ficam livres para andar até a porta.
            float meio = m.L / 2f;
            float esquerda = (m.x0 - 3 - meio) / 16f;
            float direita = (m.x1 + m.D + 2 - meio) / 16f;
            float baixo = (m.A - 1 - m.yW1 + 3) / 16f;
            float cima = (m.A - 1 - m.yW0 + m.D / 2) / 16f;

            var go = new GameObject("Dojo_" + nome);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(png);
            sr.sortingOrder = 5;
            sr.sharedMaterial = GeradorVilaPrincipal.BuscarMaterialSprites();
            var caixa = go.AddComponent<BoxCollider2D>();
            caixa.size = new Vector2(direita - esquerda, cima - baixo);
            caixa.offset = new Vector2((esquerda + direita) / 2f, (baixo + cima) / 2f);
            PrefabUtility.SaveAsPrefabAsset(go, $"{PastaPrefab}/Dojo_{nome}.prefab");
            UnityEngine.Object.DestroyImmediate(go);
        }
        GeradorVilaPrincipal.cacheTamanhos.Clear();
        AssetDatabase.SaveAssets();
    }

    // ------------------------------------------------------------------
    // Interiores
    // ------------------------------------------------------------------

    [Serializable]
    private class Luz
    {
        public float[] cor;
        public float raio, forca, tremor, dy;
    }

    [Serializable]
    private class Item
    {
        public string arq;
        public float x, y;
        public int ordem;
        public bool colisor;
        public Luz luz;
    }

    [Serializable]
    private class Sala
    {
        public string nome;
        public int largura, altura;
        public float[] mestre;
        public string piso;
        public string[] parede;
        public float[] luzAmbiente;
        public Item[] itens;
    }

    [Serializable]
    private class Salas
    {
        public Sala[] salas;
    }

    private static Sala LerSala(string nome)
    {
        string caminho = PastaArte + "/Interiores_dojos.json";
        if (!File.Exists(caminho))
        {
            throw new Exception($"[Dojos] Falta {caminho}. Rode na raiz: node Docs/Escolas/gerador/interiores_dojos.js --assets");
        }
        foreach (Sala s in JsonUtility.FromJson<Salas>(File.ReadAllText(caminho)).salas)
        {
            if (s.nome == nome) return s;
        }
        throw new Exception($"[Dojos] Sala {nome} não está em {caminho}");
    }

    // Configuração do interior de um dojo ("Punho" ou "Elementos") na origem dada.
    public static GeradorInteriores.ConfigInterior Interior(string sala, Vector2Int origem, Vector2 portaFora, Vector2 chegadaFora)
    {
        Sala s = LerSala(sala);
        Color? luz = s.luzAmbiente != null && s.luzAmbiente.Length == 3
            ? new Color(s.luzAmbiente[0], s.luzAmbiente[1], s.luzAmbiente[2])
            : (Color?)null;
        return new GeradorInteriores.ConfigInterior
        {
            Nome = "Interior_Dojo_" + sala,
            Origem = origem,
            Largura = s.largura,
            Altura = s.altura,
            PortaExterna = portaFora,
            ChegadaExterna = chegadaFora,
            Piso = Tile(s.piso),
            Parede = new[] { Tile(s.parede[0]), Tile(s.parede[1]), Tile(s.parede[2]) },
            LuzAmbiente = luz,
            Mobiliar = i => Mobiliar(i, s),
        };
    }

    private static void Mobiliar(GeradorInteriores.Interior interior, Sala s)
    {
        foreach (Item item in s.itens)
        {
            if (item.arq.StartsWith(PastaArte)) AssetDatabase.ImportAsset(item.arq, ImportAssetOptions.ForceUpdate);
            GameObject go = interior.Sprite(item.arq, new Vector2(item.x, item.y), item.ordem, item.colisor);
            if (go == null || item.luz == null || item.luz.raio <= 0f) continue;
            float[] c = item.luz.cor;
            interior.Luz(go.transform, new Vector3(0f, item.luz.dy, 0f), new Color(c[0], c[1], c[2]), item.luz.raio, item.luz.forca, item.luz.tremor);
        }
    }

    // Tile de piso/parede feito do PNG em Dojos/Pisos (o asset fica ao lado do PNG).
    private static TileBase Tile(string nome)
    {
        string png = $"{PastaArte}/Pisos/{nome}.png";
        AssetDatabase.ImportAsset(png, ImportAssetOptions.ForceUpdate);
        string caminho = $"{PastaArte}/Pisos/{nome}.asset";
        Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(caminho);
        if (tile == null)
        {
            tile = ScriptableObject.CreateInstance<Tile>();
            AssetDatabase.CreateAsset(tile, caminho);
        }
        tile.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(png);
        tile.colliderType = UnityEngine.Tilemaps.Tile.ColliderType.Grid;
        EditorUtility.SetDirty(tile);
        AssetDatabase.SaveAssets();
        return tile;
    }

    // Caminho de uma peça avulsa (para enfeitar o lado de fora dos dojos).
    public static string Peca(string nome) => $"{PastaArte}/{nome}.png";

    public static void ImportarPeca(string nome) => AssetDatabase.ImportAsset(Peca(nome), ImportAssetOptions.ForceUpdate);
}
#endif
