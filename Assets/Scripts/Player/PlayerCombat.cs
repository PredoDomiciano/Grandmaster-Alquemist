using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class PlayerCombat : MonoBehaviour
{
    [Header("Referências")]
    [SerializeField] private Animator animator;
    [SerializeField] private PlayerActionArea actionArea;

    [Header("Combate")]
    [SerializeField] private LayerMask enemyLayers;

    [Min(1)]
    [SerializeField] private int attackDamage = 40;

    private void Awake()
    {
        if (animator == null)
        {
            animator = GetComponent<Animator>();
        }

        ResolveReferences();
    }

    private void Update()
    {
        if (Time.timeScale == 0f)
        {
            return;
        }

        if (EventSystem.current != null &&
            EventSystem.current.IsPointerOverGameObject())
        {
            return;
        }

        if (Mouse.current != null &&
            Mouse.current.leftButton.wasPressedThisFrame)
        {
            animator.SetTrigger("Attack");
        }
    }

    // Animation Event no frame exato do golpe.
    public void Attack()
    {
        if (!ResolveReferences())
        {
            return;
        }

        Collider2D[] hits =
            actionArea.GetCombatHits(enemyLayers);

        HashSet<EnemyHealth> damagedEnemies =
            new HashSet<EnemyHealth>();

        foreach (Collider2D hit in hits)
        {
            EnemyHealth enemy =
                hit.GetComponentInParent<EnemyHealth>();

            if (enemy != null &&
                damagedEnemies.Add(enemy))
            {
                enemy.TakeDamage(attackDamage);
            }
        }
    }

    private bool ResolveReferences()
    {
        if (actionArea == null)
        {
            actionArea = GetComponent<PlayerActionArea>();
        }

        if (actionArea != null)
        {
            return true;
        }

        Debug.LogWarning(
            "PlayerCombat: PlayerActionArea não configurado.",
            gameObject
        );

        return false;
    }
}
