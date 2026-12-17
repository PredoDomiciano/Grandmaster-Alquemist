#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;
using V = GeradorVilaPrincipal;

// Ponte da fazenda (refeita em 17/12, pedido do Diogo: "mais bonita" e com colisão de
// verdade): ponte chinesa em arco, de pedra e tábuas, com guarda-corpo de laca vermelha e
// quatro postes-lanterna que acendem à noite. O desenho sai de Docs/Ponte/ponte.js
// (node ... --assets) em 3 camadas do mesmo tamanho:
//  - Base (pedra e tábuas): sempre atrás da jogadora;
//  - Corrimão do fundo e Corrimão da frente: ordenados pelo pivô, então ela passa atrás do
//    corrimão da frente e na frente do de trás.
// Antes a ponte era só tilemap pintado, sem nenhum colisor: só a água segurava a jogadora.
// Agora cada corrimão tem um colisor que segue a curva do arco, de uma ponta à outra.
//
// O rio também é endireitado ali (antes chegava por cima e saía por baixo em colunas
// diferentes) e a água continua embaixo do arco (tilemap "Ponte Agua", sem colisão).
//
// Menu: Ferramentas/Fazenda/Refazer Ponte (só a ponte e o rio em volta dela; não refaz a
// fazenda). O "Gerar Fazenda Principal" usa as mesmas funções.
public static class ArtePonte
{
    private const string Pasta = "Assets/Tiles/Art/Ponte";
    private const string Cena = "Assets/Scenes/MainFarm.unity";
    private const string GrupoFazenda = "Fazenda_Gerada";
    public const string Nome = "Ponte";

    // Meio do arco (x) e linhas da estrada (y 11 a 14): bordas da frente e de trás do tabuleiro.
    private const float MeioX = 21f, FrenteY = 11f, TrasY = 15f;

    // Área da ponte, com os postes: nada de mato ou árvore em cima dela.
    public static readonly Rect Area = Rect.MinMaxRect(14.5f, 7.5f, 27.5f, 18.6f);

    [System.Serializable] private class Ponto { public float x = 0f, y = 0f; }
    [System.Serializable]
    private class Medidas
    {
        public float largura = 0f, altura = 0f, centroX = 0f, yTras = 0f, yFrente = 0f, meia = 0f;
        public Ponto[] curva = null, postes = null;
    }

