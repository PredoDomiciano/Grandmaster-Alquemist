using UnityEngine;
using System;

public class TimeManager : MonoBehaviour
{
    // O Singleton: Permite que qualquer outro script ache o relógio facilmente!
    public static TimeManager Instance; 

    [Header("Configurações de Tempo")]
    public float realSecondsPerGameMinute = 1f; // 1 segundo real = 1 minuto no jogo

    [Header("Relógio Atual")]
    public int minute = 0;
    public int hour = 6; // O jogo geralmente começa às 6 da manhã
    public int day = 1;

    private float timer = 0f;

    // --- OS EVENTOS (Gritos) ---
    public event Action OnMinuteChanged;
    public event Action OnHourChanged;
    public event Action OnDayChanged;

    private void Awake()
    {
        // Garante que só exista UM TimeManager na cena
        if (Instance == null)
        {
            Instance = this;
            // DontDestroyOnLoad(gameObject); // Descomente isso no futuro se quiser que o relógio não morra ao trocar de cena
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Update()
    {
        // O Time.deltaTime conta os segundos reais que se passaram
        timer += Time.deltaTime;

        // Quando o timer bater o nosso limite (1 segundo)...
        if (timer >= realSecondsPerGameMinute)
        {
            timer -= realSecondsPerGameMinute; // Reseta o timer, descontando o tempo usado
            minute++; // Aumenta 1 minuto no jogo
            OnMinuteChanged?.Invoke(); // Avisa a quem estiver ouvindo (ex: a UI do relógio)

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
        }
    }
}