using UnityEngine;
using System; // Necessário para a Action (Eventos da HUD)
using System.Collections;
using UnityEngine.SceneManagement; // Necessário para carregar a cena da fazenda

public class PlayerHealth : MonoBehaviour
{
    public Animator animator;

    [Header("Configurações de Vida")]
    public int maxHealth = 100;
    private int currentHealth;
    private bool isDead = false; 

    [Header("Configurações de Estamina (Energia)")]
    public int maxStamina = 270; 
    public int currentStamina;

    [Header("Configurações de Morte / Desmaio")]
    [SerializeField] private GameObject painelDesmaio; // Arraste o PainelDesmaio da HUD aqui!
    [SerializeField] private string nomeCenaFazenda = "FazendaPrincipal"; // Nome EXATO da sua cena principal
    [SerializeField] private float tempoEsperaDesmaio = 3f; // Tempo do texto na tela em segundos

    // EVENTO: Avisa o script da HUD para atualizar as barras sempre que os valores mudarem
    public event Action OnHealthOrStaminaChanged;

    private void Start()
    {
        currentHealth = maxHealth;
        currentStamina = maxStamina;
        
        // Atualiza a HUD assim que o jogo começa
        OnHealthOrStaminaChanged?.Invoke();
    }

    // --- SISTEMA DE VIDA ---

    public void TakeDamage(int damage)
    {
        if (isDead) return;

        if (GetComponent<Player>() != null)
            GetComponent<Player>().isAttacking = false;

        currentHealth -= damage;
        if (currentHealth < 0) currentHealth = 0;

        Debug.Log("Player tomou dano! Vida restante: " + currentHealth);

        // AVISADOR DA HUD: manda atualizar a barra de vida
        OnHealthOrStaminaChanged?.Invoke();

        if (currentHealth <= 0)
        {
            Die();
        }
        else
        {
            if (animator != null) animator.SetTrigger("Hurt");
        }
    }

    public void Heal(int amount)
    {
        if (isDead) return;

        currentHealth += amount;
        if (currentHealth > maxHealth) currentHealth = maxHealth;

        // AVISADOR DA HUD: manda atualizar a barra de vida ao curar
        OnHealthOrStaminaChanged?.Invoke();
    }

    // --- SISTEMA DE ESTAMINA ---

    public bool UseToolStamina(int amount)
    {
        if (currentStamina >= amount)
        {
            currentStamina -= amount;
            
            // AVISADOR DA HUD: manda atualizar a barra de estamina ao gastar
            OnHealthOrStaminaChanged?.Invoke();
            
            return true; 
        }
        else
        {
            Debug.Log("Personagem está exausto!");
            return false; 
        }
    }

    public void RestoreStamina(int amount)
    {
        currentStamina += amount;
        if (currentStamina > maxStamina) currentStamina = maxStamina;

        // AVISADOR DA HUD: manda atualizar a barra de estamina ao comer/descansar
        OnHealthOrStaminaChanged?.Invoke();
    }

    public void SleepAndStartNewDay()
    {
        currentStamina = maxStamina;
        currentHealth = maxHealth;

        // AVISADOR DA HUD
        OnHealthOrStaminaChanged?.Invoke();

        Debug.Log("Novo dia! Energia e vida restauradas.");
    }

    // --- FUNÇÕES QUE A HUD USA PARA LER AS PORCENTAGENS DA BARRA ---

    public float GetHealthNormalized()
    {
        return (float)currentHealth / maxHealth;
    }

    public float GetStaminaNormalized()
    {
        return (float)currentStamina / maxStamina;
    }

    public int GetCurrentHealth() => currentHealth;
    public int GetCurrentStamina() => currentStamina;

    // --- MORTE / DESMAIO ---

    private void Die()
    {
        if (isDead) return;
        isDead = true; 
        
        Debug.Log("Player desmaiou!");
        
        // Desativa ações e físicas do Player
        if (GetComponent<Player>() != null)
        {
            GetComponent<Player>().isDead = true; // Seta a trava de movimento do seu script Player
            GetComponent<Player>().DesativarControles(); // Desativa o Input System
        }
            
        if (GetComponent<Rigidbody2D>() != null)
            GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero; // Para o movimento imediatamente
            
        if (animator != null) animator.SetTrigger("Death");

        // Inicia a sequência de desmaio e troca de cena
        StartCoroutine(RotinaRenascer());
    }

    private IEnumerator RotinaRenascer()
    {
        // 1. Liga o texto de desmaio na tela
        if (painelDesmaio != null)
        {
            painelDesmaio.SetActive(true);
        }

        // 2. Espera os segundos configurados (ex: 3s)
        yield return new WaitForSeconds(tempoEsperaDesmaio);

        // 3. Avanca o relogio para 06:00 do dia seguinte no TimeManager
        if (TimeManager.Instance != null)
        {
            TimeManager.Instance.PassarParaProximoDia();
        }

        // 4. Carrega a cena da fazenda principal
        SceneManager.LoadScene(nomeCenaFazenda);
    }
}