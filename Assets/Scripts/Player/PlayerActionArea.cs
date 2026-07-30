using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Fonte única da direção e da área de ação do jogador.
/// Deve ficar no GameObject principal do Player.
/// Nenhuma ferramenta calcula posição por conta própria.
/// </summary>
[DefaultExecutionOrder(1000)]
public class PlayerActionArea : MonoBehaviour
{
    public enum PreviewMode
    {
        ToolRectangle,
        CombatCircle
    }

    [Header("Referências")]
    [SerializeField] private Animator playerAnimator;

    [Tooltip("Filho vazio usado somente para mostrar visualmente o centro da área.")]
    [SerializeField] private Transform attackPointVisual;

    [Header("Origem nos pés")]
    [Tooltip("Deslocamento mundial do pivô do Player até os pés.")]
    [SerializeField] private Vector2 feetOffset =
        new Vector2(0f, -0.35f);

    [Tooltip("Distância dos pés até o centro da área à frente.")]
    [Min(0.05f)]
    [SerializeField] private float forwardDistance = 0.45f;

    [Header("Direção pelo Animator")]
    [SerializeField] private string lastMoveXParameter = "lastMoveX";
    [SerializeField] private string lastMoveYParameter = "lastMoveY";
    [SerializeField] private string moveXParameter = "moveX";
    [SerializeField] private string moveYParameter = "moveY";

    [Tooltip("Direção usada antes do primeiro movimento.")]
    [SerializeField] private Vector2 startingDirection = Vector2.down;

    [Header("Retângulo das ferramentas")]
    [Tooltip("Tamanho olhando para cima/baixo. Esquerda/direita troca os eixos.")]
    [SerializeField] private Vector2 toolBoxSizeFacingVertical =
        new Vector2(0.70f, 0.40f);

    [Header("Círculo do combate")]
    [Min(0.05f)]
    [SerializeField] private float combatRadius = 0.50f;

    [Header("Gizmo")]
    [SerializeField] private PreviewMode previewMode =
        PreviewMode.ToolRectangle;

    private Vector2 facingDirection = Vector2.down;

    private bool hasLastMoveX;
    private bool hasLastMoveY;
    private bool hasMoveX;
    private bool hasMoveY;

    public Vector2 FacingDirection
    {
        get
        {
            RefreshFacingDirection();
            return facingDirection;
        }
    }

    public Vector3 ActionCenter
    {
        get
        {
            RefreshFacingDirection();
            return CalculateActionCenter();
        }
    }

    public Vector2 CurrentToolBoxSize
    {
        get
        {
            RefreshFacingDirection();
            return CalculateToolBoxSize();
        }
    }

    public float CombatRadius => combatRadius;

    private void Awake()
    {
        if (playerAnimator == null)
        {
            playerAnimator = GetComponent<Animator>();
        }

        facingDirection = ToCardinal(startingDirection);
        CacheAnimatorParameters();
        SynchronizeVisualPoint();
    }

    private void LateUpdate()
    {
        SynchronizeVisualPoint();
    }

    /// <summary>
    /// Retângulo compartilhado por machado e picareta.
    /// </summary>
    public Collider2D[] GetToolHits(LayerMask layerMask)
    {
        previewMode = PreviewMode.ToolRectangle;

        Vector3 center = ActionCenter;
        Vector2 size = CalculateToolBoxSize();

        SynchronizeVisualPoint(center);

        return Physics2D.OverlapBoxAll(
            center,
            size,
            0f,
            layerMask
        );
    }

    /// <summary>
    /// Círculo compartilhado pelo combate.
    /// </summary>
    public Collider2D[] GetCombatHits(LayerMask layerMask)
    {
        previewMode = PreviewMode.CombatCircle;

        Vector3 center = ActionCenter;
        SynchronizeVisualPoint(center);

        return Physics2D.OverlapCircleAll(
            center,
            combatRadius,
            layerMask
        );
    }

    /// <summary>
    /// Célula única à frente usada por enxada e regador.
    /// </summary>
    public Vector3Int GetTargetCell(Tilemap tilemap)
    {
        previewMode = PreviewMode.ToolRectangle;

        Vector3 center = ActionCenter;
        SynchronizeVisualPoint(center);

        Vector3Int cell = tilemap.WorldToCell(center);
        cell.z = 0;
        return cell;
    }

    /// <summary>
    /// Posição usada por plantio e colheita.
    /// </summary>
    public Vector3 GetTargetWorldPosition()
    {
        previewMode = PreviewMode.ToolRectangle;

        Vector3 center = ActionCenter;
        SynchronizeVisualPoint(center);
        return center;
    }

    public void ShowToolPreview()
    {
        previewMode = PreviewMode.ToolRectangle;
    }

    public void ShowCombatPreview()
    {
        previewMode = PreviewMode.CombatCircle;
    }

