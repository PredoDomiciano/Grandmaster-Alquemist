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
        // myAnimator = GetComponentInChildren<Animator>();
        mySpriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void FixedUpdate()
    {
        // A LINHA MÁGICA: Zera qualquer empurrão da física antes de andar!
        rb.linearVelocity = Vector2.zero; 

        // Move fisicamente o inimigo
        rb.MovePosition(rb.position + moveDir * (moveSpeed * Time.fixedDeltaTime));
        
        // Vira o Sprite para o lado certo constantemente
        AdjustEnemyFacingDirection(); 
    }

    public void MoveTo(Vector2 targetPosition)
    {
        moveDir = targetPosition;
        
        // Envia as direções para o Animator
        myAnimator.SetFloat("moveX", moveDir.x);
        myAnimator.SetFloat("moveY", moveDir.y);

        // Envia a velocidade para o Animator saber se está andando ou parado
        myAnimator.SetFloat("Speed", moveDir.sqrMagnitude);

        // Salva a última direção para o ataque saber para onde o corpo está virado
        if (moveDir.sqrMagnitude > 0.1f)
        {
            myAnimator.SetFloat("lastMoveX", moveDir.x);
            myAnimator.SetFloat("lastMoveY", moveDir.y);
        }
    }
   
    private void AdjustEnemyFacingDirection()
    {
        // Se a velocidade X for menor que 0, está indo para a Esquerda
        if (moveDir.x < -0.1f) 
        {
            mySpriteRenderer.flipX = true;
        }
        // Se a velocidade X for maior que 0, está indo para a Direita
        else if (moveDir.x > 0.1f) 
        {
            mySpriteRenderer.flipX = false;
        }
    }
}