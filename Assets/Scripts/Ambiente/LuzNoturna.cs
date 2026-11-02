using UnityEngine;
using UnityEngine.Rendering.Universal;

// Acende a Light 2D (postes, fogueira) quando anoitece no TimeManager
// e apaga de dia. Opcionalmente tremula, para fogo.
[RequireComponent(typeof(Light2D))]
public class LuzNoturna : MonoBehaviour
{
    [SerializeField] private float intensidadeNoite = 1f;

    [Tooltip("Hora (0-24) em que a luz começa a acender.")]
    [SerializeField] private float horaAcender = 17.5f;

    [Tooltip("Hora (0-24) em que a luz termina de apagar.")]
    [SerializeField] private float horaApagar = 6.5f;

    [Tooltip("Duração (em horas do jogo) do acender/apagar suave.")]
    [SerializeField] private float transicaoHoras = 1f;

    [Header("Tremulação (fogo)")]
    [SerializeField] private bool tremular;
    [SerializeField] private float forcaTremulacao = 0.15f;
    [SerializeField] private float velocidadeTremulacao = 6f;

    private Light2D luz;
    private float semente;

    public void Configurar(float intensidade, bool fogo)
    {
        intensidadeNoite = intensidade;
        tremular = fogo;
    }

    private void Awake()
    {
        luz = GetComponent<Light2D>();
        semente = Random.Range(0f, 100f);
    }

    private void Update()
    {
        float fator = CalcularFatorNoite();

        if (tremular)
        {
            float ruido = Mathf.PerlinNoise(semente, Time.time * velocidadeTremulacao) - 0.5f;
            fator *= 1f + ruido * 2f * forcaTremulacao;
        }

        luz.intensity = intensidadeNoite * fator;
    }

    private float CalcularFatorNoite()
    {
        if (TimeManager.Instance == null)
        {
            return 0f;
        }

        float hora = TimeManager.Instance.hour + TimeManager.Instance.minute / 60f;

        // Entardecer: vai de 0 a 1 entre horaAcender e horaAcender + transição.
        if (hora >= horaAcender)
        {
            return Mathf.Clamp01((hora - horaAcender) / transicaoHoras);
        }

        // Amanhecer: vai de 1 a 0 entre horaApagar - transição e horaApagar.
        if (hora < horaApagar)
        {
            return Mathf.Clamp01((horaApagar - hora) / transicaoHoras);
        }

        return 0f;
    }
}
