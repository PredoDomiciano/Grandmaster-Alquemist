using UnityEngine;

public class Player : MonoBehaviour
{
   [SerializeField] private float speed = 1f;

   private PlayerControls playerControls;
   private Vector2 movement;
   private Rigidbody2D rb;
   private Animator myAnimator;
   private SpriteRenderer mySpriteRenderer;

   private void Awake()
   {
      playerControls = new PlayerControls();
      rb = GetComponent<Rigidbody2D>();
      myAnimator = GetComponent<Animator>();
    mySpriteRenderer = GetComponent<SpriteRenderer>();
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
        AdjustPlayerFacingDirection();
        Move();
    }

    private void PlayerInput()
    {
        movement = playerControls.Player.Move.ReadValue<Vector2>();

        myAnimator.SetFloat("moveX", movement.x);
        myAnimator.SetFloat("moveY", movement.y);
    }

    private void Move()
    {
        rb.MovePosition(rb.position + movement * speed * Time.fixedDeltaTime);
    }

    private void AdjustPlayerFacingDirection()
{
   
    if (movement.x > 0.1f) // Movendo para a Direita
    {
        mySpriteRenderer.flipX = false;
    }
    else if (movement.x < -0.1f) // Movendo para a Esquerda
    {
        mySpriteRenderer.flipX = true;
    }
}
}
