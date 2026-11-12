using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Fonte única da direção e da área de ação do jogador.
/// Deve ficar no GameObject principal do Player.
/// Nenhuma ferramenta calcula posição por conta própria[cite: 3].
/// </summary>
[DefaultExecutionOrder(1000)]
public class PlayerActionArea : MonoBehaviour
{
    public enum PreviewMode
    {
        ToolRectangle,
        CombatCircle,
        GridCell
    }

    [Header("Referências")]
    [SerializeField] private Animator playerAnimator;
    [SerializeField] private Player player;

    [Tooltip("Filho vazio usado somente para mostrar visualmente o centro da área[cite: 3].")]
    [SerializeField] private Transform attackPointVisual;

    [Header("Origem nos pés e Grade")]
    [Tooltip("Deslocamento mundial do pivô do Player até a sola das botas (Ex: X = 0, Y = -0.45).")]
    [SerializeField] private Vector2 feetOffset = new Vector2(0f, -0.45f);

    [Tooltip("Tamanho do bloco da grade no seu jogo (Padrão da Unity é 1x1).")]
    [Min(0.1f)]
    [SerializeField] private float cellSize = 1f;

    [Header("Ajuste Fino por Direção (Grid)")]
    [Tooltip("Quantos blocos avançar ao olhar para a ESQUERDA ou DIREITA.")]
    [SerializeField] private int horizontalGridDistance = 1;

    [Tooltip("Quantos blocos avançar ao olhar para CIMA. Use 1 para arar no pé/atrás ou 2 para arar acima da cabeça.")]
    [SerializeField] private int upGridDistance = 1;

    [Tooltip("Quantos blocos avançar ao olhar para BAIXO. Use -1 como padrão ou 0 se estiver pulando muito longe.")]
    [SerializeField] private int downGridDistance = -1;

    [Header("Direção pelo Animator (Fallback)")]
    [SerializeField] private string lastMoveXParameter = "lastMoveX";
    [SerializeField] private string lastMoveYParameter = "lastMoveY";
    [SerializeField] private string moveXParameter = "moveX";
    [SerializeField] private string moveYParameter = "moveY";

    [Tooltip("Direção usada antes do primeiro movimento[cite: 3].")]
    [SerializeField] private Vector2 startingDirection = Vector2.down;

    [Header("Retângulo das ferramentas")]
    [Tooltip("Tamanho olhando para cima/baixo. Esquerda/direita troca os eixos[cite: 3].")]
    [SerializeField] private Vector2 toolBoxSizeFacingVertical = new Vector2(0.80f, 0.80f);

    [Header("Círculo do combate")]
    [Min(0.05f)]
    [SerializeField] private float combatRadius = 0.50f;

    [Header("Gizmo")]
    [SerializeField] private PreviewMode previewMode = PreviewMode.ToolRectangle;

    private Vector2 facingDirection = Vector2.down;
    private Vector3 lastGridCellCenter;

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

        if (player == null)
        {
            player = GetComponent<Player>();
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
    /// Retângulo compartilhado por machado e picareta[cite: 3].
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
    /// Círculo compartilhado pelo combate[cite: 3].
    /// </summary>
    public Collider2D[] GetCombatHits(LayerMask layerMask)
    {
        previewMode = PreviewMode.CombatCircle;

        RefreshFacingDirection();
        Vector3 center = CalculateCombatCenter();
        SynchronizeVisualPoint(center);

        return Physics2D.OverlapCircleAll(
            center,
            CombatHitRadius,
            layerMask
        );
    }

    // O golpe sai do corpo (não do bloco à frente dos pés, que é o das
    // ferramentas): para cima o ponto das ferramentas caía no meio do corpo
    // e para baixo longe dos pés, e a espada "passava" sem acertar.
    private float CombatHitRadius => Mathf.Max(combatRadius, 0.85f);

    private Vector3 CalculateCombatCenter()
    {
        Vector2 corpo = (Vector2)transform.position + new Vector2(0f, feetOffset.y + 0.7f);
        Vector2 dir = ToCardinal(FacingDirection);
        float alcance = dir.y > 0.5f ? 1.15f : dir.y < -0.5f ? 1.05f : 1f;
        Vector2 centro = corpo + dir * alcance;
        return new Vector3(centro.x, centro.y, transform.position.z);
    }

    /// <summary>
    /// Célula única à frente usada por enxada e regador (Com compensação independente para Cima/Baixo/Lados).
    /// </summary>
    public Vector3Int GetTargetCell(Tilemap tilemap)
    {
        previewMode = PreviewMode.GridCell;

        // Um pouco acima da sola, para "o tile onde ela pisa" ser o dos pés.
        Vector3 feetPosition = transform.position + (Vector3)feetOffset + new Vector3(0f, 0.2f, 0f);
        Vector3Int playerCell = CelulaDesenhadaEm(tilemap, feetPosition);

        int offsetX = 0;
        int offsetY = 0;

        if (Mathf.Abs(FacingDirection.x) > Mathf.Abs(FacingDirection.y))
        {
            offsetX = FacingDirection.x > 0 ? horizontalGridDistance : -horizontalGridDistance;
        }
        else
        {
            if (FacingDirection.y > 0)
            {
                offsetY = upGridDistance;
            }
            else
            {
                offsetY = downGridDistance;
            }
        }

        Vector3Int targetCell = playerCell + new Vector3Int(offsetX, offsetY, 0);

        // Posição em que o tile é realmente desenhado na tela. Como o Tile Anchor
        // deste Tilemap é (1,1), é GetCellCenterWorld que devolve esse ponto —
        // usá-lo aqui alinha o gizmo e o ponto visual com o bloco que aparece.
        Vector3 cellCenterWorld = tilemap.GetCellCenterWorld(targetCell);

        lastGridCellCenter = cellCenterWorld;
        SynchronizeVisualPoint(cellCenterWorld);

        return targetCell;
    }

    // Célula cujo tile aparece DESENHADO no ponto dado. O Tile Anchor muda de
    // tilemap para tilemap (0.5 ou 1), então o WorldToCell sozinho pode
    // devolver a célula vizinha (o alvo ficava colado num lado e longe do
    // outro). Procura, em volta, a célula com o centro desenhado mais perto.
    // Também usada pelo canalizador de Qi e pelo encaixe dos móveis.
    public static Vector3Int CelulaDesenhadaEm(Tilemap tilemap, Vector3 ponto)
    {
        Vector3Int inicial = tilemap.WorldToCell(ponto);
        Vector3Int melhor = inicial;
        float menor = float.MaxValue;
        for (int dx = -1; dx <= 1; dx++)
        {
            for (int dy = -1; dy <= 1; dy++)
            {
                Vector3Int celula = inicial + new Vector3Int(dx, dy, 0);
                Vector3 centro = tilemap.GetCellCenterWorld(celula);
                float distancia = Mathf.Max(Mathf.Abs(centro.x - ponto.x), Mathf.Abs(centro.y - ponto.y));
                if (distancia < menor)
                {
                    menor = distancia;
                    melhor = celula;
                }
            }
        }
        return melhor;
    }

    /// <summary>
    /// Posição usada por plantio e colheita[cite: 3].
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
        if (player != null && player.LastFacingVector.sqrMagnitude > 0.01f)
        {
            facingDirection = ToCardinal(player.LastFacingVector);
            return;
        }

        if (playerAnimator == null)
        {
            return;
        }

        Vector2 lastDirection = new Vector2(
            hasLastMoveX ? playerAnimator.GetFloat(lastMoveXParameter) : 0f,
            hasLastMoveY ? playerAnimator.GetFloat(lastMoveYParameter) : 0f
        );

        if (lastDirection.sqrMagnitude > 0.01f)
        {
            facingDirection = ToCardinal(lastDirection);
            return;
        }

        Vector2 movementDirection = new Vector2(
            hasMoveX ? playerAnimator.GetFloat(moveXParameter) : 0f,
            hasMoveY ? playerAnimator.GetFloat(moveYParameter) : 0f
        );

        if (movementDirection.sqrMagnitude > 0.01f)
        {
            facingDirection = ToCardinal(movementDirection);
        }
    }

