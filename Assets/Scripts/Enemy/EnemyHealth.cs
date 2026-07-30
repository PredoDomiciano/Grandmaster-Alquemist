using UnityEngine;

[RequireComponent(typeof(EnemyAI))]
[RequireComponent(typeof(EnemyPathFinder))]
[RequireComponent(typeof(Rigidbody2D))]
public class EnemyHealth : MonoBehaviour
{
    [Header("Vida")]
    [Min(1)]
    [SerializeField] private int maxHealth = 100;
    [SerializeField] private int currentHealth;

    [Header("Referências")]
    [SerializeField] private Animator animator;

    private EnemyAI enemyAI;
    private EnemyPathFinder movement;
    private Rigidbody2D rb;
    private Collider2D[] allColliders;

    public bool IsDead { get; private set; }
    public int CurrentHealth => currentHealth;
    public int MaxHealth => maxHealth;

    private void Awake()
    {
        enemyAI = GetComponent<EnemyAI>();
        movement = GetComponent<EnemyPathFinder>();
        rb = GetComponent<Rigidbody2D>();
        allColliders = GetComponentsInChildren<Collider2D>();

        if (animator == null)
        {
            animator = GetComponent<Animator>();
        }
    }

    private void Start()
    {
        currentHealth = maxHealth;
    }

    public void TakeDamage(int damage)
    {
        if (IsDead || damage <= 0)
        {
            return;
        }

        currentHealth = Mathf.Max(
            0,
            currentHealth - damage
        );

        if (currentHealth <= 0)
        {
            Die();
            return;
        }

        if (animator != null)
        {
            animator.SetTrigger("Hurt");
        }
    }

    private void Die()
    {
        if (IsDead)
        {
            return;
        }

        IsDead = true;
        enemyAI.SetDead();
        movement.Stop();
        movement.enabled = false;
        rb.linearVelocity = Vector2.zero;
        rb.simulated = false;

        foreach (Collider2D currentCollider in allColliders)
        {
            if (currentCollider != null)
            {
                currentCollider.enabled = false;
            }
        }

        if (animator != null)
        {
            animator.SetTrigger("Death");
        }
        else
        {
            Destroy(gameObject);
        }
    }

    // Chame no primeiro frame da animação Hurt.
    public void StunEnemy()
    {
        if (!IsDead)
        {
            enemyAI.SetStunned(true);
            movement.enabled = false;
        }
    }

    // Chame no último frame da animação Hurt.
    public void RecoverEnemy()
    {
        if (!IsDead)
        {
            movement.enabled = true;
            enemyAI.SetStunned(false);
        }
    }

    // Chame no último frame da animação Death.
    public void DestroyAfterDeath()
    {
        Destroy(gameObject);
    }
}
