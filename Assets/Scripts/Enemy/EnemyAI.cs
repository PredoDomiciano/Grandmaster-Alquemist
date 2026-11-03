using UnityEngine;

[RequireComponent(typeof(EnemyPathFinder))]
[RequireComponent(typeof(Animator))]
public class EnemyAI : MonoBehaviour
{
    private enum State
    {
        Wandering,
        Chasing,
        Attacking,
        Recovering,
        Stunned,
        Dead
    }

    [Header("Detecção")]
    [Min(0.1f)]
    [SerializeField] private float detectionRadius = 5f;
    [Min(0.1f)]
    [SerializeField] private float loseTargetRadius = 7f;

    [Header("Movimento aleatório")]
    [Min(0.1f)]
    [SerializeField] private float changeDirectionInterval = 2f;

    [Header("Ataque")]
    [SerializeField] private Transform attackPoint;
    [SerializeField] private Vector2 attackBoxSize = new Vector2(1.5f, 1.5f);
    [SerializeField] private LayerMask playerLayer;
    [Min(1)]
    [SerializeField] private int attackDamage = 10;
    [Min(0.1f)]
    [SerializeField] private float attackCooldown = 1f;

    private EnemyPathFinder movement;
    private Animator animator;
    private Transform playerTransform;

    private State state = State.Wandering;
    private Vector2 wanderDirection;
    private float wanderTimer;
    private float attackCooldownTimer;

    public bool IsDead => state == State.Dead;

    // Usado pela masmorra: andares mais fundos e chefes batem mais forte.
    public void MultiplicarDano(float fator)
    {
        attackDamage = Mathf.Max(1, Mathf.RoundToInt(attackDamage * fator));
    }

    private void Awake()
    {
        movement = GetComponent<EnemyPathFinder>();
        animator = GetComponent<Animator>();

        GameObject playerObject =
            GameObject.FindGameObjectWithTag("Player");

        if (playerObject != null)
        {
            playerTransform = playerObject.transform;
        }

        ChooseNewWanderDirection();
    }

    private void Update()
    {
        if (state == State.Dead)
        {
            return;
        }

        attackCooldownTimer = Mathf.Max(
            0f,
            attackCooldownTimer - Time.deltaTime
        );

        if (playerTransform == null)
        {
            TryFindPlayer();
        }

        switch (state)
        {
            case State.Wandering:
                UpdateWandering();
                break;

            case State.Chasing:
                UpdateChasing();
                break;

            case State.Attacking:
            case State.Recovering:
            case State.Stunned:
                movement.Stop();
                break;
        }
    }

    private void UpdateWandering()
    {
        wanderTimer -= Time.deltaTime;

        if (wanderTimer <= 0f)
        {
            ChooseNewWanderDirection();
        }

        movement.MoveTo(wanderDirection);

        if (CanDetectPlayer())
        {
            state = State.Chasing;
        }
    }

    private void UpdateChasing()
    {
        if (playerTransform == null)
        {
            state = State.Wandering;
            return;
        }

        float distance = Vector2.Distance(
            transform.position,
            playerTransform.position
        );

        if (distance > loseTargetRadius)
        {
            state = State.Wandering;
            ChooseNewWanderDirection();
            return;
        }

        Vector2 direction = (
            playerTransform.position - transform.position
        ).normalized;

        movement.MoveTo(direction);
        AdjustAttackPoint(direction);

        if (attackCooldownTimer <= 0f && IsPlayerInsideAttackArea())
        {
            StartAttack();
        }
    }

    private void StartAttack()
    {
        if (state == State.Dead ||
            state == State.Stunned ||
            state == State.Attacking)
        {
            return;
        }

        state = State.Attacking;
        movement.Stop();

        if (playerTransform != null)
        {
            Vector2 direction = (
                playerTransform.position - transform.position
            ).normalized;

            AdjustAttackPoint(direction);
        }

        animator.SetTrigger("Attack");
    }

    // Chame no Animation Event do frame de impacto.
    public void DealAttackDamage()
    {
        if (state == State.Dead || attackPoint == null)
        {
            return;
        }

        Vector2 finalBoxSize = GetAdjustedBoxSize();

        Collider2D hitPlayer = Physics2D.OverlapBox(
            attackPoint.position,
            finalBoxSize,
            0f,
            playerLayer
        );

        if (hitPlayer == null)
        {
            return;
        }

        PlayerHealth playerHealth =
            hitPlayer.GetComponentInParent<PlayerHealth>();

        if (playerHealth != null)
        {
            playerHealth.TakeDamage(attackDamage);
        }
    }

    // Chame no último frame da animação de ataque.
    public void FinishAttack()
    {
        if (state == State.Dead)
        {
            return;
        }

        attackCooldownTimer = attackCooldown;
        state = State.Recovering;
    }

    // Chame no último frame da animação de recuperação,
    // ou no mesmo último frame do ataque caso não exista recuperação separada.
    public void FinishRecovery()
    {
        if (state != State.Dead && state != State.Stunned)
        {
            state = State.Chasing;
        }
    }

    public void SetStunned(bool stunned)
    {
        if (state == State.Dead)
        {
            return;
        }

        state = stunned ? State.Stunned : State.Chasing;

        if (stunned)
        {
            movement.Stop();
        }
    }

    public void SetDead()
    {
        state = State.Dead;
        movement.Stop();
        enabled = false;
    }

    private bool CanDetectPlayer()
    {
        if (playerTransform == null)
        {
            return false;
        }

        return Vector2.Distance(
            transform.position,
            playerTransform.position
        ) <= detectionRadius;
    }

    private bool IsPlayerInsideAttackArea()
    {
        if (attackPoint == null)
        {
            return false;
        }

        Vector2 finalBoxSize = GetAdjustedBoxSize();

        return Physics2D.OverlapBox(
            attackPoint.position,
            finalBoxSize,
            0f,
            playerLayer
        ) != null;
    }

    private void AdjustAttackPoint(Vector2 directionToPlayer)
    {
        if (attackPoint == null)
        {
            return;
        }

        if (Mathf.Abs(directionToPlayer.x) >
            Mathf.Abs(directionToPlayer.y))
        {
            attackPoint.localPosition = new Vector3(
                directionToPlayer.x > 0f ? 0.6f : -0.6f,
                0f,
                0f
            );
        }
        else
        {
            attackPoint.localPosition = new Vector3(
                0f,
                directionToPlayer.y > 0f ? 0.6f : -0.6f,
                0f
            );
        }
    }

    private Vector2 GetAdjustedBoxSize()
    {
        if (attackPoint != null &&
            Mathf.Abs(attackPoint.localPosition.x) > 0.1f)
        {
            return new Vector2(
                attackBoxSize.y,
                attackBoxSize.x
            );
        }

        return attackBoxSize;
    }

    private void ChooseNewWanderDirection()
    {
        wanderDirection = Random.insideUnitCircle.normalized;
        wanderTimer = changeDirectionInterval;
    }

    private void TryFindPlayer()
    {
        GameObject playerObject =
            GameObject.FindGameObjectWithTag("Player");

        if (playerObject != null)
        {
            playerTransform = playerObject.transform;
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(
            transform.position,
            detectionRadius
        );

        if (attackPoint == null)
        {
            return;
        }

        Vector2 drawSize =
            Mathf.Abs(attackPoint.localPosition.x) > 0.1f
                ? new Vector2(attackBoxSize.y, attackBoxSize.x)
                : attackBoxSize;

        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(
            attackPoint.position,
            drawSize
        );
    }
}
