using System.Collections.Generic;
using UnityEngine;

// Baú criado pela jogadora: cada um guarda os próprios itens, em 24 espaços
// (o mesmo tamanho da mochila). Quem abre é a DecoracaoCasa, com E; a janela
// é a BauUI. O conteúdo vai no save junto com a posição do móvel.
public class BauCasa : MovelUsavel
{
    public const string NomeItem = "Movel_Bau";
    private const int Espacos = 24;

    public readonly List<InventorySlot> slots = new List<InventorySlot>();

    public bool Vazio
    {
        get
        {
            foreach (InventorySlot slot in slots)
            {
                if (slot.item != null) return false;
            }
            return true;
        }
    }

    protected override void Awake()
    {
        base.Awake();
        for (int i = 0; i < Espacos; i++) slots.Add(new InventorySlot(null, 0));
    }

    public override void Usar() => BauUI.Abrir(this);

    public List<SlotSalvo> Exportar()
    {
        var lista = new List<SlotSalvo>();
        foreach (InventorySlot slot in slots)
        {
            lista.Add(new SlotSalvo { item = slot.item != null ? slot.item.name : "", quantidade = slot.amount });
        }
        return lista;
    }

    public void Importar(List<SlotSalvo> salvos)
    {
        for (int i = 0; i < salvos.Count && i < slots.Count; i++)
        {
            ItemData item = RegistroItens.Item(salvos[i].item);
            slots[i].item = item;
            slots[i].amount = item != null ? salvos[i].quantidade : 0;
        }
    }
}
