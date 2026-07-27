using UnityEngine;

public class Player : MonoBehaviour
{
    [SerializeField] private float speed = 1f;
    
    // Ponto onde as ferramentas/ataques saem
    public Transform attackPoint; 

    // Variáveis de controle de estado (Travas)
    public bool isDead = false;
    public bool isAttacking = false;

    private PlayerControls playerControls;
    private Vector2 movement;
    private Vector2 lastFacingVector = new Vector2(0, -1);
    private Rigidbody2D rb;
    private Animator myAnimator;

    private void Awake()
    {
        playerControls = new PlayerControls();
        rb = GetComponent<Rigidbody2D>();
        myAnimator = GetComponent<Animator>();
    }

    private void OnEnable()
    {
        playerControls.Enable();
    }

    private void OnDisable()
    {
        playerControls.Disable();
    }

    private void Update()
    {
        if (isDead) return;
        PlayerInput();
    }

    private void FixedUpdate()
    {
        if (isDead) return;
        Move();
        AdjustPlayerFacingDirection();
    }

    private void PlayerInput()
    {
        movement = playerControls.Player.Move.ReadValue<Vector2>();

        myAnimator.SetFloat("moveX", movement.x);
        myAnimator.SetFloat("moveY", movement.y);
        myAnimator.SetFloat("Speed", movement.sqrMagnitude);

        if (movement.sqrMagnitude > 0.1f)
        {
            myAnimator.SetFloat("lastMoveX", movement.x);
            myAnimator.SetFloat("lastMoveY", movement.y);
            
            lastFacingVector = movement.normalized; 
        }
    }

    private void Move()
    {
        rb.MovePosition(rb.position + movement * speed * Time.fixedDeltaTime);
    }

    private void AdjustPlayerFacingDirection()
    {
        if (lastFacingVector.x > 0.1f) 
        {
            transform.localScale = new Vector3(1, 1, 1);
        }
        else if (lastFacingVector.x < -0.1f) 
        {
            transform.localScale = new Vector3(-1, 1, 1);
        }

        if (attackPoint != null)
        {
            if (Mathf.Abs(lastFacingVector.x) > Mathf.Abs(lastFacingVector.y))
            {
                attackPoint.localPosition = new Vector3(0.5f, 0, 0); 
            }
            else 
            {
                if (lastFacingVector.y > 0)
                    attackPoint.localPosition = new Vector3(0, 0.5f, 0); 
                else
                    attackPoint.localPosition = new Vector3(0, -0.5f, 0); 
            }
        }
    }

    public void ResetAttackState()
    {
        isAttacking = false; 
    }

    // --- MÉTODOS PARA MENUS E PAUSE USAREM ---

    public void DesativarControles()
    {
        playerControls.Disable();
    }

    public void AtivarControles()
    {
        playerControls.Enable();
    }
}