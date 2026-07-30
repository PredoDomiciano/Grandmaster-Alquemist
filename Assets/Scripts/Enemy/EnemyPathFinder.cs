using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class EnemyPathFinder : MonoBehaviour
{
    [Header("Movimento")]
    [Min(0f)]
    [SerializeField] private float moveSpeed = 2f;
    [SerializeField] private Animator animator;
    [SerializeField] private SpriteRenderer spriteRenderer;

    private Rigidbody2D rb;
    private Vector2 moveDirection;
    private Vector2 knockbackVelocity;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();

        if (animator == null)
        {
            animator = GetComponent<Animator>();
        }

        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }
    }

    private void FixedUpdate()
    {
        Vector2 desiredVelocity =
            moveDirection.normalized * moveSpeed +
            knockbackVelocity;

        rb.MovePosition(
            rb.position + desiredVelocity * Time.fixedDeltaTime
        );

        knockbackVelocity = Vector2.Lerp(
            knockbackVelocity,
            Vector2.zero,
            8f * Time.fixedDeltaTime
        );

        UpdateFacing();
    }

    public void MoveTo(Vector2 direction)
    {
        moveDirection = Vector2.ClampMagnitude(direction, 1f);

        if (animator != null)
        {
            animator.SetFloat("moveX", moveDirection.x);
            animator.SetFloat("moveY", moveDirection.y);
            animator.SetFloat("Speed", moveDirection.sqrMagnitude);

            if (moveDirection.sqrMagnitude > 0.01f)
            {
                animator.SetFloat("lastMoveX", moveDirection.x);
                animator.SetFloat("lastMoveY", moveDirection.y);
            }
        }
    }

    public void Stop()
    {
        MoveTo(Vector2.zero);
    }

    public void AddKnockback(Vector2 force)
    {
        knockbackVelocity += force;
    }

    private void UpdateFacing()
    {
        if (spriteRenderer == null)
        {
            return;
        }

        if (moveDirection.x < -0.1f)
        {
            spriteRenderer.flipX = true;
        }
        else if (moveDirection.x > 0.1f)
        {
            spriteRenderer.flipX = false;
        }
    }
}
