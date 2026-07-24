using UnityEngine;
using System.Collections;

public class EnemyAI : MonoBehaviour
{
    private enum State { Roaming, Attacking }
    private State state;
    
    [SerializeField] private float attackRange = 1.2f;
    private Transform playerTransform;
    private Collider2D myCollider;
    private Collider2D playerCollider;
    private Animator myAnimator;
    private EnemyPathFinder enemyPathFinding;
    private bool isAttacking = false;

    private void Awake()
    {
        enemyPathFinding = GetComponent<EnemyPathFinder>();
        myAnimator = GetComponent<Animator>();
        myCollider = GetComponent<Collider2D>(); // Pega o colisor do inimigo
        state = State.Roaming;
        
        // Acha a Player e o colisor dela
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            playerTransform = playerObj.transform;
            playerCollider = playerObj.GetComponent<Collider2D>();
        }
    }

    private void Start()
    {
        StartCoroutine(RoamingRoutine());
    }

    private void Update()
    {
        // Trava de segurança caso falte alguma referência
        if (playerTransform == null || playerCollider == null || myCollider == null) return;

        // Calcula a distância usando o centro geométrico dos colisores (a "barriga")
        float distanceToPlayer = Vector2.Distance(myCollider.bounds.center, playerCollider.bounds.center);

        // Se chegou perto e não está atacando, muda para o estado de ataque
        if (distanceToPlayer <= attackRange && !isAttacking)
        {
            state = State.Attacking;
            StartCoroutine(AttackRoutine());
        }
    }

    private IEnumerator RoamingRoutine()
    {
        while (true)
        {
            // Só anda aleatoriamente se estiver no estado de patrulha
            if (state == State.Roaming && !isAttacking)
            {
                Vector2 roamPosition = new Vector2(Random.Range(-1f, 1f), Random.Range(-1f, 1f)).normalized;
                enemyPathFinding.MoveTo(roamPosition);
            }
            yield return new WaitForSeconds(2f);
        }
    }

    private IEnumerator AttackRoutine()
    {
        isAttacking = true;
        enemyPathFinding.MoveTo(Vector2.zero); // Zera a velocidade para ele parar de andar
        
        myAnimator.SetTrigger("Attack");

        yield return new WaitForSeconds(0.4f); // Tempo até a animação de ataque atingir o alvo

        // Verifica a distância novamente na hora de dar o dano (usando o centro)
        if (playerTransform != null && myCollider != null && playerCollider != null)
        {
            float checkDistance = Vector2.Distance(myCollider.bounds.center, playerCollider.bounds.center);
            if (checkDistance <= attackRange + 0.2f)
            {
                PlayerHealth playerHealth = playerTransform.GetComponent<PlayerHealth>();
                if (playerHealth != null)
                {
                    playerHealth.TakeDamage(10);
                }
            }
        }

        yield return new WaitForSeconds(1f); // Cooldown (espera para atacar de novo)
        
        state = State.Roaming; // Volta a patrulhar
        isAttacking = false;
    }
}