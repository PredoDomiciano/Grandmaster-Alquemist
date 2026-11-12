using UnityEngine;

[CreateAssetMenu(
    fileName = "New Crop",
    menuName = "Grandmaster Alchemist/Farming/Crop"
)]
public class CropData : ScriptableObject
{
    [Header("Identificação")]
    [SerializeField] private string cropName = "Nova Planta";

    [Header("Itens do Inventário")]
    [Tooltip("Item consumido quando a planta é plantada.")]
    [SerializeField] private ItemData seedItem;

    [Tooltip("Item recebido quando a planta madura é colhida.")]
    [SerializeField] private ItemData harvestedItem;

    [Header("Sprites das Fases")]
    [SerializeField] private Sprite seedSprite;
    [SerializeField] private Sprite youngSprite;
    [SerializeField] private Sprite matureSprite;

    [Header("Crescimento")]
    [Tooltip("Quantidade de dias regados necessária para virar planta jovem.")]
    [Min(1)]
    [SerializeField] private int wateredDaysToYoung = 1;

    [Tooltip("Quantidade TOTAL de dias regados necessária para ficar madura.")]
    [Min(2)]
    [SerializeField] private int wateredDaysToMature = 3;

    [Header("Colheita")]
    [Min(1)]
    [SerializeField] private int minimumHarvestAmount = 1;

    [Min(1)]
    [SerializeField] private int maximumHarvestAmount = 2;

    [Header("Cultivo (reinos)")]
    [Tooltip("Planta espiritual: só conta o dia se a terra foi molhada com água de Qi (reino 1).")]
    [SerializeField] private bool espiritual;

    [Tooltip("Colheita da versão mutante (planta adubada com Essência de Sangue, reino 2).")]
    [SerializeField] private ItemData colheitaMutante;

    public bool Espiritual => espiritual;
    public ItemData ColheitaMutante => colheitaMutante;
    public string CropName => cropName;
    public ItemData SeedItem => seedItem;
    public ItemData HarvestedItem => harvestedItem;
    public Sprite SeedSprite => seedSprite;
    public Sprite YoungSprite => youngSprite;
    public Sprite MatureSprite => matureSprite;
    public int WateredDaysToYoung => wateredDaysToYoung;
    public int WateredDaysToMature => wateredDaysToMature;
    public int MinimumHarvestAmount => minimumHarvestAmount;
    public int MaximumHarvestAmount => maximumHarvestAmount;

    private void OnValidate()
    {
        wateredDaysToYoung = Mathf.Max(1, wateredDaysToYoung);
        wateredDaysToMature = Mathf.Max(
            wateredDaysToYoung + 1,
            wateredDaysToMature
        );

        minimumHarvestAmount = Mathf.Max(1, minimumHarvestAmount);
        maximumHarvestAmount = Mathf.Max(
            minimumHarvestAmount,
            maximumHarvestAmount
        );
    }
}
