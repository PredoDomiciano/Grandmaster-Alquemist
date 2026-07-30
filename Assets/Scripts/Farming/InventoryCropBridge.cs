using UnityEngine;

public static class InventoryCropBridge
{
    public static bool TryRemoveItem(
        InventoryManager inventory,
        ItemData item,
        int amount)
    {
        if (inventory == null || item == null || amount <= 0)
        {
            return false;
        }

        EnsureInventorySlots(inventory);

        int totalFound = 0;

        foreach (InventorySlot slot in inventory.slots)
        {
            if (slot != null && slot.item == item)
            {
                totalFound += slot.amount;
            }
        }

        if (totalFound < amount)
        {
            return false;
        }

        int remaining = amount;

        for (int i = inventory.slots.Count - 1;
             i >= 0 && remaining > 0;
             i--)
        {
            InventorySlot slot = inventory.slots[i];

            if (slot == null || slot.item != item)
            {
                continue;
            }

            int removed = Mathf.Min(slot.amount, remaining);
            slot.amount -= removed;
            remaining -= removed;

            if (slot.amount <= 0)
            {
                slot.item = null;
                slot.amount = 0;
            }
        }

        RefreshInventoryUI();
        return true;
    }

    public static bool TryAddItemAllOrNothing(
        InventoryManager inventory,
        ItemData item,
        int amount)
    {
        if (inventory == null || item == null || amount <= 0)
        {
            return false;
        }

        EnsureInventorySlots(inventory);

        int availableCapacity = CalculateAvailableCapacity(
            inventory,
            item
        );

        if (availableCapacity < amount)
        {
            return false;
        }

        int remaining = amount;

        if (item.isStackable)
        {
            foreach (InventorySlot slot in inventory.slots)
            {
                if (remaining <= 0)
                {
                    break;
                }

                if (slot == null ||
                    slot.item != item ||
                    slot.amount >= item.maxStack)
                {
                    continue;
                }

                int freeSpace = item.maxStack - slot.amount;
                int added = Mathf.Min(freeSpace, remaining);

                slot.amount += added;
                remaining -= added;
            }
        }

        foreach (InventorySlot slot in inventory.slots)
        {
            if (remaining <= 0)
            {
                break;
            }

            if (slot == null || slot.item != null)
            {
                continue;
            }

            int amountForSlot = item.isStackable
                ? Mathf.Min(item.maxStack, remaining)
                : 1;

            slot.item = item;
            slot.amount = amountForSlot;
            remaining -= amountForSlot;
        }

        RefreshInventoryUI();
        return remaining <= 0;
    }

    private static int CalculateAvailableCapacity(
        InventoryManager inventory,
        ItemData item)
    {
        int capacity = 0;

        foreach (InventorySlot slot in inventory.slots)
        {
            if (slot == null || slot.item == null)
            {
                capacity += item.isStackable
                    ? item.maxStack
                    : 1;

                continue;
            }

            if (item.isStackable && slot.item == item)
            {
                capacity += Mathf.Max(
                    0,
                    item.maxStack - slot.amount
                );
            }
        }

        return capacity;
    }

    private static void EnsureInventorySlots(
        InventoryManager inventory)
    {
        if (inventory.slots == null)
        {
            inventory.slots =
                new System.Collections.Generic.List<InventorySlot>();
        }

        while (inventory.slots.Count < inventory.maxSlots)
        {
            inventory.slots.Add(
                new InventorySlot(null, 0)
            );
        }

        for (int i = 0; i < inventory.slots.Count; i++)
        {
            if (inventory.slots[i] == null)
            {
                inventory.slots[i] =
                    new InventorySlot(null, 0);
            }
        }
    }

    private static void RefreshInventoryUI()
    {
        UIInventory inventoryUI =
            Object.FindAnyObjectByType<UIInventory>();

        if (inventoryUI != null)
        {
            inventoryUI.UpdateUI();
        }
    }
}
