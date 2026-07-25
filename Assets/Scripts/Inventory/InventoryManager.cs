using System.Collections.Generic;
using UnityEngine;
using System;

public class InventoryManager : MonoBehaviour
{
    [Header("Configurações")]
    public int maxSlots = 9;

    [Header("Dados do Inventário")]
    public List<InventorySlot> slots = new List<InventorySlot>();

    public event Action OnInventoryChanged;

    void Start()
    {
        // Garante que a lista cria os 9 espaços vazios logo na abertura
        if (slots.Count == 0)
        {
            for (int i = 0; i < maxSlots; i++)
            {
                slots.Add(new InventorySlot(null, 0));
            }
        }
    }

    public bool AddItem(ItemData itemToAdd, int amountToAdd)
    {
        if (itemToAdd.isStackable)
        {
            foreach (InventorySlot slot in slots)
            {
                if (slot.item == itemToAdd && slot.amount < itemToAdd.maxStack)
                {
                    int spaceLeft = itemToAdd.maxStack - slot.amount;
                    if (amountToAdd <= spaceLeft)
                    {
                        slot.AddAmount(amountToAdd);
                        OnInventoryChanged?.Invoke();
                        return true;
                    }
                    else
                    {
                        slot.AddAmount(spaceLeft);
                        amountToAdd -= spaceLeft;
                    }
                }
            }
        }

        foreach (InventorySlot slot in slots)
        {
            if (slot.item == null && amountToAdd > 0)
            {
                slot.item = itemToAdd;
                slot.amount = amountToAdd;
                OnInventoryChanged?.Invoke();
                return true;
            }
        }

        Debug.Log("Inventário cheio!");
        return false;
    }
}