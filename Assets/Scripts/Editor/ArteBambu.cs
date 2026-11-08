#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using static ArteNaturezaChinesa;

// Item Bambu: ícone, asset, drop no chão e ligação com o prefab do bambuzal,
// que antes soltava madeira.
public static class ArteBambu
{
    private const string CaminhoItem = "Assets/Items/Bambu.asset";
    private const string CaminhoDrop = "Assets/Sprites/Drops/Prefab/Bambu.prefab";
    private const string DropMadeira = "Assets/Sprites/Drops/Prefab/Wood.prefab";

    private static readonly Color32[] Verde = { C(44, 88, 46), C(76, 134, 62), C(118, 172, 78), C(170, 208, 110), C(214, 236, 150) };

    [MenuItem("Ferramentas/Itens/Criar Bambu")]
    public static void Criar()
    {
        Sprite icone = AssetDatabase.LoadAssetAtPath<Sprite>(Salvar("Plantas/Bambu_Icone", Desenhar()));

        ItemData item = AssetDatabase.LoadAssetAtPath<ItemData>(CaminhoItem);
        if (item == null)
        {
            item = ScriptableObject.CreateInstance<ItemData>();
            AssetDatabase.CreateAsset(item, CaminhoItem);
        }
        item.id = "bambu";
        item.itemName = "Bambu";
        item.icon = icone;
        item.isStackable = true;
        item.maxStack = 99;
        EditorUtility.SetDirty(item);

        if (AssetDatabase.LoadAssetAtPath<GameObject>(CaminhoDrop) == null) AssetDatabase.CopyAsset(DropMadeira, CaminhoDrop);
        GameObject drop = PrefabUtility.LoadPrefabContents(CaminhoDrop);
        drop.name = "Bambu";
        drop.transform.localScale = Vector3.one;
        drop.GetComponentInChildren<SpriteRenderer>().sprite = icone;
        var coletavel = new SerializedObject(drop.GetComponent<CollectibleItem>());
        coletavel.FindProperty("itemData").objectReferenceValue = item;
        coletavel.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.SaveAsPrefabAsset(drop, CaminhoDrop);
        PrefabUtility.UnloadPrefabContents(drop);

        GameObject bambuzal = PrefabUtility.LoadPrefabContents(Bambuzal);
        var arvore = new SerializedObject(bambuzal.GetComponent<TreeObject>());
        arvore.FindProperty("dropItemPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(CaminhoDrop);
        arvore.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.SaveAsPrefabAsset(bambuzal, Bambuzal);
        PrefabUtility.UnloadPrefabContents(bambuzal);

        AssetDatabase.SaveAssets();
        ConstruirRegistroItens.Construir();
    }

    // Dois gomos cortados, deitados em cruz, com nós e uma folhinha.
    private static Tela Desenhar()
    {
        var t = new Tela(16, 16);
        Gomo(t, 2, 3, 13, 12);
        Gomo(t, 3, 12, 13, 2);
        ContornarCor(t);
        t.P(12, 13, Verde[3]); t.P(13, 14, Verde[3]); t.P(14, 14, Verde[2]); t.P(13, 13, Verde[1]);
        return t;
    }

    private static void Gomo(Tela t, int x0, int y0, int x1, int y1)
    {
        int passos = Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0));
        for (int i = 0; i <= passos; i++)
        {
            int x = x0 + (x1 - x0) * i / passos, y = y0 + (y1 - y0) * i / passos;
            bool no = i % 5 == 4;
            t.P(x, y + 1, no ? Verde[0] : Verde[3]);
            t.P(x, y, no ? Verde[0] : Verde[2]);
            t.P(x, y - 1, no ? Verde[0] : Verde[1]);
        }
    }
}
#endif
