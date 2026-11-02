#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

// A terra arada (enxada) usava as peças da rua. Agora tem textura própria
// (Terra_Arada.png, com sulcos), e o FarmManager do prefab FarmSystem passa a
// usar essas peças, trocando cada "Tileset_Road_N" pela "Terra_Arada_N".
public static class ConfigurarTerraArada
{
    private const string Textura = "Assets/Tiles/Art/Ground Tileset/Terra_Arada.png";
    private const string PastaTiles = "Assets/Tiles/Art/Ground Tileset/Arada";
    private const string PrefabFazenda = "Assets/Prefab/FarmSystem.prefab";

    [MenuItem("Ferramentas/Fazenda/Usar Terra Arada Nova")]
    public static void Aplicar()
    {
        if (!AssetDatabase.IsValidFolder(PastaTiles))
        {
            AssetDatabase.CreateFolder("Assets/Tiles/Art/Ground Tileset", "Arada");
        }

        GameObject conteudo = PrefabUtility.LoadPrefabContents(PrefabFazenda);
        FarmManager fazenda = conteudo.GetComponentInChildren<FarmManager>(true);
        if (fazenda == null)
        {
            PrefabUtility.UnloadPrefabContents(conteudo);
            Debug.LogError("[Terra Arada] FarmManager não encontrado no FarmSystem.");
            return;
        }

        var so = new SerializedObject(fazenda);
        SerializedProperty lista = so.FindProperty("dryDirtTiles");
        int trocadas = 0;
        for (int i = 0; i < lista.arraySize; i++)
        {
            var antigo = lista.GetArrayElementAtIndex(i).objectReferenceValue as Tile;
            if (antigo == null || antigo.sprite == null)
            {
                continue;
            }
            string sufixo = antigo.sprite.name.Substring(antigo.sprite.name.LastIndexOf('_') + 1);
            Tile novo = TileDaArada("Terra_Arada_" + sufixo);
            if (novo != null)
            {
                lista.GetArrayElementAtIndex(i).objectReferenceValue = novo;
                trocadas++;
            }
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.SaveAsPrefabAsset(conteudo, PrefabFazenda);
        PrefabUtility.UnloadPrefabContents(conteudo);
        AssetDatabase.SaveAssets();
        Debug.Log($"[Terra Arada] {trocadas} peças de terra seca trocadas pela terra arada nova.");
    }

    private static Tile TileDaArada(string nomeSprite)
    {
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(Textura))
        {
            if (o is Sprite sprite && sprite.name == nomeSprite)
            {
                string caminho = $"{PastaTiles}/{sprite.name}.asset";
                Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(caminho);
                if (tile == null)
                {
                    tile = ScriptableObject.CreateInstance<Tile>();
                    tile.sprite = sprite;
                    AssetDatabase.CreateAsset(tile, caminho);
                }
                return tile;
            }
        }
        Debug.LogWarning("[Terra Arada] Sprite não encontrado: " + nomeSprite);
        return null;
    }
}
#endif
