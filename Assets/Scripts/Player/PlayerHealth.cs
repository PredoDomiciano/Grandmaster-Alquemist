using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    public Animator animator;
    public int maxHealth = 100;
    private int currentHealth;

    private void Start()
    {
        currentHealth = maxHealth;
    }

    public void TakeDamage(int damage)
    {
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
        Debug.Log("Player morreu!");
        animator.SetTrigger("Death");
        // Desativa os controles para ela não andar morta
        GetComponent<Player>().enabled = false;
        GetComponent<Rigidbody2D>().simulated = false;
    }
}