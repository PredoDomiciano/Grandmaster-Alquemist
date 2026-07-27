using UnityEngine;
using UnityEngine.Tilemaps;

public class PlayerHoe : MonoBehaviour
{
    private Player player; 

    [Header("Configurações do Tilemap")]
    [SerializeField] private Tilemap groundTilemap;
    [SerializeField] private TileBase[] grassTiles; 
    [SerializeField] private TileBase[] dirtTiles;  

    private void Awake()
    {
        player = GetComponent<Player>();
    }

    public void UseHoeHit()
    {
        if (groundTilemap == null) return;

        Vector3Int cellPosition = groundTilemap.WorldToCell(player.attackPoint.position);
        cellPosition.z = 0; 

        TileBase clickedTile = groundTilemap.GetTile(cellPosition);

        if (clickedTile != null && IsGrassTile(clickedTile))
        {
            int randomIndex = Random.Range(0, dirtTiles.Length);
            TileBase chosenDirt = dirtTiles[randomIndex];
            
            groundTilemap.SetTile(cellPosition, chosenDirt);
        }
    }

    private bool IsGrassTile(TileBase tileToCheck)
    {
        foreach (TileBase grass in grassTiles)
        {
            if (tileToCheck == grass)
            {
                return true; 
            }
        }
        return false; 
    }
}