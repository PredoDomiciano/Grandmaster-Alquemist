#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

// Salva as peças da caverna (ArteCaverna: topo, paredão 3/4 e chão) em
// Resources/TilesCaverna.asset — atlas, sprites e tiles num arquivo só — e
// repinta a cena Mines com elas, salvando a cena. Assim o Scene view do editor
// mostra o mesmo que o jogo. A masmorra usa o mesmo asset em tempo de jogo.
// Menu: Ferramentas/Pedreira/Gerar Pecas da Caverna e Repintar.
public static class GerarPecasCaverna
{
    private const string Caminho = "Assets/Resources/TilesCaverna.asset";
    private const string CenaPedreira = "Assets/Scenes/Mines.unity";
    private const int T = 16;

    [MenuItem("Ferramentas/Pedreira/Gerar Pecas da Caverna e Repintar")]
    public static void Gerar()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Caverna", "Saia do modo Play antes.", "Ok");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        // Todas as peças, na ordem dos arrays do ArteCaverna.
        var pecas = new List<(Color32[] px, bool solido)>();
        for (int v = 0; v < ArteCaverna.VarTopo; v++)
            for (int m = 0; m < 8; m++) pecas.Add((ArteCaverna.Topo(v, m), true));
        for (int v = 0; v < ArteCaverna.VarFace; v++)
            for (int m = 0; m < 8; m++) pecas.Add((ArteCaverna.Face(v, m, false), true));
        for (int v = 0; v < ArteCaverna.VarFace; v++)
            for (int m = 0; m < 4; m++) pecas.Add((ArteCaverna.Face(v, m, true), true));
        for (int v = 0; v < ArteCaverna.VarChao; v++)
            for (int m = 0; m < 8; m++) pecas.Add((ArteCaverna.ChaoTile(v, m), false));

        // Atlas quadrado com 1 px de folga entre peças (sem vazamento de cor).
        int porLinha = Mathf.CeilToInt(Mathf.Sqrt(pecas.Count));
        int passo = T + 2;
        int lado = porLinha * passo;
        var atlas = new Texture2D(lado, lado, TextureFormat.RGBA32, false)
        {
            name = "Atlas Caverna", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp,
        };
        var vazio = new Color32[lado * lado];
        atlas.SetPixels32(vazio);
        for (int i = 0; i < pecas.Count; i++)
        {
            int ox = (i % porLinha) * passo + 1, oy = (i / porLinha) * passo + 1;
            Color32[] px = pecas[i].px;
            for (int x = -1; x <= T; x++)
                for (int y = -1; y <= T; y++)
                {
                    // A borda de folga repete a beirada da peça.
                    int sx = Mathf.Clamp(x, 0, T - 1), sy = Mathf.Clamp(y, 0, T - 1);
                    atlas.SetPixel(ox + x, oy + y, px[sy * T + sx]);
                }
        }
        atlas.Apply();

        AssetDatabase.DeleteAsset(Caminho);
        var conjunto = ScriptableObject.CreateInstance<TilesCaverna>();
        AssetDatabase.CreateAsset(conjunto, Caminho);
        AssetDatabase.AddObjectToAsset(atlas, conjunto);

        var tiles = new Tile[pecas.Count];
        for (int i = 0; i < pecas.Count; i++)
        {
            int ox = (i % porLinha) * passo + 1, oy = (i / porLinha) * passo + 1;
            Sprite sprite = Sprite.Create(atlas, new Rect(ox, oy, T, T), new Vector2(0.5f, 0.5f), T, 0, SpriteMeshType.FullRect);
            sprite.name = $"Caverna_{i:00}";
            AssetDatabase.AddObjectToAsset(sprite, conjunto);
            Tile tile = ScriptableObject.CreateInstance<Tile>();
            tile.name = $"Tile_Caverna_{i:00}";
            tile.sprite = sprite;
            tile.colliderType = pecas[i].solido ? Tile.ColliderType.Grid : Tile.ColliderType.None;
            AssetDatabase.AddObjectToAsset(tile, conjunto);
            tiles[i] = tile;
        }

        int a = ArteCaverna.NTopos, b = a + ArteCaverna.NFacesBaixo, c = b + ArteCaverna.NFacesAlto;
        conjunto.topos = tiles[..a];
        conjunto.facesBaixo = tiles[a..b];
        conjunto.facesAlto = tiles[b..c];
        conjunto.chaos = tiles[c..];
        EditorUtility.SetDirty(conjunto);
        AssetDatabase.SaveAssets();
        ArteCaverna.Recarregar();

        // Repinta a pedreira e salva a cena.
        var cena = EditorSceneManager.OpenScene(CenaPedreira, OpenSceneMode.Single);
        if (!ArteCaverna.RepintarPedreira(cena))
        {
            Debug.LogWarning("[Caverna] Não achei o Grid Pedreira na cena Mines.");
            return;
        }
        EditorSceneManager.MarkSceneDirty(cena);
        EditorSceneManager.SaveScene(cena);
        Debug.Log($"[Caverna] {pecas.Count} peças salvas em {Caminho} e a pedreira foi repintada.");
    }
}
#endif
