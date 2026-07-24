using UnityEngine; 

public class EnemyPathFinder : MonoBehaviour
{
   [SerializeField] private float moveSpeed = 2f;
   [SerializeField] private Animator myAnimator;
   private SpriteRenderer mySpriteRenderer;
   private Rigidbody2D rb;
   private Vector2 moveDir;

   private void Awake()
   {
       rb = GetComponent<Rigidbody2D>();
     //  myAnimator = GetComponentInChildren<Animator>();
       mySpriteRenderer = GetComponent<SpriteRenderer>();
   }

   private void FixedUpdate()
   {
       rb.MovePosition(rb.position + moveDir * (moveSpeed * Time.fixedDeltaTime));
       
   }

   public void MoveTo(Vector2 targetPosition)
   {
       moveDir = targetPosition;
       myAnimator.SetFloat("moveX", moveDir.x);
       myAnimator.SetFloat("moveY", moveDir.y);

       // Adicione esta linha aqui para o Animator saber a velocidade do inimigo!
       myAnimator.SetFloat("Speed", moveDir.sqrMagnitude);

       if (moveDir.sqrMagnitude > 0.1f)
       {
           myAnimator.SetFloat("lastMoveX", moveDir.x);
           myAnimator.SetFloat("lastMoveY", moveDir.y);
       }
   }
   
   private void AdjustEnemyFacingDirection()
{
   
    if (moveDir.x < 0.1f) // Movendo para a Direita
    {
        mySpriteRenderer.flipX = false;
    }
    else if (moveDir.x > -0.1f) // Movendo para a Esquerda
    {
        mySpriteRenderer.flipX = true;
    }
}
}
