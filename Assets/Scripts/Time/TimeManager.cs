using UnityEngine;
using UnityEngine.Rendering.Universal; // Necessário para controlar a Light 2D
using System;

public class TimeManager : MonoBehaviour
{
    // O Singleton: Permite que qualquer outro script ache o relógio facilmente!
    public static TimeManager Instance; 

    [Header("Configurações de Luz 2D")]
    [SerializeField] private Light2D luzGlobal;
    [SerializeField] private Gradient corDoDia; // Gradiente de cores de 00:00 a 23:59

    [Header("Configurações de Tempo")]
    [Tooltip("Quanto tempo em segundos da vida real leva para passar 1 MINUTO no jogo")]
    public float realSecondsPerGameMinute = 0.7f; // Igual ao Stardew Valley: 0,7 s = 1 min no jogo (das 6h às 2h ≈ 14 min reais; 24h ≈ 16,8 min)

    [Header("Relógio Atual")]
    public int minute = 0;
    public int hour = 6; // O jogo começa às 06:00 da manhã
    public int day = 1;

    private float timer = 0f;

    // --- OS EVENTOS (Avisos) ---
    public event Action OnMinuteChanged;
    public event Action OnHourChanged;
    public event Action OnDayChanged;

    private void Awake()
    {
        // Garante que só exista UM TimeManager na cena
        if (Instance == null)
        {
            Instance = this;
            // DontDestroyOnLoad(gameObject); // Descomente se for usar troca de cenas
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        // Atualiza a cor da luz assim que o jogo inicia
        AtualizarLuz();
    }

    private void Update()
    {
        timer += Time.deltaTime;

        if (timer >= realSecondsPerGameMinute)
        {
            timer -= realSecondsPerGameMinute;
            minute++;

            // Lógica de virada de hora
            if (minute >= 60)
            {
                minute = 0;
                hour++;
                OnHourChanged?.Invoke();

                // Lógica de virada de dia
                if (hour >= 24)
                {
                    hour = 0;
                    day++;
                    OnDayChanged?.Invoke();
                }
            }

            // Avisa o minuto só depois da virada da hora (antes o relógio chegava a mostrar 21:60).
            OnMinuteChanged?.Invoke();

            // Atualiza a iluminação a cada minuto que passa
            AtualizarLuz();
        }
    }

    /// <summary>
    /// Transiciona suavemente a cor da iluminação global com base na hora e minuto atuais
    /// </summary>
    private void AtualizarLuz()
    {
        if (luzGlobal == null || corDoDia == null) return;

        // Converte a hora e minuto em uma porcentagem de 0 a 1 (00:00 = 0.0, 12:00 = 0.5, 23:59 = 1.0)
        float tempoTotalEmMinutos = (hour * 60f) + minute;
        float porcentagemDoDia = tempoTotalEmMinutos / 1440f; // 1440 é o total de minutos em 24h (24 * 60)

        // Aplica a cor do gradiente na luz 2D
        // Dia de chuva ao ar livre: a luz fica mais cinza e azulada (ver Ambiente/Clima).
        luzGlobal.color = corDoDia.Evaluate(porcentagemDoDia) * Clima.TintaLuz;
    }

    // Para o clima reaplicar a luz na hora em que a chuva começa ou para.
    public void AtualizarLuzAgora() => AtualizarLuz();

    /// <summary>
    /// Chama esta função quando o jogador dorme para avançar para as 06:00 do dia seguinte
    /// </summary>
    public void PassarParaProximoDia()
    {
        day++;
        hour = 6;
        minute = 0;
        timer = 0f;

        AtualizarLuz();

        OnHourChanged?.Invoke();
        OnDayChanged?.Invoke();
    }
}