    private Vector3 CalculateActionCenter()
    {
        Vector2 baseFeetPosition = new Vector2(transform.position.x, transform.position.y) + feetOffset;
        
        float offsetX = 0f;
        float offsetY = 0f;

        if (Mathf.Abs(FacingDirection.x) > Mathf.Abs(FacingDirection.y))
        {
            offsetX = (FacingDirection.x > 0 ? horizontalGridDistance : -horizontalGridDistance) * cellSize;
        }
        else
        {
            if (FacingDirection.y > 0)
            {
                offsetY = upGridDistance * cellSize;
            }
            else
            {
                offsetY = downGridDistance * cellSize;
            }
        }

        return new Vector3(
            baseFeetPosition.x + offsetX,
            baseFeetPosition.y + offsetY,
            transform.position.z
        );
    }

    private Vector2 CalculateToolBoxSize()
    {
        bool horizontal = Mathf.Abs(facingDirection.x) > Mathf.Abs(facingDirection.y);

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

        foreach (AnimatorControllerParameter parameter in playerAnimator.parameters)
        {
            if (parameter.type != AnimatorControllerParameterType.Float)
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
    }

    private static Vector2 ToCardinal(Vector2 direction)
    {
        if (direction.sqrMagnitude < 0.01f)
        {
            return Vector2.down;
        }

        if (Mathf.Abs(direction.x) > Mathf.Abs(direction.y))
        {
            return direction.x >= 0f ? Vector2.right : Vector2.left;
        }

        return direction.y >= 0f ? Vector2.up : Vector2.down;
    }

    private void OnValidate()
    {
        cellSize = Mathf.Max(0.1f, cellSize);
        combatRadius = Mathf.Max(0.05f, combatRadius);

        toolBoxSizeFacingVertical.x = Mathf.Max(0.05f, toolBoxSizeFacingVertical.x);
        toolBoxSizeFacingVertical.y = Mathf.Max(0.05f, toolBoxSizeFacingVertical.y);
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 center = Application.isPlaying
            ? ActionCenter
            : new Vector3(
                transform.position.x + feetOffset.x + ToCardinal(startingDirection).x * cellSize,
                transform.position.y + feetOffset.y + ToCardinal(startingDirection).y * cellSize,
                transform.position.z
            );

        if (previewMode == PreviewMode.CombatCircle)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(Application.isPlaying ? CalculateCombatCenter() : center, CombatHitRadius);
            return;
        }

        if (previewMode == PreviewMode.GridCell)
        {
            // Posição real usada pela enxada/regador (a mesma célula do SetTile).
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireCube(lastGridCellCenter, new Vector3(cellSize, cellSize, 0f));
            return;
        }

        Gizmos.color = Color.yellow;

        Vector2 direction = Application.isPlaying
            ? FacingDirection
            : ToCardinal(startingDirection);

        bool horizontal = Mathf.Abs(direction.x) > Mathf.Abs(direction.y);

        Vector2 size = horizontal
            ? new Vector2(toolBoxSizeFacingVertical.y, toolBoxSizeFacingVertical.x)
            : toolBoxSizeFacingVertical;

        Gizmos.DrawWireCube(center, size);
    }
}