using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    public Animator animator;
    public int maxHealth = 100;
    private int currentHealth;
    
    // O "cadeado" para impedir que morra duas vezes
    private bool isDead = false; 

    private void Start()
    {
        currentHealth = maxHealth;
    }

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

    private void Die()
    {
        isDead = true; // Tranca o cadeado! A partir de agora, ela não toma mais dano.
        
        Debug.Log("Player morreu!");
        animator.SetTrigger("Death");
        
        // Desativa os controles para ela não andar morta
        if (GetComponent<Player>() != null)
            GetComponent<Player>().enabled = false;
            
        // Desativa a física e o colisor para o inimigo parar de enxergar ela e parar de bater
        if (GetComponent<Rigidbody2D>() != null)
            GetComponent<Rigidbody2D>().simulated = false;
            
        if (GetComponent<Collider2D>() != null)
            GetComponent<Collider2D>().enabled = false;
    }
}