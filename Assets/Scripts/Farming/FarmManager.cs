using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public class FarmManager : MonoBehaviour
{
    [Header("Tilemap da Fazenda")]
    [SerializeField] private Tilemap groundTilemap;

    [Header("Tiles de Solo Seco")]
    [Tooltip("Coloque aqui todos os tiles de terra arada e seca.")]
    [SerializeField] private TileBase[] dryDirtTiles;

    [Header("Tiles de Solo Molhado")]
    [Tooltip("Coloque aqui todos os tiles de terra molhada.")]
    [SerializeField] private TileBase[] wateredDirtTiles;

    [Header("Planta")]
    [Tooltip("Prefab genérico que possui SpriteRenderer e Crop.")]
    [SerializeField] private Crop cropPrefab;

    [Tooltip("Objeto opcional para organizar as plantas na Hierarchy.")]
    [SerializeField] private Transform cropsParent;

    [Tooltip("Pequeno ajuste na posição visual da planta.")]
    [SerializeField] private Vector3 cropPositionOffset =
        new Vector3(0f, 0.25f, 0f);

    private readonly Dictionary<Vector3Int, Crop> cropsByCell =
        new Dictionary<Vector3Int, Crop>();

    private bool subscribedToTime;

    public Tilemap GroundTilemap => groundTilemap;

    private void Start()
    {
        SubscribeToTimeManager();
    }

    private void OnEnable()
    {
        SubscribeToTimeManager();
    }

    private void OnDisable()
    {
        UnsubscribeFromTimeManager();
    }

    /// <summary>
    /// Posição em que o tile da célula é desenhado na tela, considerando o
    /// Tile Anchor do Tilemap. É nela que a planta deve nascer para ficar
    /// centralizada no bloco de terra arada.
    /// </summary>
    public Vector3 GetCellCenterFixed(Vector3Int cell)
    {
        return groundTilemap.GetCellCenterWorld(cell);
    }

    private Vector3Int WorldToCellSafe(Vector3 worldPosition)
    {
        Vector3Int cell = groundTilemap.WorldToCell(worldPosition);
        cell.z = 0;
        return cell;
    }

    public bool TryPlant(
        Vector3 worldPosition,
        CropData cropData,
        InventoryManager inventory)
    {
        if (groundTilemap == null)
        {
            Debug.LogWarning(
                "FarmManager não está totalmente configurado."
            );
            return false;
        }

        return TryPlant(
            WorldToCellSafe(worldPosition),
            cropData,
            inventory
        );
    }

    public bool TryPlant(
        Vector3Int cell,
        CropData cropData,
        InventoryManager inventory)
    {
        if (groundTilemap == null ||
            cropPrefab == null ||
            cropData == null ||
            inventory == null)
        {
            Debug.LogWarning(
                "FarmManager não está totalmente configurado."
            );
            return false;
        }

        cell.z = 0;

        if (!IsPlantableCell(cell))
        {
            Debug.Log("Você só pode plantar em terra arada.");
            return false;
        }

        if (cropsByCell.ContainsKey(cell))
        {
            Debug.Log("Já existe uma planta nesse espaço.");
            return false;
        }

        if (cropData.SeedItem == null)
        {
            Debug.LogError(
                "O CropData está sem Seed Item."
            );
            return false;
        }

        bool removedSeed =
            InventoryCropBridge.TryRemoveItem(
                inventory,
                cropData.SeedItem,
                1
            );

        if (!removedSeed)
        {
            Debug.Log(
                $"Você não possui sementes de {cropData.CropName}."
            );
            return false;
        }

        Vector3 spawnPosition =
            GetCellCenterFixed(cell) +
            cropPositionOffset;

        Crop newCrop = Instantiate(
            cropPrefab,
            spawnPosition,
            Quaternion.identity,
            cropsParent
        );

        newCrop.Initialize(
            cropData,
            this,
            groundTilemap,
            cell
        );

        cropsByCell.Add(cell, newCrop);
        return true;
    }

    public bool TryHarvest(
        Vector3 worldPosition,
        InventoryManager inventory)
    {
        if (groundTilemap == null || inventory == null)
        {
            return false;
        }

        return TryHarvest(WorldToCellSafe(worldPosition), inventory);
    }

    public bool TryHarvest(
        Vector3Int cell,
        InventoryManager inventory)
    {
        if (groundTilemap == null || inventory == null)
        {
            return false;
        }

        cell.z = 0;

        if (!cropsByCell.TryGetValue(
            cell,
            out Crop crop) ||
            crop == null)
        {
            return false;
        }

        if (!crop.IsMature)
        {
            Debug.Log(
                $"{crop.Data.CropName} ainda não está madura."
            );
            return false;
        }

        if (crop.Data.HarvestedItem == null)
        {
            Debug.LogError(
                "O CropData está sem Harvested Item."
            );
            return false;
        }

        int harvestAmount = crop.RollHarvestAmount();

        bool added =
            InventoryCropBridge.TryAddItemAllOrNothing(
                inventory,
                crop.Data.HarvestedItem,
                harvestAmount
            );

        if (!added)
        {
            Debug.Log(
                "Inventário cheio. Libere espaço antes de colher."
            );
            return false;
        }

        Debug.Log(
            $"Você colheu {harvestAmount}x " +
            $"{crop.Data.HarvestedItem.itemName}."
        );

        crop.RemoveAfterHarvest();
        return true;
    }

    public bool HasCropAt(Vector3 worldPosition)
    {
        if (groundTilemap == null)
        {
            return false;
        }

        Vector3Int cell = groundTilemap.WorldToCell(
            worldPosition
        );
        cell.z = 0;

        return cropsByCell.ContainsKey(cell);
    }

    public bool IsCellWatered(Vector3Int cell)
    {
        if (groundTilemap == null)
        {
            return false;
        }

        TileBase tile = groundTilemap.GetTile(cell);
        return ContainsTile(wateredDirtTiles, tile);
    }

    public void ResetCellToDry(Vector3Int cell)
    {
        if (groundTilemap == null ||
            dryDirtTiles == null ||
            dryDirtTiles.Length == 0)
        {
            return;
        }

        TileBase currentTile = groundTilemap.GetTile(cell);

        if (!ContainsTile(wateredDirtTiles, currentTile))
        {
            return;
        }

        TileBase dryTile = dryDirtTiles[
            Random.Range(0, dryDirtTiles.Length)
        ];

        groundTilemap.SetTile(cell, dryTile);
    }

    // ------------------------------------------------------------------
    // Fonte única dos tiles de solo: a enxada e o regador usam estes métodos,
    // assim os três sempre concordam sobre o que é terra seca e molhada.
    // ------------------------------------------------------------------

    public bool IsCellDry(Vector3Int cell)
    {
        return groundTilemap != null && ContainsTile(dryDirtTiles, groundTilemap.GetTile(cell));
    }

    // Enxada: transforma a célula em terra arada seca.
    public bool TillCell(Vector3Int cell)
    {
        if (groundTilemap == null || dryDirtTiles == null || dryDirtTiles.Length == 0)
        {
            return false;
        }
        groundTilemap.SetTile(cell, dryDirtTiles[Random.Range(0, dryDirtTiles.Length)]);
        return true;
    }

    // Regador: só molha terra arada seca.
    public bool TryWaterCell(Vector3Int cell)
    {
        if (!IsCellDry(cell) || wateredDirtTiles == null || wateredDirtTiles.Length == 0)
        {
            return false;
        }
        groundTilemap.SetTile(cell, wateredDirtTiles[Random.Range(0, wateredDirtTiles.Length)]);
        return true;
    }

    // Na virada do dia toda terra molhada seca, tenha planta ou não
    // (antes só secava a célula que tinha planta).
    private void DryAllWateredCells()
    {
        if (groundTilemap == null)
        {
            return;
        }
        BoundsInt limites = groundTilemap.cellBounds;
        foreach (Vector3Int cell in limites.allPositionsWithin)
        {
            if (ContainsTile(wateredDirtTiles, groundTilemap.GetTile(cell)))
            {
                ResetCellToDry(cell);
            }
        }
    }

    public void UnregisterCrop(Crop crop)
    {
        if (crop == null)
        {
            return;
        }

        if (cropsByCell.TryGetValue(
            crop.CellPosition,
            out Crop registeredCrop) &&
            registeredCrop == crop)
        {
            cropsByCell.Remove(crop.CellPosition);
        }
    }

    private bool IsPlantableCell(Vector3Int cell)
    {
        TileBase tile = groundTilemap.GetTile(cell);

        return ContainsTile(dryDirtTiles, tile) ||
               ContainsTile(wateredDirtTiles, tile);
    }

    private void ProcessNewDay()
    {
        Crop[] crops = new Crop[cropsByCell.Count];
        cropsByCell.Values.CopyTo(crops, 0);

        foreach (Crop crop in crops)
        {
            if (crop != null)
            {
                crop.ProcessNewDay();
            }
        }

        // Depois das plantas (que leem se a terra estava molhada), seca o resto.
        DryAllWateredCells();
    }

    private void SubscribeToTimeManager()
    {
        if (subscribedToTime ||
            TimeManager.Instance == null)
        {
            return;
        }

        TimeManager.Instance.OnDayChanged -= ProcessNewDay;
        TimeManager.Instance.OnDayChanged += ProcessNewDay;
        subscribedToTime = true;
    }

    private void UnsubscribeFromTimeManager()
    {
        if (!subscribedToTime ||
            TimeManager.Instance == null)
        {
            return;
        }

        TimeManager.Instance.OnDayChanged -= ProcessNewDay;
        subscribedToTime = false;
    }

    private static bool ContainsTile(
        TileBase[] tiles,
        TileBase target)
    {
        if (tiles == null ||
            tiles.Length == 0 ||
            target == null)
        {
            return false;
        }

        foreach (TileBase tile in tiles)
        {
            if (tile == target)
            {
                return true;
            }
        }

        return false;
    }
}
