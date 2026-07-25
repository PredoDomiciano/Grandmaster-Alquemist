using UnityEngine;

// Isso cria um botão novo no Unity para você criar itens clicando com o botão direito!
[CreateAssetMenu(fileName = "New Item", menuName = "Inventory/Item")]
public class ItemData : ScriptableObject
{
    public string id = "basic_item"; // ID único do item, para o seu amigo não se confundir
    public string itemName = "Name of the item"; // Nome do item, para mostrar na UI
    public Sprite icon; // O seu amigo vai puxar essa imagem lá na UI!
    public bool isStackable = true; // Pode juntar mais de um no mesmo espaço?
    public int maxStack = 99; // Limite por espaço
}