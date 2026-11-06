using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using TMPro;

[RequireComponent(typeof(Image))]
public class UISlot : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    public Image iconImage;
    public TextMeshProUGUI amountText;

    [Header("Seleção (deixe vazio: acha sozinho pelo nome BordaSelecao)")]
    public GameObject selectionBorder;

    [HideInInspector] public InventorySlot slotData; 

    private static GameObject draggedIconObject;
    private static UISlot draggedFromSlot; 
    private Canvas mainCanvas;
    private bool mostrandoDica;

    void Awake()
    {
        mainCanvas = GetComponentInParent<Canvas>();

        if (selectionBorder == null)
        {
            Transform found = transform.Find("BordaSelecao");

            if (found != null)
            {
                selectionBorder = found.gameObject;
            }
        }

        // Número da pilha bem legível (branco com contorno escuro) e desenhado
        // por último, para ficar por cima da moldura de seleção.
        if (amountText != null)
        {
            amountText.color = Color.white;
            amountText.fontStyle = FontStyles.Bold;
            amountText.raycastTarget = false;
            if (amountText.transform.parent != transform)
            {
                amountText.transform.SetParent(transform, true);
            }
            amountText.transform.SetAsLastSibling();
        }
    }

    // Clicar num slot da hotbar seleciona ele (igual às teclas 1 a 9).
    public void OnPointerClick(PointerEventData eventData)
    {
        // Mochila aberta: botão direito ou Shift + clique manda o item para o
        // outro lado (barra rápida <-> mochila).
        bool shift = Keyboard.current != null && Keyboard.current.shiftKey.isPressed;
        bool direito = eventData.button == PointerEventData.InputButton.Right;
        if (InventoryInputController.Aberta && !eventData.dragging && (direito || shift))
        {
            MoverParaOutroLado();
            return;
        }

        if (eventData.button != PointerEventData.InputButton.Left || eventData.dragging)
        {
            return;
        }

        UIInventory uiInventory = GetComponentInParent<UIInventory>();
        if (uiInventory == null)
        {
            uiInventory = FindFirstObjectByType<UIInventory>();
        }
        if (uiInventory == null || uiInventory.playerInventory == null)
        {
            return;
        }

        int indice = System.Array.IndexOf(uiInventory.allUISlots, this);
        if (indice >= 0 && indice < InventoryManager.HotbarSize)
        {
            uiInventory.playerInventory.SelectSlot(indice);
        }
    }

    private void MoverParaOutroLado()
    {
        UIInventory uiInventory = GetComponentInParent<UIInventory>();
        if (uiInventory == null)
        {
            uiInventory = FindFirstObjectByType<UIInventory>();
        }
        if (uiInventory == null || uiInventory.playerInventory == null)
        {
            return;
        }

        int indice = System.Array.IndexOf(uiInventory.allUISlots, this);
        if (indice >= 0 && uiInventory.playerInventory.MoverParaOutroLado(indice))
        {
            EsconderDica();
        }
    }

    /// <summary>Liga ou desliga a moldura de "item na mão".</summary>
    public void SetSelected(bool isSelected)
    {
        if (selectionBorder != null)
        {
            selectionBorder.SetActive(isSelected);
        }
    }

    public void Setup(InventorySlot slot)
    {
        slotData = slot; 

        if (slot != null && slot.item != null && slot.amount > 0)
        {
            iconImage.sprite = slot.item.icon;
                        iconImage.preserveAspect = true;
            iconImage.gameObject.SetActive(true);

            if (slot.amount > 1)
            {
                if (amountText != null)
                {
                    amountText.text = slot.amount.ToString();
                    amountText.gameObject.SetActive(true);
                    // Contorno escuro só com o texto já ativo (desativado, o TMP
                    // ainda não tem material e dá erro).
                    if (amountText.isActiveAndEnabled && amountText.fontSharedMaterial != null)
                    {
                        amountText.outlineWidth = 0.35f;
                        amountText.outlineColor = new Color32(30, 16, 10, 255);
                    }
                }
            }
            else
            {
                if (amountText != null) amountText.gameObject.SetActive(false);
            }
        }
        else
        {
            iconImage.sprite = null;
            iconImage.gameObject.SetActive(false);
            if (amountText != null) amountText.gameObject.SetActive(false);
        }
    }

    // Nome do item ao passar o mouse, só com a mochila aberta (DicaItem).
    public void OnPointerEnter(PointerEventData eventData)
    {
        if (InventoryInputController.Aberta && draggedIconObject == null && slotData != null && slotData.item != null)
        {
            DicaItem.Mostrar(slotData.item.itemName);
            mostrandoDica = true;
        }
    }

    public void OnPointerExit(PointerEventData eventData) => EsconderDica();

    private void OnDisable() => EsconderDica();

    private void EsconderDica()
    {
        if (!mostrandoDica) return;
        mostrandoDica = false;
        DicaItem.Esconder();
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (slotData == null || slotData.item == null) return;

        EsconderDica();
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
        if (draggedIconObject != null && mainCanvas != null)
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
            uiInventory = FindFirstObjectByType<UIInventory>();
        }

        if (uiInventory == null || uiInventory.playerInventory == null) return;

        UISlot sourceSlot = draggedFromSlot;
        UISlot targetSlot = this;

        // Encontra os índices dos slots no array da UI
        int sourceIndex = System.Array.IndexOf(uiInventory.allUISlots, sourceSlot);
        int targetIndex = System.Array.IndexOf(uiInventory.allUISlots, targetSlot);

        var inventoryManager = uiInventory.playerInventory;

        // VERIFICAÇÕES DE SEGURANÇA (Evita o ArgumentOutOfRangeException):
        // 1. Verifica se os slots existem no array de UI
        // 2. Verifica se a lista do script ScriptableObject/Inventario não é nula
        // 3. Garante que os índices estão DENTRO dos limites do tamanho da lista (slots.Count)
        if (sourceIndex >= 0 && targetIndex >= 0 && inventoryManager.slots != null)
        {
            if (sourceIndex < inventoryManager.slots.Count && targetIndex < inventoryManager.slots.Count)
            {
                // Realiza a troca dos itens na lista oficial do inventário com segurança
                InventorySlot temp = inventoryManager.slots[sourceIndex];
                inventoryManager.slots[sourceIndex] = inventoryManager.slots[targetIndex];
                inventoryManager.slots[targetIndex] = temp;

                // Atualiza a interface gráfica
                uiInventory.UpdateUI();
            }
            else
            {
                Debug.LogWarning($"[UISlot] Índice fora de alcance! Origem: {sourceIndex}, Destino: {targetIndex}, Tamanho da Lista: {inventoryManager.slots.Count}");
            }
        }
    }
}