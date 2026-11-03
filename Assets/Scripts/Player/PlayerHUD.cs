using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PlayerHUD : MonoBehaviour
{
    [Header("Jogador")]
    [SerializeField] private PlayerHealth playerHealth;

    [Header("Barras")]
    [SerializeField] private Slider healthSlider;
    [SerializeField] private Slider staminaSlider;
    [SerializeField] private Slider qiSlider;
    [SerializeField] private Slider toxicitySlider;

    [Header("Textos opcionais")]
    [SerializeField] private TextMeshProUGUI healthText;
    [SerializeField] private TextMeshProUGUI staminaText;
    [SerializeField] private TextMeshProUGUI qiText;
    [SerializeField] private TextMeshProUGUI toxicityText;

    // O HudCultivo copia a barra de estamina para fazer a de cultivo.
    public Slider BarraVida => healthSlider;
    public Slider BarraEstamina => staminaSlider;

    private void Awake()
    {
        if (playerHealth == null)
        {
            playerHealth = FindFirstObjectByType<PlayerHealth>();
        }
    }

    private void OnEnable()
    {
        Subscribe();
        UpdateHUD();
    }

    private void OnDisable()
    {
        Unsubscribe();
    }

    private void Subscribe()
    {
        if (playerHealth == null)
        {
            return;
        }

        playerHealth.OnVitalsChanged -= UpdateHUD;
        playerHealth.OnVitalsChanged += UpdateHUD;
    }

    private void Unsubscribe()
    {
        if (playerHealth != null)
        {
            playerHealth.OnVitalsChanged -= UpdateHUD;
        }
    }

    public void UpdateHUD()
    {
        if (playerHealth == null)
        {
            return;
        }

        if (healthSlider != null)
        {
            healthSlider.value = playerHealth.GetHealthNormalized();
        }

        if (staminaSlider != null)
        {
            staminaSlider.value = playerHealth.GetStaminaNormalized();
        }

        if (qiSlider != null)
        {
            qiSlider.value = playerHealth.GetQiNormalized();
        }

        if (toxicitySlider != null)
        {
            toxicitySlider.value = playerHealth.Toxicity / 100f;
        }

        if (healthText != null)
        {
            healthText.text =
                $"{playerHealth.CurrentHealth} / {playerHealth.MaxHealth}";
        }

        if (staminaText != null)
        {
            staminaText.text =
                $"{playerHealth.CurrentStamina} / {playerHealth.MaxStamina}";
        }

        if (qiText != null)
        {
            qiText.text =
                $"{playerHealth.CurrentQi} / {playerHealth.MaxQi}";
        }

        if (toxicityText != null)
        {
            toxicityText.text = $"{playerHealth.Toxicity:0}%";
        }
    }
}
