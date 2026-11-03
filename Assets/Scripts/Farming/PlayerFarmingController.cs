using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerFarmingController : MonoBehaviour
{
    [Header("Referências")]
    [SerializeField] private FarmManager farmManager;
    [SerializeField] private InventoryManager inventory;
    [SerializeField] private PlayerActionArea actionArea;

    [Header("Plantas que este jogador sabe plantar")]
    [Tooltip("Arraste aqui todos os CropData. A semente selecionada na hotbar decide o que será plantado.")]
    [SerializeField] private CropData[] plantableCrops;

    [Header("Interação (NPC / Loja)")]
    [SerializeField] private LayerMask interactableLayers;

    [Min(0.1f)]
    [SerializeField] private float interactRadius = 1.2f;

    [Header("Configuração")]
    [SerializeField] private bool harvestBeforePlanting = true;

    private void Awake()
    {
        if (inventory == null)
        {
            inventory = GetComponent<InventoryManager>();
        }

        if (actionArea == null)
        {
            actionArea = GetComponent<PlayerActionArea>();
        }

        if (farmManager == null)
        {
            farmManager = FindAnyObjectByType<FarmManager>();
        }
    }

    private void Update()
    {
        if (Keyboard.current == null ||
            !Keyboard.current.eKey.wasPressedThisFrame)
        {
            return;
        }

        if (Time.timeScale == 0f)
        {
            return;
        }

        // Perto de um morador, o E é para conversar.
        if (NpcVila.InteracaoDisponivel || DialogoNpc.Aberto)
        {
            return;
        }

        HandleInteraction();
    }

    // Clique com semente na mão (UsarItemDaMao): o mesmo que apertar E.
    public void Interagir()
    {
        if (Time.timeScale != 0f)
        {
            HandleInteraction();
        }
    }

    private void HandleInteraction()
    {
        // 1. NPC / loja tem prioridade sobre a fazenda.
        if (TryInteractWithNearby())
        {
            return;
        }

        if (farmManager == null ||
            farmManager.GroundTilemap == null ||
            inventory == null ||
            actionArea == null)
        {
            return;
        }

        // Mesma célula que a enxada e o regador acertam.
        // Passamos a célula direto: converter para mundo e voltar faria
        // o alvo escorregar de tile (o Tile Anchor do mapa não é 0.5).
        Vector3Int targetCell =
            actionArea.GetTargetCell(farmManager.GroundTilemap);

        // 2. Colher não depende do que está na mão.
        if (harvestBeforePlanting &&
            farmManager.TryHarvest(targetCell, inventory))
        {
            return;
        }

        // 3. Plantar só acontece com a semente selecionada na hotbar.
        CropData crop = FindCropForSeed(inventory.SelectedItem);

        if (crop == null)
        {
            return;
        }

        farmManager.TryPlant(
            targetCell,
            crop,
            inventory
        );
    }

    private bool TryInteractWithNearby()
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(
            transform.position,
            interactRadius,
            interactableLayers
        );

        foreach (Collider2D hit in hits)
        {
            IInteractable interactable =
                hit.GetComponentInParent<IInteractable>();

            if (interactable != null)
            {
                interactable.Interact(gameObject);
                return true;
            }
        }

        return false;
    }

    private CropData FindCropForSeed(ItemData seed)
    {
        if (seed == null || plantableCrops == null)
        {
            return null;
        }

        foreach (CropData crop in plantableCrops)
        {
            if (crop != null && crop.SeedItem == seed)
            {
                return crop;
            }
        }

        return null;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, interactRadius);
    }
}