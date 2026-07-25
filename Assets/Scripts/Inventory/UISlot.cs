using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

[RequireComponent(typeof(Image))]
public class UISlot : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler
{
    public Image iconImage;
    public TextMeshProUGUI amountText;
    
    [HideInInspector] public InventorySlot slotData; 

    private static GameObject draggedIconObject;
    private static UISlot draggedFromSlot; 
    private Canvas mainCanvas;

    void Awake()
    {
        mainCanvas = GetComponentInParent<Canvas>();
    }

    public void Setup(InventorySlot slot)
    {
        slotData = slot; 

        if (slot != null && slot.item != null && slot.amount > 0)
        {
            iconImage.sprite = slot.item.icon;
            iconImage.gameObject.SetActive(true);

            if (slot.amount > 1)
            {
                amountText.text = slot.amount.ToString();
                amountText.gameObject.SetActive(true);
            }
            else
            {
                amountText.gameObject.SetActive(false);
            }
        }
        else
        {
            iconImage.sprite = null;
            iconImage.gameObject.SetActive(false);
            if (amountText != null) amountText.gameObject.SetActive(false);
        }
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (slotData == null || slotData.item == null) return;

        draggedFromSlot = this;

        // Cria a cópia visual do ícone para seguir o mouse
        draggedIconObject = new GameObject("DraggedIcon");
        draggedIconObject.transform.SetParent(mainCanvas.transform, false);
        
        Image img = draggedIconObject.AddComponent<Image>();
        img.sprite = iconImage.sprite;
        img.raycastTarget = false; 

        RectTransform rect = draggedIconObject.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(50, 50); 
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (draggedIconObject != null)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                (RectTransform)mainCanvas.transform,
                eventData.position,
                mainCanvas.worldCamera,
                out Vector2 localPoint
            );
            draggedIconObject.GetComponent<RectTransform>().localPosition = localPoint;
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (draggedIconObject != null)
        {
            Destroy(draggedIconObject);
        }
        draggedFromSlot = null;
    }

    public void OnDrop(PointerEventData eventData)
    {
        if (draggedFromSlot == null || draggedFromSlot == this) return;

        // Busca o gerenciador de inventário em qualquer objeto pai acima na hierarquia
        UIInventory uiInventory = GetComponentInParent<UIInventory>();
        if (uiInventory == null)
        {
            uiInventory = FindObjectOfType<UIInventory>();
        }

        if (uiInventory == null || uiInventory.playerInventory == null) return;

        UISlot sourceSlot = draggedFromSlot;
        UISlot targetSlot = this;

        int sourceIndex = System.Array.IndexOf(uiInventory.allUISlots, sourceSlot);
        int targetIndex = System.Array.IndexOf(uiInventory.allUISlots, targetSlot);

        if (sourceIndex != -1 && targetIndex != -1)
        {
            var inventoryManager = uiInventory.playerInventory;

            // Realiza a troca dos itens na lista oficial do inventário
            InventorySlot temp = inventoryManager.slots[sourceIndex];
            inventoryManager.slots[sourceIndex] = inventoryManager.slots[targetIndex];
            inventoryManager.slots[targetIndex] = temp;

            // Atualiza a interface gráfica
            uiInventory.UpdateUI();
        }
    }
}