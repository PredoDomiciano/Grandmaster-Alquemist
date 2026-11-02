using UnityEngine;
using UnityEngine.Tilemaps;

[RequireComponent(typeof(SpriteRenderer))]
public class Crop : MonoBehaviour
{
    public enum GrowthStage
    {
        Seed,
        Young,
        Mature
    }

    private CropData cropData;
    private FarmManager farmManager;
    private Tilemap groundTilemap;
    private Vector3Int cellPosition;
    private SpriteRenderer spriteRenderer;

    private int wateredGrowthDays;
    private GrowthStage currentStage;

    public CropData Data => cropData;
    public Vector3Int CellPosition => cellPosition;
    public GrowthStage CurrentStage => currentStage;
    public bool IsMature => currentStage == GrowthStage.Mature;
    public int WateredGrowthDays => wateredGrowthDays;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    public void Initialize(
        CropData data,
        FarmManager manager,
        Tilemap tilemap,
        Vector3Int cell)
    {
        cropData = data;
        farmManager = manager;
        groundTilemap = tilemap;
        cellPosition = cell;
        wateredGrowthDays = 0;
        currentStage = GrowthStage.Seed;

        UpdateVisual();
    }

    // Usado pelo EstadoMundo ao voltar para a fazenda ou carregar o save.
    public void Restaurar(int diasRegados)
    {
        wateredGrowthDays = Mathf.Max(0, diasRegados);
        UpdateGrowthStage();
    }

    public void ProcessNewDay()
    {
        if (cropData == null ||
            farmManager == null ||
            groundTilemap == null ||
            IsMature)
        {
            return;
        }

        bool wasWatered = farmManager.IsCellWatered(cellPosition);

        if (wasWatered)
        {
            wateredGrowthDays++;
            UpdateGrowthStage();
        }

        farmManager.ResetCellToDry(cellPosition);
    }

    public int RollHarvestAmount()
    {
        if (cropData == null || !IsMature)
        {
            return 0;
        }

        return Random.Range(
            cropData.MinimumHarvestAmount,
            cropData.MaximumHarvestAmount + 1
        );
    }

    public void RemoveAfterHarvest()
    {
        if (farmManager != null)
        {
            farmManager.UnregisterCrop(this);
        }

        Destroy(gameObject);
    }

    private void UpdateGrowthStage()
    {
        if (wateredGrowthDays >= cropData.WateredDaysToMature)
        {
            currentStage = GrowthStage.Mature;
        }
        else if (wateredGrowthDays >= cropData.WateredDaysToYoung)
        {
            currentStage = GrowthStage.Young;
        }
        else
        {
            currentStage = GrowthStage.Seed;
        }

        UpdateVisual();
    }

    private void UpdateVisual()
    {
        if (spriteRenderer == null || cropData == null)
        {
            return;
        }

        switch (currentStage)
        {
            case GrowthStage.Seed:
                spriteRenderer.sprite = cropData.SeedSprite;
                break;

            case GrowthStage.Young:
                spriteRenderer.sprite = cropData.YoungSprite;
                break;

            case GrowthStage.Mature:
                spriteRenderer.sprite = cropData.MatureSprite;
                break;
        }
    }
}
