using UnityEngine;

public class Player : MonoBehaviour
{
   [SerializeField] private float speed = 1f;

   private PlayerControls playerControls;
   private Vector2 movement;
   private Rigidbody2D rb;

   private void Awake()
   {
      playerControls = new PlayerControls();
      rb = GetComponent<Rigidbody2D>();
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
    }

    private void PlayerInput()
    {
        movement = playerControls.Player.Move.ReadValue<Vector2>();
    }

    private void Move()
    {
        rb.MovePosition(rb.position + movement * speed * Time.fixedDeltaTime);
    }
}
