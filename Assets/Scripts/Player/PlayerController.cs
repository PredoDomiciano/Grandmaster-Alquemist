using UnityEngine;

public class Player : MonoBehaviour
{
    [SerializeField] private float speed = 1f;
    [SerializeField] private Transform attackPoint; // Arraste o seu AttackPoint aqui no Inspector

    private PlayerControls playerControls;
    private Vector2 movement;
    private Vector2 lastMotionVector; // Guarda a última direção que ela olhou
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

    private void Update()
    {
        PlayerInput();
    }

    private void FixedUpdate()
    {
        Move();
        AdjustPlayerFacingDirection();
    }

   private void PlayerInput()
    {
        movement = playerControls.Player.Move.ReadValue<Vector2>();

        myAnimator.SetFloat("moveX", movement.x);
        myAnimator.SetFloat("moveY", movement.y);
        myAnimator.SetFloat("Speed", movement.sqrMagnitude);

        // SE ela estiver se movendo, salva a direção como a "última direção"
        if (movement.sqrMagnitude > 0.1f)
        {
            myAnimator.SetFloat("lastMoveX", movement.x);
            myAnimator.SetFloat("lastMoveY", movement.y);
        }
    }

    private void Move()
    {
        rb.MovePosition(rb.position + movement * speed * Time.fixedDeltaTime);
    }

    private void AdjustPlayerFacingDirection()
    {
        // Se ela estiver se movendo, ajusta a posição do AttackPoint baseado na direção
        if (movement.x > 0.1f)
        {
            transform.localScale = new Vector3(1, 1, 1);
            if (attackPoint != null) attackPoint.localPosition = new Vector3(0.5f, 0, 0); // Direita
        }
        else if (movement.x < -0.1f)
        {
            transform.localScale = new Vector3(-1, 1, 1);
            if (attackPoint != null) attackPoint.localPosition = new Vector3(0.5f, 0, 0); // Esquerda (como o scale é -1, ele inverte)
        }
        
        // Para cima e para baixo
        if (movement.y > 0.1f)
        {
            if (attackPoint != null) attackPoint.localPosition = new Vector3(0, 0.5f, 0); // Cima
        }
        else if (movement.y < -0.1f)
        {
            if (attackPoint != null) attackPoint.localPosition = new Vector3(0, -0.5f, 0); // Baixo
        }
    }
}