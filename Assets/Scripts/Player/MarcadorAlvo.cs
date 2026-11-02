using UnityEngine;

// Mostra um quadradinho no tile que a enxada / regador / semente vão atingir.
// Como a jogadora nem sempre está no meio de um quadrado da grade, às vezes o
// alvo fica mais perto ou mais longe; com o marcador ela vê exatamente onde
// vai arar. Só aparece em grama arável ou terra arada.
public class MarcadorAlvo : MonoBehaviour
{
    private PlayerActionArea area;
    private PlayerHoe enxada;
    private FarmManager fazenda;
    private SpriteRenderer marcador;
    private float proximaBusca;

    private void Awake()
    {
        area = GetComponent<PlayerActionArea>();
        enxada = GetComponent<PlayerHoe>();

        var go = new GameObject("Marcador de Alvo");
        marcador = go.AddComponent<SpriteRenderer>();
        marcador.sprite = CriarMoldura();
        // Por cima de tudo (é só uma moldura transparente): olhando para cima,
        // o tile-alvo fica atrás do corpo da jogadora e precisa continuar visível.
        marcador.sortingOrder = 100;
        marcador.color = new Color(1f, 1f, 1f, 0.55f);
        marcador.enabled = false;
    }

    private void LateUpdate()
    {
        if (fazenda == null && Time.unscaledTime >= proximaBusca)
        {
            fazenda = FindAnyObjectByType<FarmManager>();
            proximaBusca = Time.unscaledTime + 1f;
        }
        if (area == null || fazenda == null || fazenda.GroundTilemap == null)
        {
            marcador.enabled = false;
            return;
        }

        var mapa = fazenda.GroundTilemap;
        Vector3Int celula = area.GetTargetCell(mapa);
        var tile = mapa.GetTile(celula);
        bool util = fazenda.IsCellDry(celula) || fazenda.IsCellWatered(celula) || (enxada != null && enxada.PodeArar(tile));

        marcador.enabled = util;
        if (util)
        {
            marcador.transform.position = mapa.GetCellCenterWorld(celula);
        }
    }

    private void OnDestroy()
    {
        if (marcador != null) Destroy(marcador.gameObject);
    }

    // Moldura de 16x16 com cantos marcados (estilo cursor de tile).
    private static Sprite CriarMoldura()
    {
        var tex = new Texture2D(16, 16) { filterMode = FilterMode.Point };
        var px = new Color32[256];
        for (int x = 0; x < 16; x++)
            for (int y = 0; y < 16; y++)
            {
                bool borda = x == 0 || y == 0 || x == 15 || y == 15;
                bool canto = (x < 4 || x > 11) && (y < 4 || y > 11);
                px[y * 16 + x] = borda ? (canto ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 120)) : new Color32(255, 255, 255, 18);
            }
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f);
    }
}
