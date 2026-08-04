using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerFarmingController : MonoBehaviour
{
    [Header("Referências")]
    [SerializeField] private FarmManager farmManager;
    [SerializeField] private InventoryManager inventory;
    [SerializeField] private PlayerActionArea actionArea;

    [Header("Planta selecionada")]
    [SerializeField] private CropData selectedCrop;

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

        if (Time.timeScale == 0f ||
            farmManager == null ||
            farmManager.GroundTilemap == null ||
            inventory == null ||
            actionArea == null ||
            selectedCrop == null)
        {
            return;
        }

        // Usa a mesma célula de grade que a enxada/regador acertam,
        // em vez de uma posição em unidades de mundo aproximada.
        Vector3Int targetCell =
            actionArea.GetTargetCell(farmManager.GroundTilemap);

        Vector3 targetPosition =
            farmManager.GroundTilemap.GetCellCenterWorld(targetCell);

        if (harvestBeforePlanting &&
            farmManager.TryHarvest(
                targetPosition,
                inventory))
        {
            return;
        }

        farmManager.TryPlant(
            targetPosition,
            selectedCrop,
            inventory
        );
    }
}
