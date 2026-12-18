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
        Sons.Tocar("ferr_regador", 0.6f);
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

        // O FarmManager decide o que é terra seca e qual tile molhado usar.
        FarmManager fazenda = FindAnyObjectByType<FarmManager>();
        if (fazenda != null && fazenda.GroundTilemap == groundTilemap)
        {
            Regar(fazenda, cell);
            return;
        }

        TileBase currentTile =
            groundTilemap.GetTile(cell);

        if (!ToolTileUtility.ContainsTile(dirtTiles, currentTile))
        {
            return;
        }

        TileBase wateredTile =
            wateredDirtTiles[
                Random.Range(0, wateredDirtTiles.Length)
            ];

        groundTilemap.SetTile(cell, wateredTile);
    }

    // Reino 1 (rega por Qi): quem cultiva e tem Qi molha 3x3 em volta do alvo
    // com água de Qi (as plantas espirituais só crescem com ela). Sem Qi, molha
    // só a célula alvo com água comum, como antes.
    public const int CustoQi = 6;

    public static bool PodeRegarComQi(PlayerHealth vida) =>
        Cultivo.Cultivador && vida != null && vida.CurrentQi >= CustoQi;

    private void Regar(FarmManager fazenda, Vector3Int alvo)
    {
        PlayerHealth vida = GetComponentInParent<PlayerHealth>();
        if (PodeRegarComQi(vida))
        {
            int molhadas = 0;
            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                {
                    if (fazenda.TryWaterCell(alvo + new Vector3Int(dx, dy, 0), true)) molhadas++;
                }
            if (molhadas > 0)
            {
                vida.UseQi(CustoQi);
                return;
            }
        }

        fazenda.TryWaterCell(alvo);
        Crop planta = fazenda.PlantaEm(alvo);
        if (planta != null && planta.Data != null && planta.Data.Espiritual && !fazenda.IsCellQi(alvo))
        {
            NumeroDano.DicaJogadora(Cultivo.Cultivador ? "Falta Qi: planta espiritual precisa de água de Qi" : "Planta espiritual: precisa de água de Qi", new Color(0.55f, 0.8f, 1f));
        }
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
}
