using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Animator))]
public class Player : MonoBehaviour
{
    [Header("Movimento")]
    [Min(0f)]
    [SerializeField] private float speed = 3f;

    [Header("Referências")]
    [SerializeField] private Transform attackPoint;
    [SerializeField] private SpriteRenderer spriteRenderer;

    private PlayerControls playerControls;
    private Rigidbody2D rb;
    private Animator animator;

    private Vector2 movement;
    private Vector2 lastFacingVector = Vector2.down;
    private bool controlsEnabled = true;

    public bool IsDead { get; private set; }
    public bool IsBusy { get; private set; }
    public Transform AttackPoint => attackPoint;
    public Vector2 LastFacingVector => lastFacingVector;

    public bool CanAct =>
        !IsDead &&
        !IsBusy &&
        controlsEnabled &&
        (GamePauseManager.Instance == null || !GamePauseManager.Instance.IsPaused);

    private void Awake()
    {
        playerControls = new PlayerControls();
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();

        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }
    }

    private void OnEnable()
    {
        if (controlsEnabled)
        {
            playerControls.Enable();
        }
    }

    private void OnDisable()
    {
        playerControls.Disable();
    }

    private void OnDestroy()
    {
        playerControls?.Dispose();
    }

    private void Update()
    {
        ReadMovementInput();
        UpdateAnimation();
    }

    private void FixedUpdate()
    {
        Move();
        AdjustPlayerFacingDirection();
    }

    private void ReadMovementInput()
    {
        if (IsDead ||
            IsBusy ||
            !controlsEnabled ||
            (GamePauseManager.Instance != null && GamePauseManager.Instance.IsPaused))
        {
            movement = Vector2.zero;
            return;
        }

        movement = Vector2.ClampMagnitude(
            playerControls.Player.Move.ReadValue<Vector2>(),
            1f
        );

        if (movement.sqrMagnitude > 0.01f)
        {
            lastFacingVector = movement.normalized;
        }
    }

    private void UpdateAnimation()
    {
        animator.SetFloat("moveX", movement.x);
        animator.SetFloat("moveY", movement.y);
        animator.SetFloat("Speed", movement.sqrMagnitude);

        if (movement.sqrMagnitude > 0.01f)
        {
            animator.SetFloat("lastMoveX", lastFacingVector.x);
            animator.SetFloat("lastMoveY", lastFacingVector.y);
        }
    }

    private void Move()
    {
        if (IsDead ||
            IsBusy ||
            !controlsEnabled ||
            (GamePauseManager.Instance != null && GamePauseManager.Instance.IsPaused))
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        rb.MovePosition(
            rb.position + movement * speed * Time.fixedDeltaTime
        );
    }

    private void AdjustPlayerFacingDirection()
    {
        if (spriteRenderer != null)
        {
            if (lastFacingVector.x < -0.1f)
            {
                spriteRenderer.flipX = true;
            }
            else if (lastFacingVector.x > 0.1f)
            {
                spriteRenderer.flipX = false;
            }
        }

        if (attackPoint == null)
        {
            return;
        }

        if (Mathf.Abs(lastFacingVector.x) > Mathf.Abs(lastFacingVector.y))
        {
            attackPoint.localPosition = new Vector3(
                lastFacingVector.x > 0f ? 0.5f : -0.5f,
                0f,
                0f
            );
        }
        else
        {
            attackPoint.localPosition = new Vector3(
                0f,
                lastFacingVector.y > 0f ? 0.5f : -0.5f,
                0f
            );
        }
    }

    public bool TryBeginAction()
    {
        if (!CanAct)
        {
            return false;
        }

        IsBusy = true;
        movement = Vector2.zero;
        return true;
    }

    public void EndAction()
    {
        if (!IsDead)
        {
            IsBusy = false;
        }
    }

    // Use este método em Animation Events no final das animações.
    public void ResetAttackState()
    {
        EndAction();
    }

    public void SetDead(bool dead)
    {
        IsDead = dead;
        IsBusy = dead;
        movement = Vector2.zero;

        if (dead)
        {
            playerControls.Disable();
            rb.linearVelocity = Vector2.zero;
        }
        else if (controlsEnabled)
        {
            playerControls.Enable();
        }
    }

    public void DesativarControles()
    {
        controlsEnabled = false;
        movement = Vector2.zero;
        playerControls.Disable();
    }

    public void AtivarControles()
    {
        if (IsDead)
        {
            return;
        }

        controlsEnabled = true;
        playerControls.Enable();
    }
}
