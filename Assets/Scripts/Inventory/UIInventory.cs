using UnityEngine;
using System.Collections;
public class UIInventory : MonoBehaviour
{
    public InventoryManager playerInventory; 
    public UISlot[] allUISlots; 
    
    [Header("Seleção")]
    [Tooltip("Segundos que a moldura fica visível depois de trocar de item.")]
    [SerializeField] private float selectionVisibleDuration = 2f;

    private Coroutine hideSelectionRoutine;

    void Start()
    {
        if (playerInventory != null)
        {
            playerInventory.OnInventoryChanged += UpdateUI;
                        playerInventory.OnSelectionChanged += UpdateSelection;
            UpdateUI(); 
        }
    }

    void OnEnable()
    {
        UpdateUI();
                UpdateSelection();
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
    
    /// <summary>Acende a moldura só no slot da hotbar que está na mão.</summary>
       /// <summary>Acende a moldura do slot na mão e agenda o sumiço dela.</summary>
    public void UpdateSelection()
    {
        if (playerInventory == null) return;

        ApplySelectionBorders(true);

        if (hideSelectionRoutine != null)
        {
            StopCoroutine(hideSelectionRoutine);
            hideSelectionRoutine = null;
        }

        // A moldura fica sempre acesa: sumindo depois de 2 s, a barra parecia
        // sem item na mão (o item continuava selecionado) e confundia.
        // Para voltar a esconder, ponha selectionVisibleDuration > 0 e reative abaixo.
        // if (isActiveAndEnabled) hideSelectionRoutine = StartCoroutine(HideSelectionAfterDelay());
    }

    private IEnumerator HideSelectionAfterDelay()
    {
        // Realtime continua contando mesmo com o jogo pausado (mochila aberta).
        yield return new WaitForSecondsRealtime(selectionVisibleDuration);

        ApplySelectionBorders(false);
        hideSelectionRoutine = null;
    }

    private void ApplySelectionBorders(bool visible)
    {
        for (int i = 0; i < allUISlots.Length; i++)
        {
            if (allUISlots[i] == null) continue;

            bool isSelected =
                visible &&
                i < InventoryManager.HotbarSize &&
                i == playerInventory.SelectedIndex;

            allUISlots[i].SetSelected(isSelected);
        }
    }

    void OnDestroy()
    {
        if (playerInventory != null)
        {
            playerInventory.OnInventoryChanged -= UpdateUI;
                        playerInventory.OnSelectionChanged -= UpdateSelection;
        }
    }
}