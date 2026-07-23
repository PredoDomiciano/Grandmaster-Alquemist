using UnityEngine;

public class EnemyHealth : MonoBehaviour
{
    public Animator animator; // Arraste o Animator do Inimigo para cá no Inspector
    public int maxHealth = 100;
    private int currentHealth;

    private void Start()
    {
        currentHealth = maxHealth;
    }

    public void TakeDamage(int damage)
    {
        currentHealth -= damage;
        Debug.Log(gameObject.name + " tomou dano! Vida: " + currentHealth);

        if (currentHealth <= 0)
        {
            Die();
        }
        else
        {
            // O inimigo sobreviveu ao golpe, então toca a animação de dor!
            animator.SetTrigger("Hurt");
        }
    }

    private void Die()
    {
        Debug.Log(gameObject.name + " morreu!");

        animator.SetTrigger("Death");

        GetComponent<EnemyPathFinder>().enabled = false;
        GetComponent<EnemyAI>().enabled = false;

        // Desliga a simulação física! Isso impede a gravidade de puxar o corpo
        // e já desativa as colisões automaticamente.
        GetComponent<Rigidbody2D>().simulated = false;

        // Podemos manter esta linha por segurança, garantindo que o player não bata nele
        GetComponent<Collider2D>().enabled = false;

        this.enabled = false;
    }

    // Chame esta função no PRIMEIRO frame da animação Hurt usando um Animation Event
    public void StunEnemy()
    {
        GetComponent<EnemyPathFinder>().enabled = false;
    }

    // Chame esta função no ÚLTIMO frame da animação Hurt usando outro Animation Event
    public void RecoverEnemy()
    {
        GetComponent<EnemyPathFinder>().enabled = true;
    }
}