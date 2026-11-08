using System.Collections.Generic;
using UnityEngine;

// Receita do caldeirão, como dado (Resources/Receitas, criadas pelo ArteCaldeirao).
// "ordem" é a sequência certa de ingredientes; cada entrada gasta uma unidade.
public class ReceitaPilula : ScriptableObject
{
    public string nome;
    public string efeito;
    public ItemData[] ordem;
    public ItemPilula[] pilulas;   // uma por qualidade, na ordem do enum

    public static ReceitaPilula[] Todas()
    {
        ReceitaPilula[] todas = Resources.LoadAll<ReceitaPilula>("Receitas");
        System.Array.Sort(todas, (a, b) => string.CompareOrdinal(a.name, b.name));
        return todas;
    }

    // Cada ingrediente diferente, com quantas unidades a receita gasta.
    public Dictionary<ItemData, int> Custos()
    {
        var custos = new Dictionary<ItemData, int>();
        foreach (ItemData item in ordem)
        {
            custos.TryGetValue(item, out int quantidade);
            custos[item] = quantidade + 1;
        }
        return custos;
    }

    public bool PodeFazer(InventoryManager mochila)
    {
        foreach (KeyValuePair<ItemData, int> custo in Custos())
        {
            if (mochila.Contar(custo.Key) < custo.Value) return false;
        }
        return true;
    }
}