    private void RefreshFacingDirection()
    {
        if (playerAnimator == null)
        {
            return;
        }

        Vector2 lastDirection = new Vector2(
            hasLastMoveX
                ? playerAnimator.GetFloat(lastMoveXParameter)
                : 0f,
            hasLastMoveY
                ? playerAnimator.GetFloat(lastMoveYParameter)
                : 0f
        );

        if (lastDirection.sqrMagnitude > 0.01f)
        {
            facingDirection = ToCardinal(lastDirection);
            return;
        }

        Vector2 movementDirection = new Vector2(
            hasMoveX
                ? playerAnimator.GetFloat(moveXParameter)
                : 0f,
            hasMoveY
                ? playerAnimator.GetFloat(moveYParameter)
                : 0f
        );

        if (movementDirection.sqrMagnitude > 0.01f)
        {
            facingDirection = ToCardinal(movementDirection);
        }
    }

    private Vector3 CalculateActionCenter()
    {
        Vector2 offset =
            feetOffset + facingDirection * forwardDistance;

        // Soma mundial: não é afetada por Scale X negativo do Player.
        return new Vector3(
            transform.position.x + offset.x,
            transform.position.y + offset.y,
            transform.position.z
        );
    }

    private Vector2 CalculateToolBoxSize()
    {
        bool horizontal =
            Mathf.Abs(facingDirection.x) >
            Mathf.Abs(facingDirection.y);

        if (horizontal)
        {
            return new Vector2(
                toolBoxSizeFacingVertical.y,
                toolBoxSizeFacingVertical.x
            );
        }

        return toolBoxSizeFacingVertical;
    }

    private void SynchronizeVisualPoint()
    {
        SynchronizeVisualPoint(ActionCenter);
    }

    private void SynchronizeVisualPoint(Vector3 center)
    {
        if (attackPointVisual == null)
        {
            return;
        }

        attackPointVisual.position = center;
        attackPointVisual.rotation = Quaternion.identity;
    }

    private void CacheAnimatorParameters()
    {
        hasLastMoveX = false;
        hasLastMoveY = false;
        hasMoveX = false;
        hasMoveY = false;

        if (playerAnimator == null)
        {
            return;
        }

        foreach (
            AnimatorControllerParameter parameter
            in playerAnimator.parameters)
        {
            if (parameter.type !=
                AnimatorControllerParameterType.Float)
            {
                continue;
            }

            if (parameter.name == lastMoveXParameter)
            {
                hasLastMoveX = true;
            }
            else if (parameter.name == lastMoveYParameter)
            {
                hasLastMoveY = true;
            }
            else if (parameter.name == moveXParameter)
            {
                hasMoveX = true;
            }
            else if (parameter.name == moveYParameter)
            {
                hasMoveY = true;
            }
        }

        if ((!hasLastMoveX || !hasLastMoveY) &&
            (!hasMoveX || !hasMoveY))
        {
            Debug.LogWarning(
                "PlayerActionArea: não encontrei pares válidos de direção no Animator. " +
                "Confira lastMoveX/lastMoveY ou moveX/moveY.",
                gameObject
            );
        }
    }

    private static Vector2 ToCardinal(Vector2 direction)
    {
        if (direction.sqrMagnitude < 0.01f)
        {
            return Vector2.down;
        }

        if (Mathf.Abs(direction.x) >
            Mathf.Abs(direction.y))
        {
            return direction.x >= 0f
                ? Vector2.right
                : Vector2.left;
        }

        return direction.y >= 0f
            ? Vector2.up
            : Vector2.down;
    }

    private void OnValidate()
    {
        forwardDistance = Mathf.Max(0.05f, forwardDistance);
        combatRadius = Mathf.Max(0.05f, combatRadius);

        toolBoxSizeFacingVertical.x =
            Mathf.Max(0.05f, toolBoxSizeFacingVertical.x);

        toolBoxSizeFacingVertical.y =
            Mathf.Max(0.05f, toolBoxSizeFacingVertical.y);
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 center = Application.isPlaying
            ? ActionCenter
            : new Vector3(
                transform.position.x + feetOffset.x +
                    ToCardinal(startingDirection).x * forwardDistance,
                transform.position.y + feetOffset.y +
                    ToCardinal(startingDirection).y * forwardDistance,
                transform.position.z
            );

        if (previewMode == PreviewMode.CombatCircle)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(center, combatRadius);
            return;
        }

        Gizmos.color = Color.yellow;

        Vector2 direction = Application.isPlaying
            ? FacingDirection
            : ToCardinal(startingDirection);

        bool horizontal =
            Mathf.Abs(direction.x) >
            Mathf.Abs(direction.y);

        Vector2 size = horizontal
            ? new Vector2(
                toolBoxSizeFacingVertical.y,
                toolBoxSizeFacingVertical.x
            )
            : toolBoxSizeFacingVertical;

        Gizmos.DrawWireCube(center, size);
    }
}
