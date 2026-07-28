using UnityEngine;
using TMPro;

public class TimeHUD : MonoBehaviour
{
    [Header("Elementos de Texto")]
    [SerializeField] private TextMeshProUGUI textoRelogio;
    [SerializeField] private TextMeshProUGUI textoDia;

    private void Start()
    {
        // Se inscreve nos eventos no Start, garantindo que o TimeManager.Instance já exista!
        IncreverNosEventos();
        
        // Força a primeira atualização na tela logo ao iniciar
        AtualizarRelogio();
    }

    private void OnEnable()
    {
        // Caso o Canvas seja desativado e reativado em tempo de execução
        IncreverNosEventos();
    }

    private void OnDisable()
    {
        // Desinscreve para evitar leaks de memória
        if (TimeManager.Instance != null)
        {
            TimeManager.Instance.OnMinuteChanged -= AtualizarRelogio;
            TimeManager.Instance.OnDayChanged -= AtualizarRelogio;
        }
    }

    private void IncreverNosEventos()
    {
        if (TimeManager.Instance != null)
        {
            // Garante que não vai inscrever duas vezes
            TimeManager.Instance.OnMinuteChanged -= AtualizarRelogio;
            TimeManager.Instance.OnDayChanged -= AtualizarRelogio;

            TimeManager.Instance.OnMinuteChanged += AtualizarRelogio;
            TimeManager.Instance.OnDayChanged += AtualizarRelogio;
        }
    }

    public void AtualizarRelogio()
    {
        if (TimeManager.Instance == null) return;

        // Formata as horas e minutos com dois dígitos (ex: 06:05)
        if (textoRelogio != null)
        {
            textoRelogio.text = $"{TimeManager.Instance.hour:D2}:{TimeManager.Instance.minute:D2}";
        }

        if (textoDia != null)
        {
            textoDia.text = $"Dia {TimeManager.Instance.day}";
        }
    }
}