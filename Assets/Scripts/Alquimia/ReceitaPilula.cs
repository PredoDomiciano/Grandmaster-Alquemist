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

    // Receitas de avanço (TabelaRompimento): precisam ser aprendidas (Mestre ou
    // pergaminho da mina). As 4 pílulas comuns já nascem conhecidas.
    public bool sempreConhecida = true;
    // Receitas supremas: o caldeirão não explode, a chama no topo só derruba a pureza.
    public bool semExplosao;
    // Unidades gastas por passo da ordem (as de avanço pedem 20/10/3/1 de cada).
    public int lote = 1;
    public int reinoDestino;                 // 0 = não é de avanço
    public CategoriaMaterial categoria;

    public bool Conhecida => sempreConhecida || ReceitasConhecidas.Conhece(this);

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
            custos[item] = quantidade + Mathf.Max(1, lote);
        }
        return custos;
    }

    public bool PodeFazer(InventoryManager mochila)
    {
        foreach (KeyValuePair<ItemData, int> custo in Custos())
        {
            // A colheita mutante entra no lugar da comum (Mutantes).
            if (Mutantes.Contar(mochila, custo.Key) < custo.Value) return false;
        }
        return true;
    }
}
