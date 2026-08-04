using UnityEngine.Tilemaps;

public static class ToolTileUtility
{
    public static bool ContainsTile(TileBase[] tiles, TileBase target)
    {
        if (target == null || tiles == null)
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
