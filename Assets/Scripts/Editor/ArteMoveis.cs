#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Transforma os objetos da casa da jogadora em móveis: para cada um, cria o
// item (Assets/Items/Moveis) e o prefab (Assets/Prefab/Moveis) que a
// DecoracaoCasa usa para guardar e colocar de novo.
public static class ArteMoveis
{
    private const string PastaItens = "Assets/Items/Moveis";
    private const string PastaPrefabs = "Assets/Prefab/Moveis";

    // Desenho -> (item, nome no jogo, fica na parede).
    private static readonly Dictionary<string, (string item, string nome, bool parede)> Moveis =
        new Dictionary<string, (string, string, bool)>
    {
        { "Cama_Madeira", ("Movel_Cama", "Cama de Madeira", false) },
        { "Bau_Madeira", ("Movel_Bau", "Baú de Madeira", false) },
        { "Criado_Mudo", ("Movel_Criado_Mudo", "Criado-Mudo", false) },
        { "Armario_Laca", ("Movel_Armario", "Armário de Laca", false) },
        { "Altar", ("Movel_Altar", "Altar", false) },
        { "Mesa_Baixa", ("Movel_Mesa", "Mesa Baixa", false) },
        { "Almofada", ("Movel_Almofada", "Almofada", false) },
        { "Tapete", ("Movel_Tapete", "Tapete", false) },
        { "Fogao_Barro", ("Movel_Fogao", "Fogão de Barro", false) },
        { "Biombo", ("Movel_Biombo", "Biombo", false) },
        { "Lanterna_Papel", ("Movel_Lanterna", "Lanterna de Papel", false) },
        { "Chines_Saco_Arroz", ("Movel_Saco_Arroz", "Saco de Arroz", false) },
        { "Pergaminho_Paisagem", ("Movel_Pergaminho_Paisagem", "Pergaminho de Paisagem", true) },
        { "Pergaminho_Caligrafia", ("Movel_Pergaminho_Caligrafia", "Pergaminho de Caligrafia", true) },
        { "Janela_Trelica", ("Movel_Janela", "Janela de Treliça", true) },
    };

    public static void Registrar(Transform comodo)
    {
        if (!AssetDatabase.IsValidFolder(PastaItens)) AssetDatabase.CreateFolder("Assets/Items", "Moveis");
        if (!AssetDatabase.IsValidFolder(PastaPrefabs)) AssetDatabase.CreateFolder("Assets/Prefab", "Moveis");

        foreach (Transform filho in comodo)
        {
            SpriteRenderer sr = filho.GetComponent<SpriteRenderer>();
            if (sr == null || sr.sprite == null || !Moveis.TryGetValue(sr.sprite.name, out var dados)) continue;
            Criar(filho.gameObject, sr.sprite, dados.item, dados.nome, dados.parede);
        }
        AssetDatabase.SaveAssets();
        ConstruirRegistroItens.Construir();
    }

    private static void Criar(GameObject objeto, Sprite icone, string arquivo, string nome, bool parede)
    {
        string caminhoItem = $"{PastaItens}/{arquivo}.asset";
        ItemMovel item = AssetDatabase.LoadAssetAtPath<ItemMovel>(caminhoItem);
        if (item == null)
        {
            item = ScriptableObject.CreateInstance<ItemMovel>();
            AssetDatabase.CreateAsset(item, caminhoItem);
        }

        MovelCasa movel = objeto.GetComponent<MovelCasa>();
        if (movel == null) movel = objeto.AddComponent<MovelCasa>();
        movel.item = item;

        item.id = arquivo.ToLowerInvariant();
        item.itemName = nome;
        item.icon = icone;
        item.isStackable = true;
        item.maxStack = 20;
        item.naParede = parede;
        item.alturaParede = objeto.transform.position.y;
        item.prefab = PrefabUtility.SaveAsPrefabAsset(objeto, $"{PastaPrefabs}/{arquivo}.prefab");
        EditorUtility.SetDirty(item);
    }
}
#endif
