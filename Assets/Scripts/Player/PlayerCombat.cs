using UnityEngine;
using UnityEngine.InputSystem; // Importa a biblioteca do Novo Input System
using UnityEngine.EventSystems; // Necessário para detectar se o mouse está sobre a UI

public class PlayerCombat : MonoBehaviour
{
    public Animator animator;
    
    public Transform attackPoint;
    public float attackRange = 0.5f;
    public LayerMask enemyLayers;
    public int attackDamage = 40;

    private void Update()
    {
        // 1. Se o tempo estiver congelado (Menu de Pause aberto), NÃO ataca
        if (Time.timeScale == 0f) return;

        // 2. Se o mouse estiver em cima de QUALQUER elemento de UI (Botoes/Inventário), NÃO ataca
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

        // 3. Verifica o clique do mouse no jogo
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            ComecarAtaque();
        }
    }

    private void ComecarAtaque()
    {
        Debug.Log("Ataque iniciado!");
        animator.SetTrigger("Attack");
    }

    public void Attack()
    {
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