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
    private Sprite moldura1, moldura3;
    private InventoryManager inventario;
    private PlayerHealth vida;

    private void Awake()
    {
        area = GetComponent<PlayerActionArea>();
        enxada = GetComponent<PlayerHoe>();
        inventario = GetComponent<InventoryManager>();
        vida = GetComponent<PlayerHealth>();
        moldura1 = CriarMoldura(1);
        moldura3 = CriarMoldura(3);

        var go = new GameObject("Marcador de Alvo");
        marcador = go.AddComponent<SpriteRenderer>();
        marcador.sprite = moldura1;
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
        // Com a vara de pesca na mão o quadrado não serve para nada (e ficava na frente da pescaria).
        bool comVara = inventario != null && inventario.SelectedItem is ItemFerramenta vara && vara.tipo == TipoFerramenta.Pesca;
        if (area == null || fazenda == null || fazenda.GroundTilemap == null || comVara)
        {
            marcador.enabled = false;
            return;
        }

        var mapa = fazenda.GroundTilemap;
        Vector3Int celula = area.GetTargetCell(mapa);
        var tile = mapa.GetTile(celula);
        bool util = fazenda.IsCellDry(celula) || fazenda.IsCellWatered(celula) || (enxada != null && enxada.PodeArar(tile));

        // Regador com Qi: mostra os 3x3 que vão ser molhados, em azul.
        bool regaQi = inventario != null && inventario.SelectedItem is ItemFerramenta f &&
                      f.tipo == TipoFerramenta.Regador && PlayerWateringCan.PodeRegarComQi(vida) &&
                      TemTerraEmVolta(celula);
        marcador.sprite = regaQi ? moldura3 : moldura1;
        marcador.color = regaQi ? new Color(0.6f, 0.85f, 1f, 0.7f) : new Color(1f, 1f, 1f, 0.55f);

        marcador.enabled = util || regaQi;
        if (marcador.enabled)
        {
            marcador.transform.position = mapa.GetCellCenterWorld(celula);
        }
    }

    private bool TemTerraEmVolta(Vector3Int centro)
    {
        for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
            {
                var c = centro + new Vector3Int(dx, dy, 0);
                if (fazenda.IsCellDry(c) || fazenda.IsCellWatered(c)) return true;
            }
        return false;
    }

    private void OnDestroy()
    {
        if (marcador != null) Destroy(marcador.gameObject);
    }

    // Moldura de 16x16 por célula, com cantos marcados (estilo cursor de tile).
    // Com celulas = 3 vira a moldura 3x3 da rega por Qi (linhas finas entre as células).
    private static Sprite CriarMoldura(int celulas)
    {
        int lado = 16 * celulas;
        var tex = new Texture2D(lado, lado) { filterMode = FilterMode.Point };
        var px = new Color32[lado * lado];
        for (int x = 0; x < lado; x++)
            for (int y = 0; y < lado; y++)
            {
                bool borda = x == 0 || y == 0 || x == lado - 1 || y == lado - 1;
                bool canto = (x < 4 || x > lado - 5) && (y < 4 || y > lado - 5);
                bool divisa = celulas > 1 && (x % 16 == 0 || y % 16 == 0);
                px[y * lado + x] = borda ? (canto ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 120))
                    : divisa ? new Color32(255, 255, 255, 50) : new Color32(255, 255, 255, 18);
            }
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, lado, lado), new Vector2(0.5f, 0.5f), 16f);
    }
}
