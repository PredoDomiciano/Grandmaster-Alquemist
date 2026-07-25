using UnityEngine;
using System.Collections;

public class EnemyAI : MonoBehaviour
{
    private enum State { Roaming, Attacking }
    private State state;
    
    [Header("Configurações de Ataque")]
    public Vector2 attackBoxSize = new Vector2(1.5f, 1.5f); 
    public Transform attackPoint; 
    public LayerMask playerLayer; 
    
    private Collider2D myCollider;
    private Animator myAnimator;
    private EnemyPathFinder enemyPathFinding;
    private bool isAttacking = false;
    
    private Transform playerTransform; 

    private void Awake()
    {
        enemyPathFinding = GetComponent<EnemyPathFinder>();
        myAnimator = GetComponent<Animator>();
        myCollider = GetComponent<Collider2D>(); 
        state = State.Roaming;
        
        // Acha a Player logo no início do jogo
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            playerTransform = playerObj.transform;
        }
    }

    private void Start()
    {
        StartCoroutine(RoamingRoutine());
    }

    private void Update()
    {
        if (myCollider == null || playerTransform == null) return;

        // 1. Faz o ponto de ataque seguir a direção que o Animator está olhando
        AdjustAttackPoint();

        // 2. Pega o tamanho certo da caixa (em pé ou deitada)
        Vector2 finalBoxSize = GetAdjustedBoxSize();

        // 3. Procura a Player usando o ponto e a caixa virados
        Collider2D hitPlayer = Physics2D.OverlapBox(attackPoint.position, finalBoxSize, 0f, playerLayer);

        // Se encostou na Player e não está no meio de um ataque, inicia a porrada
        if (hitPlayer != null && !isAttacking)
        {
            state = State.Attacking;
            StartCoroutine(AttackRoutine());
        }
    }

    private void AdjustAttackPoint()
    {
        if (attackPoint == null || playerTransform == null) return;

        // Em vez de perguntar para o Animator, calculamos a direção real da Player!
        Vector2 directionToPlayer = (playerTransform.position - transform.position).normalized;

        // Verifica se a Player está mais para os lados ou para cima/baixo
        if (Mathf.Abs(directionToPlayer.x) > Mathf.Abs(directionToPlayer.y))
        {
            if (directionToPlayer.x > 0)
                attackPoint.localPosition = new Vector3(0.6f, 0, 0); // Player está à Direita
            else
                attackPoint.localPosition = new Vector3(-0.6f, 0, 0); // Player está à Esquerda
        }
        else 
        {
            if (directionToPlayer.y > 0)
                attackPoint.localPosition = new Vector3(0, 0.6f, 0); // Player está Acima
            else
                attackPoint.localPosition = new Vector3(0, -0.6f, 0); // Player está Abaixo
        }
    }

    private Vector2 GetAdjustedBoxSize()
    {
        // Se o attackPoint foi movido para a direita ou esquerda, deita a caixa
        if (Mathf.Abs(attackPoint.localPosition.x) > 0.1f)
        {
            return new Vector2(attackBoxSize.y, attackBoxSize.x); 
        }
        
        return attackBoxSize; // Mantém a caixa em pé
    }

    private IEnumerator RoamingRoutine()
    {
        while (true)
        {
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
        
        // Força o inimigo a olhar para a Player antes de iniciar o ataque
        Vector2 directionToPlayer = (playerTransform.position - transform.position).normalized;
        enemyPathFinding.MoveTo(directionToPlayer); 
        
        // Zera a velocidade. Ele para de andar, mas já virou o corpo para o lado certo!
        enemyPathFinding.MoveTo(Vector2.zero); 
        
        myAnimator.SetTrigger("Attack");

        yield return new WaitForSeconds(0.4f); // Tempo da animação até o golpe acertar

        // Na hora de dar o dano, calcula a caixa virada de novo para confirmar o acerto
        if (myCollider != null && attackPoint != null)
        {
            Vector2 finalBoxSize = GetAdjustedBoxSize();
            Collider2D hitPlayer = Physics2D.OverlapBox(attackPoint.position, finalBoxSize, 0f, playerLayer);
            
            if (hitPlayer != null)
            {
                PlayerHealth playerHealth = hitPlayer.GetComponent<PlayerHealth>();
                if (playerHealth != null)
                {
                    playerHealth.TakeDamage(10);
                }
            }
        }

        yield return new WaitForSeconds(1f); // Tempo de espera antes de poder andar/atacar de novo
        
        state = State.Roaming; 
        isAttacking = false;
    }

    private void OnDrawGizmosSelected()
    {
        if (attackPoint == null) return;
        
        Gizmos.color = Color.red; 
        
        // Desenha a caixa deitada ou em pé no editor para você conseguir ajustar o tamanho visualmente
        Vector2 drawBoxSize = attackBoxSize;
        if (Mathf.Abs(attackPoint.localPosition.x) > 0.1f)
        {
            drawBoxSize = new Vector2(attackBoxSize.y, attackBoxSize.x);
        }

        Gizmos.DrawWireCube(attackPoint.position, drawBoxSize);
    }
}