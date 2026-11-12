using UnityEngine;

public class CollectibleItem : MonoBehaviour
{
    [SerializeField] private ItemData itemData; // Arraste o arquivo do item criado aqui
    [SerializeField] private int amount = 1;

    public ItemData Item => itemData;

    private bool coletado;

    // Todo item ganha a animação de queda, flutuação e ímã (ver AnimacaoDrop).
    private void Awake()
    {
        if (GetComponent<AnimacaoDrop>() == null) gameObject.AddComponent<AnimacaoDrop>();
    }

    // Para itens criados por código (ex.: tomo que cai do inimigo).
    public void Configurar(ItemData item, int quantidade)
    {
        itemData = item;
        amount = quantidade;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!collision.CompareTag("Player")) return;

        InventoryManager inventory = collision.GetComponent<InventoryManager>();
        if (inventory != null) TentarColetar(inventory);
    }

    // Devolve false se a mochila estiver cheia (o item continua no chão).
    public bool TentarColetar(InventoryManager inventory)
    {
        if (coletado) return true;
        if (!inventory.AddItem(itemData, amount)) return false;

        coletado = true;
        (itemData as ItemTomo)?.AoColetar();
        SpriteRenderer desenho = GetComponentInChildren<SpriteRenderer>();
        EfeitoImpacto.Brilho(transform.position, 5, desenho != null ? desenho.sharedMaterial : null);
        Destroy(gameObject);
        return true;
    }
}
