using UnityEngine;

// Reino 2 (Condensação de Sangue): a Essência de Sangue (drop do Slime de
// Sangue) vira adubo. Com ela na mão, o clique em cima de uma planta faz a
// planta pular 1 dia (uma vez por dia) e deixa chance de mutar quando
// amadurecer (ver Crop.Adubar). Reconhecido pelo nome do asset, como os
// preços da loja.
public static class Adubo
{
    public const int ReinoExigido = 2;
    private static readonly string[] Nomes = { "Essencia de Sangue" };

    public static bool EhAdubo(ItemData item)
    {
        if (item == null) return false;
        foreach (string n in Nomes) if (item.name == n) return true;
        return false;
    }

    // Devolve true se o clique foi tratado (adubou ou mostrou o porquê).
    public static bool Usar(InventoryManager inventario, PlayerActionArea area)
    {
        FarmManager fazenda = Object.FindAnyObjectByType<FarmManager>();
        if (fazenda == null || fazenda.GroundTilemap == null || area == null) return false;

        Vector3Int celula = area.GetTargetCell(fazenda.GroundTilemap);
        Crop planta = fazenda.PlantaEm(celula);
        if (planta == null) return false;   // sem planta: segue o clique normal

        Color vermelho = new Color(0.95f, 0.4f, 0.4f);
        Vector3 cima = fazenda.GetCellCenterFixed(celula) + new Vector3(0f, 1f, 0f);
        if (Cultivo.Reino < ReinoExigido)
        {
            NumeroDano.DicaJogadora($"O corpo ainda não entende a Essência ({Cultivo.NomesReinos[ReinoExigido]})", vermelho);
            return true;
        }
        if (planta.IsMature)
        {
            NumeroDano.DicaJogadora("Já está madura", TemaUI.CremeApagado);
            return true;
        }
        if (planta.AdubadaHoje)
        {
            NumeroDano.DicaJogadora("Já foi adubada hoje", TemaUI.CremeApagado);
            return true;
        }
        if (planta.Adubar())
        {
            inventario.ConsumirSelecionado(1);
            NumeroDano.MostrarTexto(cima, "+1 dia", vermelho, 1.2f);
        }
        return true;
    }
}
