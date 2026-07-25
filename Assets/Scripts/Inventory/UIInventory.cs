using UnityEngine;

public class UIInventory : MonoBehaviour
{
    public InventoryManager playerInventory; 
    public UISlot[] allUISlots; 

    void Start()
    {
        if (playerInventory != null)
        {
            playerInventory.OnInventoryChanged += UpdateUI;
            UpdateUI(); 
        }
    }

    void OnEnable()
    {
        UpdateUI();
    }

    public void UpdateUI()
    {
        if (playerInventory == null) return;

        for (int i = 0; i < allUISlots.Length; i++)
        {
            // Proteção para evitar erros caso algum slot não tenha sido arrastado na UI
            if (allUISlots[i] == null) continue;

            if (i < playerInventory.slots.Count && playerInventory.slots[i] != null)
            {
                allUISlots[i].Setup(playerInventory.slots[i]);
            }
            else
            {
                allUISlots[i].Setup(null);
            }
        }
    }

    void OnDestroy()
    {
        if (playerInventory != null)
        {
            playerInventory.OnInventoryChanged -= UpdateUI;
        }
    }
}