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
            inventory == null ||
            actionArea == null ||
            selectedCrop == null)
        {
            return;
        }

        Vector3 targetPosition =
            actionArea.GetTargetWorldPosition();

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
