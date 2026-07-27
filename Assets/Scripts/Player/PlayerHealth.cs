using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    public Animator animator;

    [Header("Configurações de Vida")]
    public int maxHealth = 100;
    private int currentHealth;
    
    // O "cadeado" para impedir que morra duas vezes
    private bool isDead = false; 

    [Header("Configurações de Estamina (Energia)")]
    public int maxStamina = 270; // 270 é o valor inicial do Stardew Valley!
    public int currentStamina;

    private void Start()
    {
        currentHealth = maxHealth;
        currentStamina = maxStamina;
    }

    // Função para tomar dano de monstros
    public void TakeDamage(int damage)
    {
        GetComponent<Player>().isAttacking = false;
        if (isDead) return;

        currentHealth -= damage;
        Debug.Log("Player tomou dano! Vida restante: " + currentHealth);

        if (currentHealth <= 0)
        {
            Die();
        }
        else
        {
            animator.SetTrigger("Hurt");
        }
    }

    // --------------------------------------------------------
    // SISTEMA DE ESTAMINA (TIPO STARDEW VALLEY)
    // --------------------------------------------------------

    /// <summary>
    /// Gasta estamina ao usar ferramentas. Retorna TRUE se conseguiu usar, FALSE se está exausto.
    /// </summary>
    public bool UseToolStamina(int amount)
    {
        if (currentStamina >= amount)
        {
            currentStamina -= amount;
            Debug.Log($"Ferramenta usada. Gastou {amount} de energia. Energia restante: {currentStamina}");
            return true; 
        }
        else
        {
            Debug.Log("Personagem está exausto! Vá dormir ou coma algo.");
            // Aqui você pode tocar a animação do personagem suando/cansado
            return false; 
        }
    }

    /// <summary>
    /// Chama essa função quando o personagem for dormir na cama para passar o dia.
    /// </summary>
    public void SleepAndStartNewDay()
    {
        currentStamina = maxStamina;
        // Se quiser que a vida recupere ao dormir também, descomente a linha abaixo:
        // currentHealth = maxHealth; 

        Debug.Log("Um novo dia começou! Energia totalmente restaurada.");
    }

    // --------------------------------------------------------
    
    private void Die()
    {
        isDead = true; 
        
        Debug.Log("Player morreu!");
        animator.SetTrigger("Death");
        
        if (GetComponent<Player>() != null)
            GetComponent<Player>().enabled = false;
            
        if (GetComponent<Rigidbody2D>() != null)
            GetComponent<Rigidbody2D>().simulated = false;
            
        if (GetComponent<Collider2D>() != null)
            GetComponent<Collider2D>().enabled = false;
    }
}