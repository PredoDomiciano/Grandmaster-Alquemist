using UnityEngine;

public class CollectibleItem : MonoBehaviour
{
    [SerializeField] private ItemData itemData; // Arraste o arquivo do item criado aqui
    [SerializeField] private int amount = 1;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        // Verifica se quem encostou foi a Player (certifique-se de que a Player tem a tag "Player")
        if (collision.CompareTag("Player"))
        {
            // Puxa o inventário da Player
            InventoryManager inventory = collision.GetComponent<InventoryManager>();
            
            if (inventory != null)
            {
                // Tenta adicionar o item. Se o AddItem retornar 'true', destrói o objeto do chão!
                bool wasAdded = inventory.AddItem(itemData, amount);
                if (wasAdded)
                {
                    Destroy(gameObject);
                }
            }
        }
    }
}