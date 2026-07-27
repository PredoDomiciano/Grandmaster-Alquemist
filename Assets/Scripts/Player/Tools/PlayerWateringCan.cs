using UnityEngine;
using UnityEngine.Tilemaps;

public class PlayerWateringCan : MonoBehaviour
{
    private Player player; 

    [Header("Configurações do Tilemap")]
    [SerializeField] private Tilemap groundTilemap;
    [SerializeField] private TileBase[] dirtTiles; 
    [SerializeField] private TileBase[] wateredDirtTiles;  

    private void Awake()
    {
        player = GetComponent<Player>();
    }

    public void UseWateringCanHit()
    {
        if (groundTilemap == null) return;

        Vector3Int cellPosition = groundTilemap.WorldToCell(player.attackPoint.position);
        cellPosition.z = 0; 

        TileBase clickedTile = groundTilemap.GetTile(cellPosition);

        if (clickedTile != null && IsDirtTile(clickedTile))
        {
            int randomIndex = Random.Range(0, wateredDirtTiles.Length);
            TileBase chosenWateredDirt = wateredDirtTiles[randomIndex];
            
            groundTilemap.SetTile(cellPosition, chosenWateredDirt);
        }
    }

    private bool IsDirtTile(TileBase tileToCheck)
    {
        foreach (TileBase dirt in dirtTiles)
        {
            if (tileToCheck == dirt)
            {
                return true; 
            }
        }
        return false; 
    }
}