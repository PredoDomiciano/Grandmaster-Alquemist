using System.Collections.Generic;
using UnityEngine;
using System;

public class InventoryManager : MonoBehaviour
{
    [Header("Configurações")]
    public int maxSlots = 9; //

    [Header("Itens Iniciais (Começo do Jogo)")]
    [SerializeField] private ItemData sementeInicial; // Arraste o ScriptableObject da Semente aqui no Inspector!
    [SerializeField] private int quantidadeInicial = 15; // Quantas sementes ele começa na mão

    [Header("Dados do Inventário")]
    public List<InventorySlot> slots = new List<InventorySlot>(); //[cite: 15]

    public event Action OnInventoryChanged; //[cite: 15]

    void Start()
    {
        // Se já tem inventário salvo de uma cena anterior, usa ele em vez de recomeçar.
        if (InventoryPersistente.TemDadosSalvos)
        {
            slots = InventoryPersistente.slotsSalvos;
            OnInventoryChanged?.Invoke();
            return;
        }

        // Garante que a lista cria os espaços vazios logo na abertura[cite: 15]
        if (slots.Count == 0)
        {
            for (int i = 0; i < maxSlots; i++) //[cite: 15]
            {
                slots.Add(new InventorySlot(null, 0)); //[cite: 13, 15]
            }
        }

        // --- NOVO: Dá a semente inicial no Slot 0 (Mão/Hotbar) ---
        if (sementeInicial != null && slots.Count > 0)
        {
            slots[0].item = sementeInicial; //[cite: 13, 16]
            slots[0].amount = quantidadeInicial; //[cite: 13]
            
            // Avisa a interface gráfica (UIInventory) para desenhar o ícone da semente no primeiro slot[cite: 15, 17]
            OnInventoryChanged?.Invoke(); //[cite: 15]
            Debug.Log($"[InventoryManager] Jogador começou com {quantidadeInicial}x {sementeInicial.itemName} no Slot 0!"); //[cite: 16]
        }
    }

    public bool AddItem(ItemData itemToAdd, int amountToAdd) //[cite: 15, 16]
    {
        if (itemToAdd.isStackable) //[cite: 15, 16]
        {
            foreach (InventorySlot slot in slots) //[cite: 15]
            {
                if (slot.item == itemToAdd && slot.amount < itemToAdd.maxStack) //[cite: 15, 16]
                {
                    int spaceLeft = itemToAdd.maxStack - slot.amount; //[cite: 15, 16]
                    if (amountToAdd <= spaceLeft) //[cite: 15]
                    {
                        slot.AddAmount(amountToAdd); //[cite: 13, 15]
                        OnInventoryChanged?.Invoke(); //[cite: 15]
                        return true; //[cite: 15]
                    }
                    else
                    {
                        slot.AddAmount(spaceLeft); //[cite: 13, 15]
                        amountToAdd -= spaceLeft; //[cite: 15]
                    }
                }
            }
        }

        foreach (InventorySlot slot in slots) //[cite: 15]
        {
            if (slot.item == null && amountToAdd > 0) //[cite: 15]
            {
                slot.item = itemToAdd; //[cite: 13, 15]
                slot.amount = amountToAdd; //[cite: 13, 15]
                OnInventoryChanged?.Invoke(); //[cite: 15]
                return true; //[cite: 15]
            }
        }

        Debug.Log("Inventário cheio!"); //[cite: 15]
        return false; //[cite: 15]
    }

    private void OnDestroy()
    {
        // Salva o estado atual pra próxima cena poder recuperar.
        InventoryPersistente.slotsSalvos = slots;
    }
}