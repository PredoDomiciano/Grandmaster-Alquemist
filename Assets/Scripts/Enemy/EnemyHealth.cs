using System;
using UnityEngine;

// Vida de qualquer inimigo. Serve à toupeira antiga (EnemyAI + Animator, com
// os Animation Events) e aos inimigos novos da masmorra (InimigoBase), que
// ouvem OnFerido/OnMorreu e cuidam da própria animação.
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

    // Enquanto true, golpes não tiram vida (escorpião enterrado, lobo virando névoa).
    [HideInInspector] public bool Invulneravel;
    public int CurrentHealth => currentHealth;
    public int MaxHealth => maxHealth;

    // Dano recebido (já descontado) e morte. Quem ouve a morte decide quando
    // destruir o objeto; sem ninguém ouvindo, vale o Animator/Destroy antigo.
    public event Action<int> OnFerido;
    public event Action OnMorreu;
    // Golpe que bateu enquanto estava Invulneravel (carapaça do caranguejo
    // mostra a faísca de bloqueio).
    public event Action<int> OnBloqueado;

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

    // Usado pela masmorra logo depois de criar o inimigo (antes do Start):
    // andares mais fundos e chefes têm mais vida.
    public void MultiplicarVida(float fator)
    {
        maxHealth = Mathf.Max(1, Mathf.RoundToInt(maxHealth * fator));
        currentHealth = maxHealth;
    }

    // Usado pelo morcego (mergulho que rouba vida).
    public void Curar(int quanto)
    {
        if (IsDead || quanto <= 0) return;
        currentHealth = Mathf.Min(maxHealth, currentHealth + quanto);
    }

    public void TakeDamage(int damage)
    {
        if (IsDead || damage <= 0)
        {
            return;
        }
        if (Invulneravel)
        {
            OnBloqueado?.Invoke(damage);
            return;
        }

        currentHealth = Mathf.Max(
            0,
            currentHealth - damage
        );

        OnFerido?.Invoke(damage);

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
        if (enemyAI != null) enemyAI.SetDead();
        if (movement != null)
        {
            movement.Stop();
            movement.enabled = false;
        }
        rb.linearVelocity = Vector2.zero;
        rb.simulated = false;

        foreach (Collider2D currentCollider in allColliders)
        {
            if (currentCollider != null)
            {
                currentCollider.enabled = false;
            }
        }

        if (OnMorreu != null)
        {
            OnMorreu.Invoke();
        }
        else if (animator != null)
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
        if (!IsDead && enemyAI != null)
        {
            enemyAI.SetStunned(true);
            if (movement != null) movement.enabled = false;
        }
    }

    // Chame no último frame da animação Hurt.
    public void RecoverEnemy()
    {
        if (!IsDead && enemyAI != null)
        {
            if (movement != null) movement.enabled = true;
            enemyAI.SetStunned(false);
        }
    }

    // Chame no último frame da animação Death.
    public void DestroyAfterDeath()
    {
        Destroy(gameObject);
    }
}
