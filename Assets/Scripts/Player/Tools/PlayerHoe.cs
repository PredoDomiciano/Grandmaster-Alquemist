using UnityEngine;
using UnityEngine.Tilemaps;

public class PlayerHoe : MonoBehaviour
{
    [Header("Área compartilhada")]
    [SerializeField] private PlayerActionArea actionArea;

    [Header("Tilemap")]
    [SerializeField] private Tilemap groundTilemap;
    [SerializeField] private TileBase[] grassTiles;
    [SerializeField] private TileBase[] dirtTiles;

    private void Awake()
    {
        ResolveReferences();
    }

    // Animation Event no frame exato do impacto.
    public void UseHoeHit()
    {
        Sons.Tocar("ferr_enxada", 0.8f); // a enxada sempre bate no chão
        if (!ResolveReferences() ||
            groundTilemap == null ||
            grassTiles == null ||
            grassTiles.Length == 0 ||
            dirtTiles == null ||
            dirtTiles.Length == 0)
        {
            return;
        }

        Vector3Int cell =
            actionArea.GetTargetCell(groundTilemap);

        TileBase currentTile =
            groundTilemap.GetTile(cell);

        if (!ToolTileUtility.ContainsTile(grassTiles, currentTile))
        {
            return;
        }

        // A terra arada vem do FarmManager (mesma lista que o regador e as
        // plantas usam); a lista local só serve se não houver FarmManager.
        FarmManager fazenda = FindAnyObjectByType<FarmManager>();
        if (fazenda != null && fazenda.GroundTilemap == groundTilemap && fazenda.TillCell(cell))
        {
            return;
        }

        TileBase dirtTile =
            dirtTiles[Random.Range(0, dirtTiles.Length)];

        groundTilemap.SetTile(cell, dirtTile);
    }

    // Usado pelo marcador de alvo: este tile pode ser arado?
    public bool PodeArar(TileBase tile)
    {
        return ToolTileUtility.ContainsTile(grassTiles, tile);
    }

    private bool ResolveReferences()
    {
        if (actionArea == null)
        {
            actionArea = GetComponent<PlayerActionArea>();
        }

        if (actionArea != null)
        {
            return true;
        }

        Debug.LogWarning(
            "PlayerHoe: PlayerActionArea não configurado.",
            gameObject
        );

        return false;
    }
}
