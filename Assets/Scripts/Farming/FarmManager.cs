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

    // Reino 1: terra molhada com água de Qi (as plantas espirituais só crescem
    // nela). O brilho azul fica num Tilemap próprio por cima do chão, criado
    // ao rodar (a cena não muda).
    private readonly HashSet<Vector3Int> celulasComQi = new HashSet<Vector3Int>();
    private Tilemap soloQi;
    private static Tile tileQi;

    // Toda manhã, depois de secar a terra (os canalizadores de Qi regam aqui).
    public static event System.Action<FarmManager> OnAmanheceu;

    public Tilemap GroundTilemap => groundTilemap;

    public Crop PlantaEm(Vector3Int cell) => cropsByCell.TryGetValue(cell, out Crop c) ? c : null;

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

        OrdenarPelaBase.Ajustar(newCrop.gameObject);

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
        ItemData colhido = crop.ItemColhido;   // a mutante dá a colheita mutante

        bool added =
            InventoryCropBridge.TryAddItemAllOrNothing(
                inventory,
                colhido,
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
            $"{colhido.itemName}."
        );
        if (crop.Mutante)
        {
            NumeroDano.MostrarTexto(GetCellCenterFixed(cell) + new Vector3(0f, 1f, 0f), "Colheita mutante!", new Color(0.95f, 0.45f, 0.75f));
        }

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
        MarcarQi(cell, false);
    }

    public bool IsCellQi(Vector3Int cell) => celulasComQi.Contains(cell);

    private void MarcarQi(Vector3Int cell, bool comQi)
    {
        if (comQi) celulasComQi.Add(cell);
        else if (!celulasComQi.Remove(cell)) return;
        GarantirSoloQi();
        if (soloQi != null) soloQi.SetTile(cell, comQi ? tileQi : null);
    }

    private void GarantirSoloQi()
    {
        if (soloQi != null || groundTilemap == null) return;
        var go = new GameObject("Solo Qi");
        go.transform.SetParent(groundTilemap.transform.parent, false);
        go.transform.localPosition = groundTilemap.transform.localPosition;
        soloQi = go.AddComponent<Tilemap>();
        soloQi.tileAnchor = groundTilemap.tileAnchor;
        var r = go.AddComponent<TilemapRenderer>();
        var chao = groundTilemap.GetComponent<TilemapRenderer>();
        if (chao != null)
        {
            r.sortingLayerID = chao.sortingLayerID;
            r.sortingOrder = chao.sortingOrder + 1;
        }
        go.AddComponent<BrilhoSoloQi>();
        if (tileQi == null)
        {
            tileQi = ScriptableObject.CreateInstance<Tile>();
            tileQi.sprite = CriarBrilhoQi();
        }
    }

    // Terra molhada de Qi: véu azul com faíscas claras (16x16, por cima do tile).
    private static Sprite CriarBrilhoQi()
    {
        var tex = new Texture2D(16, 16) { filterMode = FilterMode.Point };
        var px = new Color32[256];
        for (int x = 0; x < 16; x++)
            for (int y = 0; y < 16; y++)
            {
                bool borda = x == 0 || y == 0 || x == 15 || y == 15;
                bool faisca = (x * 7 + y * 13) % 23 == 0;
                px[y * 16 + x] = faisca ? new Color32(200, 240, 255, 200)
                    : borda ? new Color32(90, 170, 255, 70) : new Color32(70, 150, 255, 45);
            }
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f);
    }

    private class BrilhoSoloQi : MonoBehaviour
    {
        private Tilemap mapa;
        private void Awake() { mapa = GetComponent<Tilemap>(); }
        private void Update() { mapa.color = new Color(1f, 1f, 1f, 0.75f + 0.25f * Mathf.Sin(Time.time * 2.2f)); }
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
        LimparDecoracao(cell);
        return true;
    }

    // Tira os enfeites soltos (flores, capim, pedrinhas, mato) de cima do
    // quadrado arado. Só some o que não tem colisão sólida: pedras, árvores,
    // casas e plantas ficam.
    public void LimparDecoracao(Vector3Int cell)
    {
        Vector3 centro = groundTilemap.GetCellCenterWorld(cell);
        foreach (SpriteRenderer sr in FindObjectsByType<SpriteRenderer>())
        {
            if (sr == null || sr.gameObject.scene != gameObject.scene) continue;
            Vector2 pe = new Vector2(sr.bounds.center.x, sr.bounds.min.y);
            if (Mathf.Abs(pe.x - centro.x) > 0.5f || Mathf.Abs(pe.y - centro.y) > 0.5f) continue;
            if (sr.GetComponentInParent<Crop>() != null || sr.GetComponentInParent<Player>() != null || sr.GetComponentInParent<Canvas>() != null) continue;
            if (sr.name.StartsWith("Marcador")) continue;

            bool solido = false;
            foreach (Collider2D c in sr.GetComponents<Collider2D>())
            {
                if (!c.isTrigger) { solido = true; break; }
            }
            if (!solido)
            {
                Destroy(sr.gameObject);
            }
        }
    }

    // Regador: só molha terra arada seca. Com água de Qi também "acende" a
    // terra que já estava molhada com água comum.
    public bool TryWaterCell(Vector3Int cell, bool comQi = false)
    {
        if (comQi && IsCellWatered(cell) && !IsCellQi(cell))
        {
            MarcarQi(cell, true);
            return true;
        }
        if (!IsCellDry(cell) || wateredDirtTiles == null || wateredDirtTiles.Length == 0)
        {
            return false;
        }
        groundTilemap.SetTile(cell, wateredDirtTiles[Random.Range(0, wateredDirtTiles.Length)]);
        if (comQi) MarcarQi(cell, true);
        return true;
    }

    // Dia de chuva (Ambiente/Clima): molha toda a terra arada que estiver seca.
    // Devolve quantas células molhou.
    public int RegarTudoPelaChuva()
    {
        if (groundTilemap == null || wateredDirtTiles == null || wateredDirtTiles.Length == 0) return 0;
        int molhadas = 0;
        foreach (Vector3Int cell in groundTilemap.cellBounds.allPositionsWithin)
        {
            if (!IsCellDry(cell)) continue;
            groundTilemap.SetTile(cell, wateredDirtTiles[Mathf.Abs(cell.x * 31 + cell.y * 17) % wateredDirtTiles.Length]);
            molhadas++;
        }
        return molhadas;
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

    // ------------------------------------------------------------------
    // Estado salvo (EstadoMundo): terra arada/molhada e plantas.
    // ------------------------------------------------------------------

    public List<(Vector3Int celula, bool molhada, bool qi)> ListarSolo()
    {
        var lista = new List<(Vector3Int, bool, bool)>();
        if (groundTilemap == null) return lista;
        foreach (Vector3Int cell in groundTilemap.cellBounds.allPositionsWithin)
        {
            TileBase tile = groundTilemap.GetTile(cell);
            if (ContainsTile(wateredDirtTiles, tile)) lista.Add((cell, true, IsCellQi(cell)));
            else if (ContainsTile(dryDirtTiles, tile)) lista.Add((cell, false, false));
        }
        return lista;
    }

    public IEnumerable<Crop> ListarPlantas() => cropsByCell.Values;

    public void RestaurarCelula(Vector3Int cell, bool molhada, bool qi = false)
    {
        if (groundTilemap == null) return;
        TileBase[] tiles = molhada ? wateredDirtTiles : dryDirtTiles;
        if (tiles == null || tiles.Length == 0) return;
        groundTilemap.SetTile(cell, tiles[Mathf.Abs(cell.x * 31 + cell.y * 17) % tiles.Length]);
        LimparDecoracao(cell);   // a cena recria os enfeites ao carregar
        if (molhada && qi) MarcarQi(cell, true);
    }

    public void RestaurarPlanta(CropData dados, Vector3Int cell, int diasRegados, bool adubada = false, bool mutante = false)
    {
        if (groundTilemap == null || cropPrefab == null || dados == null || cropsByCell.ContainsKey(cell)) return;
        Crop planta = Instantiate(cropPrefab, GetCellCenterFixed(cell) + cropPositionOffset, Quaternion.identity, cropsParent);
        OrdenarPelaBase.Ajustar(planta.gameObject);
        planta.Initialize(dados, this, groundTilemap, cell);
        planta.Restaurar(diasRegados, adubada, mutante);
        cropsByCell.Add(cell, planta);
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
        OnAmanheceu?.Invoke(this);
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
