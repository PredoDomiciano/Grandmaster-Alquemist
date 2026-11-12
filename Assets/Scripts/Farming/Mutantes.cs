using System.Collections.Generic;
using UnityEngine;

// Liga cada colheita mutante (reino 2) à colheita comum da mesma planta,
// pelo CropData no RegistroItens. Assim a mutante:
//  - vale 4x o preço da comum na loja;
//  - entra no caldeirão no lugar da comum (e dá pureza extra);
//  - conta como a planta comum na janela do rompimento.
public static class Mutantes
{
    public const int MultiplicadorPreco = 4;
    public const float PurezaPorMutante = 0.15f;
    public const float PurezaMaxima = 0.3f;

    private static Dictionary<ItemData, ItemData> mutantePorComum;
    private static Dictionary<ItemData, ItemData> comumPorMutante;

    private static void Montar()
    {
        if (mutantePorComum != null) return;
        mutantePorComum = new Dictionary<ItemData, ItemData>();
        comumPorMutante = new Dictionary<ItemData, ItemData>();
        if (RegistroItens.Instancia == null) return;
        foreach (CropData c in RegistroItens.Instancia.plantas)
        {
            if (c == null || c.HarvestedItem == null || c.ColheitaMutante == null) continue;
            mutantePorComum[c.HarvestedItem] = c.ColheitaMutante;
            comumPorMutante[c.ColheitaMutante] = c.HarvestedItem;
        }
    }

    public static ItemData MutanteDe(ItemData comum)
    {
        Montar();
        return comum != null && mutantePorComum.TryGetValue(comum, out ItemData m) ? m : null;
    }

    public static ItemData ComumDe(ItemData mutante)
    {
        Montar();
        return mutante != null && comumPorMutante.TryGetValue(mutante, out ItemData c) ? c : null;
    }

    // Quantas unidades ela tem contando as mutantes daquela planta.
    public static int Contar(InventoryManager mochila, ItemData item)
    {
        if (mochila == null || item == null) return 0;
        ItemData mutante = MutanteDe(item);
        return mochila.Contar(item) + (mutante != null ? mochila.Contar(mutante) : 0);
    }

    // Gasta "quantidade" da planta, completando com mutantes (ou começando por
    // elas). Devolve quantas mutantes foram gastas.
    public static int Remover(InventoryManager mochila, ItemData item, int quantidade, bool mutantesPrimeiro)
    {
        if (mochila == null || item == null || quantidade <= 0) return 0;
        ItemData mutante = MutanteDe(item);
        if (mutante == null)
        {
            mochila.Remover(item, quantidade);
            return 0;
        }
        int usadas = 0;
        if (mutantesPrimeiro)
        {
            usadas = mochila.Remover(mutante, quantidade);
            mochila.Remover(item, quantidade - usadas);
        }
        else
        {
            int comuns = mochila.Remover(item, quantidade);
            usadas = mochila.Remover(mutante, quantidade - comuns);
        }
        return usadas;
    }
}
