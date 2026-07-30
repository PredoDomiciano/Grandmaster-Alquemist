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

        if (!ContainsTile(grassTiles, currentTile))
        {
            return;
        }

        TileBase dirtTile =
            dirtTiles[Random.Range(0, dirtTiles.Length)];

        groundTilemap.SetTile(cell, dirtTile);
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

    private static bool ContainsTile(
        TileBase[] tiles,
        TileBase target)
    {
        if (target == null)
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
