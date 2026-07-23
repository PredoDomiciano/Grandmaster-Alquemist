using UnityEngine;
using UnityEngine.InputSystem; // <-- Precisamos importar a biblioteca do Novo Input System

public class PlayerCombat : MonoBehaviour
{
    public Animator animator;
    
    public Transform attackPoint;
    public float attackRange = 0.5f;
    public LayerMask enemyLayers;
    public int attackDamage = 40;

    private void Update()
    {
        // Verifica se o mouse está conectado e se o botão esquerdo foi clicado neste frame
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            ComecarAtaque();
        }
    }

    private void ComecarAtaque()
    {
        animator.SetTrigger("Attack");
    }

    public void Attack()
    {
        // ADICIONE ESTA LINHA AQUI:
        Debug.Log("A função Attack() foi chamada pela animação!"); 

        Collider2D[] hitEnemies = Physics2D.OverlapCircleAll(attackPoint.position, attackRange, enemyLayers);

        foreach(Collider2D enemy in hitEnemies)
        {
            Debug.Log("Acertamos o " + enemy.name);
            EnemyHealth enemyHealth = enemy.GetComponent<EnemyHealth>();
            if (enemyHealth != null)
            {
                enemyHealth.TakeDamage(attackDamage);
            }
        }
    }
    private void OnDrawGizmosSelected()
    {
        if (attackPoint == null) return;
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(attackPoint.position, attackRange);
    }
}