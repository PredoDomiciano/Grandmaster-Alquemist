using UnityEngine;
using UnityEngine.Tilemaps;

public class PlayerWateringCan : MonoBehaviour
{
    [Header("Área compartilhada")]
    [SerializeField] private PlayerActionArea actionArea;

    [Header("Tilemap")]
    [SerializeField] private Tilemap groundTilemap;
    [SerializeField] private TileBase[] dirtTiles;
    [SerializeField] private TileBase[] wateredDirtTiles;

    private void Awake()
    {
        ResolveReferences();
    }

    // Animation Event no frame exato do impacto.
    public void UseWateringCanHit()
    {
        if (!ResolveReferences() ||
            groundTilemap == null ||
            dirtTiles == null ||
            dirtTiles.Length == 0 ||
            wateredDirtTiles == null ||
            wateredDirtTiles.Length == 0)
        {
            return;
        }

        Vector3Int cell =
            actionArea.GetTargetCell(groundTilemap);

        TileBase currentTile =
            groundTilemap.GetTile(cell);

        if (!ContainsTile(dirtTiles, currentTile))
        {
            return;
        }

        TileBase wateredTile =
            wateredDirtTiles[
                Random.Range(0, wateredDirtTiles.Length)
            ];

        groundTilemap.SetTile(cell, wateredTile);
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
            "PlayerWateringCan: PlayerActionArea não configurado.",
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
