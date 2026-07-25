using System.Collections.Generic;
using UnityEngine;
using System; // Necessário para usar Actions (Eventos)

public class InventoryManager : MonoBehaviour
{
    [Header("Configurações")]
    public int maxSlots = 20; // Tamanho máximo da mochila

    [Header("Dados do Inventário")]
    public List<InventorySlot> slots = new List<InventorySlot>();

    // --- A LINHA MÁGICA PARA O SEU AMIGO ---
    // Esse evento dispara sozinho sempre que um item entra ou sai.
    // O código de UI do seu amigo vai se "inscrever" aqui.
    public event Action OnInventoryChanged;

    public bool AddItem(ItemData itemToAdd, int amountToAdd)
    {
        // 1. Se o item empilha, procura um slot que já tenha ele e não esteja cheio
        if (itemToAdd.isStackable)
        {
            foreach (InventorySlot slot in slots)
            {
                if (slot.item == itemToAdd && slot.amount < itemToAdd.maxStack)
                {
                    // Calcula quanto espaço sobra neste slot
                    int spaceLeft = itemToAdd.maxStack - slot.amount;

                    if (amountToAdd <= spaceLeft)
                    {
                        slot.AddAmount(amountToAdd);
                        OnInventoryChanged?.Invoke(); // Grita: "UI, atualize a tela!"
                        return true;
                    }
                    else
                    {
                        // Enche o slot atual e continua procurando espaço para o resto
                        slot.AddAmount(spaceLeft);
                        amountToAdd -= spaceLeft;
                    }
                }
            }
        }

        // 2. Se sobrou item (ou não empilha), cria um NOVO slot se tiver espaço na mochila
        if (slots.Count < maxSlots && amountToAdd > 0)
        {
            slots.Add(new InventorySlot(itemToAdd, amountToAdd));
            OnInventoryChanged?.Invoke(); // Grita: "UI, atualize a tela!"
            return true;
        }

        // Inventário cheio
        Debug.Log("Inventário cheio! Não foi possível pegar o item.");
        return false;
    }
}