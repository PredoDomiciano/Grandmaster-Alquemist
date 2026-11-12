using UnityEngine;
using UnityEngine.Tilemaps;

[RequireComponent(typeof(SpriteRenderer))]
public class Crop : MonoBehaviour
{
    public enum GrowthStage
    {
        Seed,
        Young,
        Mature
    }

    private CropData cropData;
    private FarmManager farmManager;
    private Tilemap groundTilemap;
    private Vector3Int cellPosition;
    private SpriteRenderer spriteRenderer;

    private int wateredGrowthDays;
    private GrowthStage currentStage;

    // Reino 2: adubo de Essência de Sangue e mutação.
    public const float ChanceMutacao = 0.15f;
    private bool adubada, adubadaHoje, mutante;
    private SpriteRenderer aura;

    public bool Adubada => adubada;
    public bool AdubadaHoje => adubadaHoje;
    public bool Mutante => mutante;
    public CropData Data => cropData;
    public Vector3Int CellPosition => cellPosition;
    public GrowthStage CurrentStage => currentStage;
    public bool IsMature => currentStage == GrowthStage.Mature;
    public int WateredGrowthDays => wateredGrowthDays;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    public void Initialize(
        CropData data,
        FarmManager manager,
        Tilemap tilemap,
        Vector3Int cell)
    {
        cropData = data;
        farmManager = manager;
        groundTilemap = tilemap;
        cellPosition = cell;
        wateredGrowthDays = 0;
        currentStage = GrowthStage.Seed;

        UpdateVisual();
    }

    // Usado pelo EstadoMundo ao voltar para a fazenda ou carregar o save.
    public void Restaurar(int diasRegados, bool foiAdubada = false, bool eraMutante = false)
    {
        wateredGrowthDays = Mathf.Max(0, diasRegados);
        adubada = foiAdubada;
        mutante = eraMutante && cropData != null && cropData.ColheitaMutante != null;
        UpdateGrowthStage();
    }

    // Essência de Sangue: a planta pula 1 dia (uma vez por dia) e fica com
    // chance de mutar quando amadurecer. Devolve false se não deu para adubar.
    public bool Adubar()
    {
        if (cropData == null || IsMature || adubadaHoje) return false;
        adubadaHoje = true;
        adubada = true;
        wateredGrowthDays++;
        UpdateGrowthStage();
        if (IsMature) TentarMutar();
        return true;
    }

    private void TentarMutar()
    {
        if (!adubada || mutante || cropData.ColheitaMutante == null) return;
        if (Random.value < ChanceMutacao)
        {
            mutante = true;
            AtualizarAura();
        }
    }

    // A colheita sai da versão mutante (mesma quantidade).
    public ItemData ItemColhido => mutante && cropData.ColheitaMutante != null ? cropData.ColheitaMutante : cropData.HarvestedItem;

    public void ProcessNewDay()
    {
        if (cropData == null ||
            farmManager == null ||
            groundTilemap == null ||
            IsMature)
        {
            return;
        }

        adubadaHoje = false;
        bool wasWatered = farmManager.IsCellWatered(cellPosition);
        // Planta espiritual: água comum não basta, precisa da água de Qi.
        if (cropData.Espiritual && !farmManager.IsCellQi(cellPosition))
        {
            wasWatered = false;
        }

        if (wasWatered)
        {
            wateredGrowthDays++;
            UpdateGrowthStage();
            if (IsMature) TentarMutar();
        }

        farmManager.ResetCellToDry(cellPosition);
    }

    public int RollHarvestAmount()
    {
        if (cropData == null || !IsMature)
        {
            return 0;
        }

        return Random.Range(
            cropData.MinimumHarvestAmount,
            cropData.MaximumHarvestAmount + 1
        );
    }

    public void RemoveAfterHarvest()
    {
        if (farmManager != null)
        {
            farmManager.UnregisterCrop(this);
        }

        Destroy(gameObject);
    }

    private void UpdateGrowthStage()
    {
        if (wateredGrowthDays >= cropData.WateredDaysToMature)
        {
            currentStage = GrowthStage.Mature;
        }
        else if (wateredGrowthDays >= cropData.WateredDaysToYoung)
        {
            currentStage = GrowthStage.Young;
        }
        else
        {
            currentStage = GrowthStage.Seed;
        }

        UpdateVisual();
    }

    private void UpdateVisual()
    {
        if (spriteRenderer == null || cropData == null)
        {
            return;
        }

        switch (currentStage)
        {
            case GrowthStage.Seed:
                spriteRenderer.sprite = cropData.SeedSprite;
                break;

            case GrowthStage.Young:
                spriteRenderer.sprite = cropData.YoungSprite;
                break;

            case GrowthStage.Mature:
                spriteRenderer.sprite = cropData.MatureSprite;
                break;
        }
        AtualizarAura();
    }

    // Aura vermelha e roxa pulsando em volta da planta mutante.
    private static Sprite spriteAura;
    private void AtualizarAura()
    {
        if (!mutante || !IsMature)
        {
            if (aura != null) aura.enabled = false;
            if (spriteRenderer != null) spriteRenderer.color = Color.white;
            return;
        }
        // A própria planta fica levemente rosada (a aura sozinha sumia no meio
        // da plantação).
        spriteRenderer.color = new Color(1f, 0.8f, 0.92f);
        if (aura == null)
        {
            var go = new GameObject("Aura Mutante");
            go.transform.SetParent(transform, false);
            aura = go.AddComponent<SpriteRenderer>();
            aura.sprite = spriteAura != null ? spriteAura : (spriteAura = CriarAura());
            aura.sortingLayerID = spriteRenderer.sortingLayerID;
            // Na frente da planta: o anel tem o miolo vazio e não a cobre. Atrás,
            // as plantas vizinhas escondiam a aura.
            aura.sortingOrder = spriteRenderer.sortingOrder + 1;
            go.AddComponent<PulsarAura>();
        }
        aura.enabled = true;
        // A aura fica em volta do meio do desenho da planta.
        aura.transform.localPosition = new Vector3(0f, spriteRenderer.sprite != null ? spriteRenderer.sprite.bounds.center.y : 0.3f, 0f);
    }

    private static Sprite CriarAura()
    {
        const int L = 24;
        var tex = new Texture2D(L, L) { filterMode = FilterMode.Point };
        var px = new Color32[L * L];
        for (int x = 0; x < L; x++)
            for (int y = 0; y < L; y++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(L / 2f, L / 2f)) / (L / 2f);
                if (d > 1f) continue;
                // Anel mais forte por fora, miolo vazio: não cobre a planta.
                float a = Mathf.Clamp01(1f - Mathf.Abs(d - 0.75f) / 0.3f);
                bool roxo = ((x + y) / 3) % 2 == 0;
                px[y * L + x] = roxo ? new Color32(170, 70, 200, (byte)(a * 170)) : new Color32(220, 50, 60, (byte)(a * 180));
            }
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, L, L), new Vector2(0.5f, 0.5f), 16f);
    }

    private class PulsarAura : MonoBehaviour
    {
        private SpriteRenderer sr;
        private void Awake() { sr = GetComponent<SpriteRenderer>(); }
        private void Update()
        {
            float k = 0.5f + 0.5f * Mathf.Sin(Time.time * 3f);
            transform.localScale = Vector3.one * (0.95f + 0.1f * k);
            sr.color = new Color(1f, 1f, 1f, 0.6f + 0.4f * k);
        }
    }
}
