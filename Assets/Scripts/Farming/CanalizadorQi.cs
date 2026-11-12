using UnityEngine;

// Canalizador de Qi (reino 5, Abertura de Meridianos): pilar de jade que fica
// na fazenda e, toda manhã, rega com água de Qi o 5x5 em volta dele (conta
// para as plantas espirituais), gastando 1 dia de carga.
//  - E perto dele: com Bateria de Qi na mochila, gasta 1 bateria (+7 dias);
//    sem bateria, passa 50 de Qi da jogadora por +1 dia.
//  - O cristal do topo brilha mais quanto mais carga tem.
// Criado na aba Criar (exige o reino 5); a carga fica no save (MovelSalvo.carga).
public class CanalizadorQi : MovelUsavel
{
    public const string NomeItem = "Movel_Canalizador";
    public const string NomeBateria = "Bateria_Qi";
    public const int CargaMaxima = 14;
    public const int CargaPorBateria = 7;
    public const int QiPorDia = 50;
    public const int Raio = 2;   // 5x5

    public int Carga { get; private set; }

    private SpriteRenderer brilho;

    protected override void Awake()
    {
        base.Awake();
        var go = new GameObject("Brilho do Cristal");
        go.transform.SetParent(transform, false);
        var sr = GetComponent<SpriteRenderer>();
        go.transform.localPosition = new Vector3(0f, sr.bounds.max.y - transform.position.y - 0.35f, 0f);
        brilho = go.AddComponent<SpriteRenderer>();
        brilho.sprite = CriarBrilho();
        brilho.sortingLayerID = sr.sortingLayerID;
        brilho.sortingOrder = sr.sortingOrder + 1;
        AtualizarBrilho();
    }

    private void OnEnable() { FarmManager.OnAmanheceu += Regar; }
    private void OnDisable() { FarmManager.OnAmanheceu -= Regar; }

    public void DefinirCarga(int carga)
    {
        Carga = Mathf.Clamp(carga, 0, CargaMaxima);
        AtualizarBrilho();
    }

    private void Regar(FarmManager fazenda)
    {
        if (Carga <= 0 || fazenda == null || fazenda.GroundTilemap == null) return;
        if (fazenda.gameObject.scene != gameObject.scene) return;
        // A célula desenhada sob a base (o WorldToCell sozinho pegava a vizinha
        // de cima e da direita, e o 5x5 saía torto).
        Vector3Int centro = PlayerActionArea.CelulaDesenhadaEm(fazenda.GroundTilemap, transform.position);
        centro.z = 0;
        for (int dx = -Raio; dx <= Raio; dx++)
            for (int dy = -Raio; dy <= Raio; dy++)
            {
                fazenda.TryWaterCell(centro + new Vector3Int(dx, dy, 0), true);
            }
        DefinirCarga(Carga - 1);
    }

    public override void Usar()
    {
        Vector3 cima = transform.position + new Vector3(0f, 2.2f, 0f);
        Color azul = new Color(0.55f, 0.8f, 1f);
        if (Carga >= CargaMaxima)
        {
            NumeroDano.MostrarTexto(cima, $"Carga cheia ({Carga} dias)", azul);
            return;
        }

        var mochila = FindAnyObjectByType<InventoryManager>();
        ItemData bateria = RegistroItens.Item(NomeBateria);
        if (mochila != null && bateria != null && mochila.Contar(bateria) > 0)
        {
            mochila.Remover(bateria, 1);
            DefinirCarga(Carga + CargaPorBateria);
            NumeroDano.MostrarTexto(cima, $"Bateria: {Carga} dias de Qi", azul);
            return;
        }

        var vida = FindAnyObjectByType<PlayerHealth>();
        if (vida != null && vida.UseQi(QiPorDia))
        {
            DefinirCarga(Carga + 1);
            NumeroDano.MostrarTexto(cima, $"-{QiPorDia} Qi: {Carga} dias de Qi", azul);
        }
        else
        {
            NumeroDano.MostrarTexto(cima, $"Precisa de Bateria de Qi ou {QiPorDia} de Qi ({Carga} dias)", TemaUI.VermelhoAviso);
        }
    }

    private void AtualizarBrilho()
    {
        if (brilho == null) return;
        float k = Carga / (float)CargaMaxima;
        brilho.enabled = Carga > 0;
        brilho.color = new Color(1f, 1f, 1f, 0.35f + 0.65f * k);
        brilho.transform.localScale = Vector3.one * (0.8f + 0.5f * k);
    }

    private void Update()
    {
        if (brilho != null && brilho.enabled)
        {
            // A ordem do pilar é ajustada depois de nascer (OrdenarPelaBase).
            brilho.sortingOrder = GetComponent<SpriteRenderer>().sortingOrder + 1;
            float k = 0.5f + 0.5f * Mathf.Sin(Time.time * 2.5f);
            brilho.transform.localRotation = Quaternion.Euler(0f, 0f, k * 8f);
        }
    }

    private static Sprite spriteBrilho;
    private static Sprite CriarBrilho()
    {
        if (spriteBrilho != null) return spriteBrilho;
        const int L = 16;
        var tex = new Texture2D(L, L) { filterMode = FilterMode.Point };
        var px = new Color32[L * L];
        for (int x = 0; x < L; x++)
            for (int y = 0; y < L; y++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(L / 2f, L / 2f)) / (L / 2f);
                if (d > 1f) continue;
                px[y * L + x] = new Color32(140, 200, 255, (byte)(Mathf.Clamp01(1f - d) * 170));
            }
        tex.SetPixels32(px);
        tex.Apply();
        return spriteBrilho = Sprite.Create(tex, new Rect(0, 0, L, L), new Vector2(0.5f, 0.5f), 16f);
    }

    // Moldura 5x5 mostrada ao posicionar (DecoracaoCasa).
    private static Sprite spriteArea;
    public static Sprite SpriteArea()
    {
        if (spriteArea != null) return spriteArea;
        int lado = 16 * (Raio * 2 + 1);
        var tex = new Texture2D(lado, lado) { filterMode = FilterMode.Point };
        var px = new Color32[lado * lado];
        for (int x = 0; x < lado; x++)
            for (int y = 0; y < lado; y++)
            {
                bool borda = x == 0 || y == 0 || x == lado - 1 || y == lado - 1;
                bool divisa = x % 16 == 0 || y % 16 == 0;
                px[y * lado + x] = borda ? new Color32(140, 200, 255, 200) : divisa ? new Color32(140, 200, 255, 60) : new Color32(90, 160, 255, 30);
            }
        tex.SetPixels32(px);
        tex.Apply();
        return spriteArea = Sprite.Create(tex, new Rect(0, 0, lado, lado), new Vector2(0.5f, 0.5f), 16f);
    }
}
