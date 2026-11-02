#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Preenche Assets/Resources/RegistroItens.asset com todos os ItemData e
// CropData do projeto (o save procura os itens por nome nessa lista).
public static class ConstruirRegistroItens
{
    private const string Caminho = "Assets/Resources/RegistroItens.asset";

    [MenuItem("Ferramentas/Itens/Atualizar Registro de Itens")]
    public static void Construir()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");
        var registro = AssetDatabase.LoadAssetAtPath<RegistroItens>(Caminho);
        if (registro == null)
        {
            registro = ScriptableObject.CreateInstance<RegistroItens>();
            AssetDatabase.CreateAsset(registro, Caminho);
        }

        registro.itens = Buscar<ItemData>().ToArray();
        registro.plantas = Buscar<CropData>().ToArray();
        EditorUtility.SetDirty(registro);
        AssetDatabase.SaveAssets();
        Debug.Log($"[Registro] {registro.itens.Length} itens e {registro.plantas.Length} plantas registrados.");
    }

    private static List<T> Buscar<T>() where T : Object
    {
        var lista = new List<T>();
        foreach (string guid in AssetDatabase.FindAssets("t:" + typeof(T).Name))
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
            if (asset != null) lista.Add(asset);
        }
        return lista;
    }
}
#endif
