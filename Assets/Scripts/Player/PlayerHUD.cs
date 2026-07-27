using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PlayerHUD : MonoBehaviour
{
    [Header("Referência do Jogador")]
    [SerializeField] private PlayerHealth playerHealth;

    [Header("Barras da HUD (UI Slider)")]
    [SerializeField] private Slider sliderVida;
    [SerializeField] private Slider sliderEstamina;

    [Header("Textos Opcionais (TMPro)")]
    [SerializeField] private TextMeshProUGUI textoVida;
    [SerializeField] private TextMeshProUGUI textoEstamina;

    private void OnEnable()
    {
        IncreverEvento();
    }

    private void OnDisable()
    {
        if (playerHealth != null)
        {
            playerHealth.OnHealthOrStaminaChanged -= AtualizarHUD;
        }
    }

    private void Start()
    {
        if (playerHealth == null)
        {
            playerHealth = FindFirstObjectByType<PlayerHealth>();
            IncreverEvento();
        }

        AtualizarHUD();
    }

    private void IncreverEvento()
    {
        if (playerHealth != null)
        {
            // Remove antes de adicionar para evitar duplicar a chamada do evento
            playerHealth.OnHealthOrStaminaChanged -= AtualizarHUD;
            playerHealth.OnHealthOrStaminaChanged += AtualizarHUD;
        }
    }

    public void AtualizarHUD()
    {
        if (playerHealth == null) return;

        // Atualiza a barra de Vida (valor entre 0 e 1)
        if (sliderVida != null)
        {
            sliderVida.value = playerHealth.GetHealthNormalized();
        }

        // Atualiza a barra de Estamina (valor entre 0 e 1)
        if (sliderEstamina != null)
        {
            sliderEstamina.value = playerHealth.GetStaminaNormalized();
        }

        // Atualiza os textos numerados (caso existam no Inspector)
        if (textoVida != null)
        {
            textoVida.text = $"{playerHealth.GetCurrentHealth()} / {playerHealth.maxHealth}";
        }

        if (textoEstamina != null)
        {
            textoEstamina.text = $"{playerHealth.GetCurrentStamina()} / {playerHealth.maxStamina}";
        }
    }
}