    [MenuItem("Ferramentas/Fazenda/Refazer Ponte")]
    public static void MenuRefazer()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Ponte", "Saia do modo Play antes de refazer a ponte.", "Ok");
            return;
        }
        if (!GeradorInteriores.AbrirCena(Cena)) return;

        Tilemap estrada = V.BuscarTilemap("Road");
        Tilemap agua = V.BuscarTilemap("Water");
        V.rng = new System.Random(1712);
        V.materialSprites = V.BuscarMaterialSprites();
        V.celulasRua = Celulas(estrada);
        V.celulasAgua = Celulas(agua);
        EndireitarRio(V.celulasAgua);
        V.PintarAgua(agua);
        LimparArea();
        Montar(estrada, agua);
        ApagarPecasAntigas();
        GeradorInteriores.SalvarCena();
        Debug.Log("[Ponte] Ponte em arco montada na MainFarm, com colisão nos corrimões.");
    }

    private static HashSet<Vector2Int> Celulas(Tilemap t)
    {
        var celulas = new HashSet<Vector2Int>();
        foreach (Vector3Int c in t.cellBounds.allPositionsWithin)
        {
            if (t.HasTile(c)) celulas.Add(new Vector2Int(c.x, c.y));
        }
        return celulas;
    }

    // Rio centrado no arco (x 19 a 22) logo acima e logo abaixo da ponte, ligando aos poucos
    // com o resto do rio. As linhas 11 a 14 são a estrada (sem água, a ponte passa por cima).
    public static void EndireitarRio(HashSet<Vector2Int> celulas)
    {
        var linhas = new Dictionary<int, (int de, int ate)>
        {
            { 18, (21, 24) }, { 17, (20, 23) }, { 16, (19, 23) }, { 15, (19, 22) },
            { 10, (19, 22) }, { 9, (19, 22) }, { 8, (18, 22) }, { 7, (18, 21) },
        };
        celulas.RemoveWhere(c => linhas.ContainsKey(c.y) && c.x >= 14 && c.x <= 28);
        foreach (var l in linhas)
        {
            for (int x = l.Value.de; x <= l.Value.ate; x++) celulas.Add(new Vector2Int(x, l.Key));
        }
    }

    // Tira plantas e pedras que ficariam dentro da água nova ou na frente da ponte.
    private static void LimparArea()
    {
        GameObject fazenda = GameObject.Find(GrupoFazenda);
        if (fazenda == null) return;
        foreach (Transform grupo in fazenda.transform)
        {
            for (int i = grupo.childCount - 1; i >= 0; i--)
            {
                if (Area.Contains(grupo.GetChild(i).position)) Object.DestroyImmediate(grupo.GetChild(i).gameObject);
            }
        }
    }

    public static void Montar(Tilemap estrada, Tilemap agua)
    {
        foreach (string antigo in new[] { Nome, Nome + " Frente", Nome + " Sombra", Nome + " Agua" })
        {
            GameObject obj;
            while ((obj = GameObject.Find(antigo)) != null) Object.DestroyImmediate(obj);
        }

        Medidas m = JsonUtility.FromJson<Medidas>(File.ReadAllText($"{Pasta}/Ponte_Arco_medidas.json"));
        PintarAguaEmbaixo(estrada);
        // A linha de água encostada atrás da ponte fica só no desenho de baixo (sem colisão):
        // ali o arco sobe por cima dela, e quem segura a jogadora é o corrimão.
        for (int x = 18; x <= 23; x++) agua.SetTile(new Vector3Int(x, 15, 0), null);

        var ponte = new GameObject(Nome).transform;
        ponte.position = new Vector3(MeioX, FrenteY, 0f);
        // Linha do pivô de cada camada, em px da imagem contados de cima.
        Camada(ponte, m, "Base", m.yFrente, 4);
        Camada(ponte, m, "Fundo", m.yTras - 8f, 5);
        Camada(ponte, m, "Frente", m.yFrente, 5);

        // Colisão dos corrimões: faixa que acompanha a curva, incluindo os postes das pontas.
        float ponta = m.postes[1].x + 6f;
        List<Vector2> curva = new List<Vector2> { new Vector2(-ponta, 0f) };
        curva.AddRange(m.curva.Select(p => new Vector2(p.x, p.y)));
        curva.Add(new Vector2(ponta, 0f));
        Colisor(ponte, "Colisao da Frente", FrenteY, curva, _ => -3f, y => y + 5f);
        Colisor(ponte, "Colisao do Fundo", TrasY, curva, y => Mathf.Max(y - 2f, -1f), y => y + 9f);

        // Lanternas acesas à noite.
        foreach (Ponto p in m.postes)
        {
            foreach (float y in new[] { FrenteY, TrasY })
            {
                V.CriarLuz(ponte, new Vector3(MeioX + p.x / 16f, y + p.y / 16f, 0f), 4.5f, new Color(1f, 0.74f, 0.42f), 1f, true);
            }
        }
    }

    private static void Colisor(Transform ponte, string nome, float linhaY, List<Vector2> curva,
        System.Func<float, float> baixo, System.Func<float, float> cima)
    {
        var go = new GameObject(nome);
        go.transform.SetParent(ponte, false);
        go.transform.position = new Vector3(MeioX, linhaY, 0f);
        var pontos = curva.Select(p => new Vector2(p.x, baixo(p.y)) / 16f).ToList();
        pontos.AddRange(Enumerable.Reverse(curva).Select(p => new Vector2(p.x, cima(p.y)) / 16f));
        go.AddComponent<PolygonCollider2D>().SetPath(0, pontos.ToArray());
    }

    private static void Camada(Transform ponte, Medidas m, string camada, float linhaPivo, int ordem)
    {
        string png = $"{Pasta}/Ponte_Arco_{camada}.png";
        AssetDatabase.ImportAsset(png, ImportAssetOptions.ForceUpdate);
        var importador = (TextureImporter)AssetImporter.GetAtPath(png);
        importador.textureType = TextureImporterType.Sprite;
        importador.spriteImportMode = SpriteImportMode.Single;
        importador.spritePixelsPerUnit = 16;
        importador.filterMode = FilterMode.Point;
        importador.textureCompression = TextureImporterCompression.Uncompressed;
        importador.mipmapEnabled = false;
        importador.wrapMode = TextureWrapMode.Clamp;
        var config = new TextureImporterSettings();
        importador.ReadTextureSettings(config);
        config.spriteAlignment = (int)SpriteAlignment.Custom;
        config.spritePivot = new Vector2(m.centroX / m.largura, 1f - linhaPivo / m.altura);
        importador.SetTextureSettings(config);
        importador.SaveAndReimport();

        var go = new GameObject(Nome + " " + camada);
        go.transform.SetParent(ponte, false);
        go.transform.position = new Vector3(MeioX, FrenteY + (m.yFrente - linhaPivo) / 16f, 0f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(png);
        sr.sortingOrder = ordem;
        sr.spriteSortPoint = SpriteSortPoint.Pivot;
        if (V.materialSprites != null) sr.sharedMaterial = V.materialSprites;
    }

    // Água de verdade (animada) embaixo do arco, por cima da estrada e sem colisão.
    private static void PintarAguaEmbaixo(Tilemap estrada)
    {
        Tilemap embaixo = new GameObject(Nome + " Agua", typeof(Tilemap), typeof(TilemapRenderer)).GetComponent<Tilemap>();
        embaixo.transform.SetParent(estrada.transform.parent, false);
        embaixo.transform.position = Vector3.zero;
        var desenho = embaixo.GetComponent<TilemapRenderer>();
        desenho.sortingOrder = 3;
        desenho.sharedMaterial = estrada.GetComponent<TilemapRenderer>().sharedMaterial;

        var celulas = new HashSet<Vector2Int>(V.celulasAgua);
        for (int x = 19; x <= 22; x++) for (int y = 11; y <= 14; y++) celulas.Add(new Vector2Int(x, y));
        Dictionary<int, TileBase> tiles = V.CarregarTilesAgua();
        Dictionary<string, int> mascaras = V.MapaMascaras();
        foreach (Vector2Int c in celulas.Where(c => c.x >= 17 && c.x <= 25 && c.y >= 10 && c.y <= 15))
        {
            string mascara = V.NormalizarMascara(V.MontarMascara(celulas, c));
            int indice = mascaras.TryGetValue(mascara, out int i) ? i : V.indiceMioloRua;
            if (tiles.TryGetValue(indice, out TileBase tile)) embaixo.SetTile(new Vector3Int(c.x, c.y, 0), tile);
        }
    }

    // Peças da ponte antiga (tilemap): ninguém usa mais.
    private static void ApagarPecasAntigas()
    {
        foreach (string p in new[] { "Corrimao_Frente", "Corrimao_Fundo", "Pilar", "Sombra", "Tabuas_A", "Tabuas_B" })
        {
            AssetDatabase.DeleteAsset($"{Pasta}/Ponte_{p}.asset");
            AssetDatabase.DeleteAsset($"{Pasta}/Ponte_{p}.png");
        }
    }
}
#endif
