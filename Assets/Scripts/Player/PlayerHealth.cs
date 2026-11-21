using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Player))]
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerHealth : MonoBehaviour
{
    [Header("Referências")]
    [SerializeField] private Animator animator;

    [Header("Vida")]
    [Min(1)]
    [SerializeField] private int maxHealth = 100;
    [SerializeField] private int currentHealth;

    [Header("Estamina Física")]
    [Min(1)]
    [SerializeField] private int maxStamina = 270;
    [SerializeField] private int currentStamina;

    [Header("Qi")]
    [Min(1)]
    [SerializeField] private int maxQi = 100;
    [SerializeField] private int currentQi;

    [Header("Toxicidade")]
    [Range(0, 100)]
    [SerializeField] private float toxicity;

    [Header("Desmaio")]
    [SerializeField] private GameObject blackoutPanel;
    [SerializeField] private string farmSceneName = "FazendaPrincipal";
    [Min(0f)]
    [SerializeField] private float blackoutDuration = 3f;
        [Tooltip("Tempo assistindo a animação de morte antes da tela escurecer")]
    [Min(0f)]
    [SerializeField] private float deathAnimationDelay = 1.2f;
    [Min(0f)]
    [SerializeField] private float fadeOutDuration = 1f;
    [Min(0f)]
    [SerializeField] private float fadeInDuration = 1f;

    private Player player;
    private Rigidbody2D rb;
    private int vidaBase = -1;   // máximos sem o bônus do cultivo
    private int qiBase = -1;
    private int estaminaBase = -1;

    public event Action OnVitalsChanged;

    public bool IsDead { get; private set; }
    public int MaxHealth => maxHealth;
    public int CurrentHealth => currentHealth;
    public int MaxStamina => maxStamina;
    public int CurrentStamina => currentStamina;
    public int MaxQi => maxQi;
    public int CurrentQi => currentQi;
    public float Toxicity => toxicity;

    // Escolas: invulnerável por um instante (Passo Relâmpago) e Corpo de Ferro.
    private float invulneravelAte, ferroAte;
    public bool CorpoDeFerro => Time.time < ferroAte;
    public event Action<int> OnGolpeRecebido;   // dano antes da redução (para devolver 30%)
    public void Invulneravel(float segundos) => invulneravelAte = Mathf.Max(invulneravelAte, Time.time + segundos);
    public void AtivarCorpoDeFerro(float segundos) => ferroAte = Time.time + segundos;

    private void Awake()
    {
        player = GetComponent<Player>();
        rb = GetComponent<Rigidbody2D>();

        if (animator == null)
        {
            animator = GetComponent<Animator>();
        }
    }

    private void Start()
    {
        if (currentHealth <= 0)
        {
            currentHealth = maxHealth;
        }

        if (currentStamina <= 0)
        {
            currentStamina = maxStamina;
        }

        if (currentQi <= 0)
        {
            currentQi = maxQi;
        }

        ClampValues();
        NotifyVitalsChanged();
    }

    private void OnValidate()
    {
        maxHealth = Mathf.Max(1, maxHealth);
        maxStamina = Mathf.Max(1, maxStamina);
        maxQi = Mathf.Max(1, maxQi);
        blackoutDuration = Mathf.Max(0f, blackoutDuration);
        ClampValues();
    }

    // Toxina com consequência: acima do limiar a jogadora fica "Intoxicada",
    // perde 1 de vida a cada 2 s e recupera estamina pela metade. No reino 4
    // (Forjamento de Ossos) o corpo aguenta mais: o limiar sobe de 75 para 90.
    private const float IntervaloToxina = 2f;
    private float relogioToxina;
    private bool avisouToxina;

    public float LimiarToxina => Cultivo.Reino >= 4 ? 90f : 75f;
    public bool Intoxicada => toxicity >= LimiarToxina;

    private void Update()
    {
        if (IsDead || Time.timeScale == 0f) return;
        if (!Intoxicada)
        {
            relogioToxina = 0f;
            if (toxicity < LimiarToxina - 10f) avisouToxina = false;
            return;
        }

        if (!avisouToxina)
        {
            avisouToxina = true;
            AvisoTela.Mostrar(Genero.G("Intoxicada", "Intoxicado"), "A toxina passou do limite: tome uma Pílula Purificadora ou durma.", TemaUI.VermelhoAviso, 3f);
        }

        relogioToxina += Time.deltaTime;
        if (relogioToxina >= IntervaloToxina)
        {
            relogioToxina -= IntervaloToxina;
            PerderVida(1);
        }
    }

    public void TakeDamage(int damage)
    {
        if (IsDead || damage <= 0)
        {
            return;
        }

        // Técnicas das escolas: Passo Relâmpago (invulnerável) e Corpo de Ferro
        // (metade do dano, sem interromper, devolve parte ao bicho).
        if (Time.time < invulneravelAte) return;
        if (Time.time < ferroAte)
        {
            OnGolpeRecebido?.Invoke(damage);
            damage = Mathf.Max(1, Mathf.RoundToInt(damage * 0.5f));
        }
        bool interromper = Time.time >= ferroAte;

        if (interromper) player.EndAction();
        currentHealth = Mathf.Max(0, currentHealth - damage);
        NotifyVitalsChanged();

        if (currentHealth <= 0)
        {
            Die();
            return;
        }

        if (animator != null && interromper)
        {
            animator.SetTrigger("Hurt");
        }
    }

    // Dano contínuo (veneno): tira vida sem interromper o que ela está
    // fazendo nem tocar a animação de dano a cada tique.
    public void PerderVida(int quanto)
    {
        if (IsDead || quanto <= 0) return;
        currentHealth = Mathf.Max(0, currentHealth - quanto);
        NotifyVitalsChanged();
        if (currentHealth <= 0) Die();
    }

    public void Heal(int amount)
    {
        if (IsDead || amount <= 0)
        {
            return;
        }

        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
        NotifyVitalsChanged();
    }

    public bool UseToolStamina(int amount)
    {
        if (IsDead || amount <= 0 || currentStamina < amount)
        {
            return false;
        }

        currentStamina -= amount;
        NotifyVitalsChanged();
        return true;
    }

    public bool UseQi(int amount)
    {
        if (IsDead || amount <= 0 || currentQi < amount)
        {
            return false;
        }

        currentQi -= amount;
        NotifyVitalsChanged();
        return true;
    }

    // Dreno de Qi (fogo-fátuo): tira até "amount" do Qi de uso, mesmo se não
    // houver tudo isso, e devolve quanto tirou de verdade.
    public int DrenarQi(int amount)
    {
        if (IsDead || amount <= 0 || currentQi <= 0)
        {
            return 0;
        }

        int tirado = Mathf.Min(amount, currentQi);
        currentQi -= tirado;
        NotifyVitalsChanged();
        return tirado;
    }

    public void RestoreStamina(int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        // Intoxicada: o corpo aproveita só metade do que recupera.
        if (Intoxicada) amount = Mathf.Max(1, amount / 2);
        currentStamina = Mathf.Min(maxStamina, currentStamina + amount);
        NotifyVitalsChanged();
    }

    public void RestoreQi(int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        currentQi = Mathf.Min(maxQi, currentQi + amount);
        NotifyVitalsChanged();
    }

    public void AddToxicity(float amount)
    {
        if (amount <= 0f)
        {
            return;
        }

        toxicity = Mathf.Clamp(toxicity + amount, 0f, 100f);
        NotifyVitalsChanged();
    }

    public void ReduceToxicity(float amount)
    {
        if (amount <= 0f)
        {
            return;
        }

        toxicity = Mathf.Clamp(toxicity - amount, 0f, 100f);
        NotifyVitalsChanged();
    }

    // Usado pelo Cultivo: o máximo de vida e de Qi = valor do Inspector x
    // poder do reino/camada. "curar" enche as duas barras (avanço de camada).
    // Multiplicadores do cultivo (poder do reino x Fundação) sobre os máximos
    // de base. A estamina só cresce com a Fundação (o minério do rompimento).
    public void AplicarBonusCultivo(float multVida, float multEstamina, float multQi, bool curar)
    {
        if (vidaBase < 0) vidaBase = maxHealth;
        if (estaminaBase < 0) estaminaBase = maxStamina;
        if (qiBase < 0) qiBase = maxQi;

        maxHealth = Mathf.RoundToInt(vidaBase * Mathf.Max(1f, multVida));
        maxStamina = Mathf.RoundToInt(estaminaBase * Mathf.Max(1f, multEstamina));
        maxQi = Mathf.RoundToInt(qiBase * Mathf.Max(1f, multQi));

        if (curar)
        {
            currentHealth = maxHealth;
            currentStamina = maxStamina;
            currentQi = maxQi;
        }

        ClampValues();
        NotifyVitalsChanged();
    }

    // Usado pelo EstadoMundo: volta vida/estamina/qi/toxicidade guardados
    // (entre cenas e no save). Valores <= 0 ficam como estão.
    public void RestaurarVitais(int vida, int estamina, int qi, float toxicidade)
    {
        if (vida > 0) currentHealth = Mathf.Min(vida, maxHealth);
        if (estamina > 0) currentStamina = Mathf.Min(estamina, maxStamina);
        if (qi > 0) currentQi = Mathf.Min(qi, maxQi);
        toxicity = Mathf.Max(0f, toxicidade);
        NotifyVitalsChanged();
    }

    public void SleepAndStartNewDay()
    {
        IsDead = false;
        Cultivo.ZerarFadiga();   // dormir descansa a mente para meditar
        currentHealth = maxHealth;
        currentStamina = maxStamina;
        currentQi = maxQi;

        // Ajuste este valor quando o sistema de toxicidade estiver balanceado.
        toxicity = Mathf.Max(0f, toxicity - 25f);

        player.SetDead(false);
        NotifyVitalsChanged();

        if (TimeManager.Instance != null)
        {
            TimeManager.Instance.PassarParaProximoDia();
        }
    }

    public float GetHealthNormalized()
    {
        return maxHealth <= 0 ? 0f : (float)currentHealth / maxHealth;
    }

    public float GetStaminaNormalized()
    {
        return maxStamina <= 0 ? 0f : (float)currentStamina / maxStamina;
    }

    public float GetQiNormalized()
    {
        return maxQi <= 0 ? 0f : (float)currentQi / maxQi;
    }

    private void Die()
    {
        if (IsDead)
        {
            return;
        }

        IsDead = true;
        player.SetDead(true);
        rb.linearVelocity = Vector2.zero;

        if (animator != null)
        {
            animator.SetTrigger("Death");
        }

        StartCoroutine(RespawnRoutine());
    }

       private IEnumerator RespawnRoutine()
    {
        // Deixa a animação de Death terminar antes de escurecer.
        yield return new WaitForSecondsRealtime(deathAnimationDelay);

        if (SceneFader.Instance == null)
        {
            // Fallback: comportamento antigo, sem fade.
            if (blackoutPanel != null)
            {
                blackoutPanel.SetActive(true);
            }

            yield return new WaitForSecondsRealtime(blackoutDuration);
            AplicarNovoDia();

            if (!string.IsNullOrWhiteSpace(farmSceneName))
            {
                SceneManager.LoadScene(farmSceneName);
            }

            yield break;
        }

        SceneFader.Instance.TransitionToScene(
            farmSceneName,
            fadeOutDuration,
            blackoutDuration,   // tempo segurando a tela preta
            fadeInDuration,
            AplicarNovoDia);    // roda com a tela já preta
    }

    // A jogadora acabou de desmaiar (o tutorial explica na fazenda, ao acordar).
    public static bool Desmaiou;

    private void AplicarNovoDia()
    {
        Desmaiou = true;
        AcordarEmCasa.Pedir();   // acorda dentro de casa, ao lado da cama
        if (GamePauseManager.Instance != null)
        {
            GamePauseManager.Instance.ClearAllPauses();
        }
        else
        {
            Time.timeScale = 1f;
        }

        if (TimeManager.Instance != null)
        {
            TimeManager.Instance.PassarParaProximoDia();
        }
        // A cena da fazenda que vai carregar lê o relógio da memória (EstadoMundo);
        // sem guardar agora, ela voltava para o mesmo dia e a morte não passava a noite.
        EstadoMundo.Capturar();
    }

    private void ClampValues()
    {
        currentHealth = Mathf.Clamp(currentHealth, 0, maxHealth);
        currentStamina = Mathf.Clamp(currentStamina, 0, maxStamina);
        currentQi = Mathf.Clamp(currentQi, 0, maxQi);
        toxicity = Mathf.Clamp(toxicity, 0f, 100f);
    }

    private void NotifyVitalsChanged()
    {
        OnVitalsChanged?.Invoke();
    }
}
