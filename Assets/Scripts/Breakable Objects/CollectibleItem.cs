using UnityEngine;

public class CollectibleItem : MonoBehaviour
{
    [SerializeField] private ItemData itemData; // Arraste o arquivo do item criado aqui
    [SerializeField] private int amount = 1;

    // Para itens criados por código (ex.: tomo que cai do inimigo).
    public void Configurar(ItemData item, int quantidade)
    {
        itemData = item;
        amount = quantidade;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        Debug.Log("Algo encostou no item: " + collision.gameObject.name);

        // Verifica se quem encostou foi a Player (certifique-se de que a Player tem a tag "Player")
        if (collision.CompareTag("Player"))
        {
            Debug.Log("A tag é Player! Procurando InventoryManager...");

            // Puxa o inventário da Player
            InventoryManager inventory = collision.GetComponent<InventoryManager>();
            
            if (inventory != null)
            {
                Debug.Log("InventoryManager encontrado! Tentando adicionar o item...");
                
                // Tenta adicionar o item. Se o AddItem retornar 'true', destrói o objeto do chão!
                bool wasAdded = inventory.AddItem(itemData, amount);
                if (wasAdded)
                {
                    Debug.Log("Item adicionado com sucesso! Destruindo objeto do chão.");
                    (itemData as ItemTomo)?.AoColetar();
                    Destroy(gameObject);
                }
                else
                {
                    Debug.Log("O inventário recusou o item (talvez esteja cheio).");
                }
            }
            else
            {
                Debug.LogError("ERRO: O objeto Player tem a tag, mas NÃO tem o script InventoryManager anexado nele!");
            }
        }
        else
        {
            Debug.Log("Quem encostou NÃO tem a tag Player. A tag atual é: " + collision.tag);
        }
    }
}