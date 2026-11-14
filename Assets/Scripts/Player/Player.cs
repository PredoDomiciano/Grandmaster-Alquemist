using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Animator))]
public class Player : MonoBehaviour
{
    [Header("Movimento")]
    [Min(0f)]
    [SerializeField] private float speed = 3f;
    [Min(0f)]
    [SerializeField] private float sprintSpeed = 8f;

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
    // O desenho do corpo (a AparenciaJogador troca os quadros pelos da skin escolhida).
    public SpriteRenderer Corpo => spriteRenderer != null ? spriteRenderer : (spriteRenderer = GetComponentInChildren<SpriteRenderer>());
    public Vector2 LastFacingVector => lastFacingVector;

    // Efeitos dos bichos da masmorra: lentidão (rastro da lesma), tontura
    // (rugido do tigre) e teia (presa no lugar, mas ainda golpeia). Todos
    // passam sozinhos com o tempo.
    private float lentaAte, fatorLentidao = 1f, tontaAte, arrastoAte, presaAte;
    private Vector2 arrasto;
    public bool Atordoada => Time.time < tontaAte;
    public bool Presa => Time.time < presaAte;

    // Direção que ela está pedindo agora (a teia usa para contar o "debater-se").
    public Vector2 MovimentoPedido => movement;

    public bool CanAct =>
        !IsDead &&
        !IsBusy &&
        !Atordoada &&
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
        if (!CanAct)
        {
            movement = Vector2.zero;
            return;
        }

        movement = ReadClampedMoveInput();

        if (movement.sqrMagnitude > 0.01f)
        {
            lastFacingVector = movement.normalized;
        }
    }

    private Vector2 ReadClampedMoveInput()
    {
        return Vector2.ClampMagnitude(
            playerControls.Player.Move.ReadValue<Vector2>(),
            1f
        );
    }

    // Lê a direção do input agora, no exato momento em que uma ação começa
    // (ferramenta/ataque), em vez de esperar o próximo Update(). Sem isso,
    // trocar de direção e acionar a ferramenta no mesmo frame podia usar
    // a direção de um frame atrás.
    public void RefreshFacingFromCurrentInput()
    {
        if (IsDead || !controlsEnabled)
        {
            return;
        }

        Vector2 currentInput = ReadClampedMoveInput();

        if (currentInput.sqrMagnitude > 0.01f)
        {
            lastFacingVector = currentInput.normalized;
        }
    }

    private void UpdateAnimation()
    {
        animator.SetFloat("moveX", movement.x);
        animator.SetFloat("moveY", movement.y);
        animator.SetFloat("Speed", movement.sqrMagnitude);
        animator.SetFloat("Ritmo", CurrentSpeed() / speed);   // correndo, os passos aceleram

        if (movement.sqrMagnitude > 0.01f)
        {
            animator.SetFloat("lastMoveX", lastFacingVector.x);
            animator.SetFloat("lastMoveY", lastFacingVector.y);
        }
    }

    private void Move()
    {
        // Empurrão/puxão de bicho vale até com a jogadora ocupada ou tonta.
        Vector2 deFora = Time.time < arrastoAte && !IsDead ? arrasto : Vector2.zero;
        if (!CanAct)
        {
            rb.linearVelocity = Vector2.zero;
            if (deFora != Vector2.zero) rb.MovePosition(rb.position + deFora * Time.fixedDeltaTime);
            return;
        }

        Vector2 andar = Presa ? Vector2.zero : movement * CurrentSpeed();   // na teia não sai do lugar
        rb.MovePosition(
            rb.position + (andar + deFora) * Time.fixedDeltaTime
        );
    }

    private float CurrentSpeed()
    {
        bool isSprinting = Keyboard.current != null &&
            (Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed);

        float lenta = Time.time < lentaAte ? fatorLentidao : 1f;
        return (isSprinting ? sprintSpeed : speed) * lenta;
    }

    // Anda mais devagar (fator 0,5 = metade) por alguns segundos. Vale o
    // efeito mais forte enquanto durar.
    public void Lentidao(float fator, float segundos)
    {
        fatorLentidao = Time.time < lentaAte ? Mathf.Min(fatorLentidao, fator) : fator;
        lentaAte = Mathf.Max(lentaAte, Time.time + segundos);
    }

    // Empurrão ou puxão de bicho (mordida e Inspirar Devorador do Taotie):
    // soma esta velocidade ao andar por alguns instantes. Vale o último
    // pedido. Andando para o outro lado a jogadora resiste (anda a 5).
    public void Arrastar(Vector2 velocidade, float segundos)
    {
        arrasto = velocidade;
        arrastoAte = Time.time + segundos;
    }

    // Fica tonta: não anda nem usa itens até passar.
    public void Atordoar(float segundos)
    {
        tontaAte = Mathf.Max(tontaAte, Time.time + segundos);
        movement = Vector2.zero;
    }

    // Presa na teia (TeiaMasmorra): não anda, mas pode golpear e usar itens.
    // "Soltar" encurta o tempo (cada vez que ela se debate).
    public void Prender(float segundos)
    {
        presaAte = Mathf.Max(presaAte, Time.time + segundos);
    }

    public void Soltar(float segundos)
    {
        presaAte -= segundos;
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

        // O controle da posição do AttackPoint agora é feito 100% pelo PlayerActionArea.
    }

    // Vira para uma direção sem andar (técnicas que miram no mouse).
    public void Olhar(Vector2 direcao)
    {
        if (direcao.sqrMagnitude < 0.0001f) return;
        lastFacingVector = direcao.normalized;
        animator.SetFloat("lastMoveX", lastFacingVector.x);
        animator.SetFloat("lastMoveY", lastFacingVector.y);
        if (spriteRenderer != null && Mathf.Abs(lastFacingVector.x) > 0.1f) spriteRenderer.flipX = lastFacingVector.x < 0f;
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