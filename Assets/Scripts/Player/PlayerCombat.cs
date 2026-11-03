using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class PlayerCombat : MonoBehaviour
{
    [Header("Referências")]
    [SerializeField] private Animator animator;
    [SerializeField] private PlayerActionArea actionArea;
    [SerializeField] private Player player;

    [Header("Combate")]
    [SerializeField] private LayerMask enemyLayers;

    [Min(1)]
    [SerializeField] private int attackDamage = 40;

    // Dano da espada já com o poder do cultivo (mostrado nos Atributos).
    public int DanoAtual => Mathf.RoundToInt(attackDamage * Cultivo.MultiplicadorAtaque);

    private void Awake()
    {
        if (animator == null)
        {
            animator = GetComponent<Animator>();
        }

        if (player == null)
        {
            player = GetComponent<Player>();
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

        // Com a hotbar, o clique só ataca se a espada estiver na mão; com
        // outra ferramenta, quem usa o clique é o UsarItemDaMao.
        if (Mouse.current != null &&
            Mouse.current.leftButton.wasPressedThisFrame &&
            UsarItemDaMao.EspadaNaMao(gameObject) &&
            !EspadaVoadora.Fora(gameObject))   // espada voando: sem golpe normal
        {
            // Só atualiza a direção se o jogador realmente vai atacar agora.
            // Se ele já estiver ocupado, isso contaminaria a direção da ação em andamento.
            if (player != null && !player.CanAct)
            {
                return;
            }

            player?.RefreshFacingFromCurrentInput();

            // Só inicia um novo ataque se o Player não estiver ocupado
            // (evita cancelar a animação em andamento ao clicar em spam).
            if (player == null || player.TryBeginAction())
            {
                animator.SetTrigger("Attack");
            }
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

        // O reino de cultivo multiplica o dano da espada.
        int damage = DanoAtual;

        foreach (Collider2D hit in hits)
        {
            EnemyHealth enemy =
                hit.GetComponentInParent<EnemyHealth>();

            if (enemy != null &&
                damagedEnemies.Add(enemy))
            {
                enemy.TakeDamage(damage);
            }
        }

        // Mato decorativo: a espada corta qualquer moita na área do golpe,
        // em qualquer camada.
        foreach (Collider2D hit in actionArea.GetCombatHits(Physics2D.AllLayers))
        {
            MatoCortavel mato = hit.GetComponentInParent<MatoCortavel>();
            if (mato != null)
            {
                mato.Cortar();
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
