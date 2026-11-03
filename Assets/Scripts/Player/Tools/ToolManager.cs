using UnityEngine;

[RequireComponent(typeof(Player))]
[RequireComponent(typeof(PlayerHealth))]
[RequireComponent(typeof(Animator))]
public class ToolManager : MonoBehaviour
{
    [Header("Custos de Estamina")]
    [Min(0)]
    [SerializeField] private int axeCost = 2;
    [Min(0)]
    [SerializeField] private int hoeCost = 2;
    [Min(0)]
    [SerializeField] private int pickaxeCost = 2;
    [Min(0)]
    [SerializeField] private int wateringCanCost = 2;

    private Player player;
    private PlayerHealth playerHealth;
    private Animator animator;

    private void Awake()
    {
        player = GetComponent<Player>();
        playerHealth = GetComponent<PlayerHealth>();
        animator = GetComponent<Animator>();
    }

    // As ferramentas só são usadas pela hotbar (UsarItemDaMao, clique com a
    // ferramenta na mão). Os atalhos antigos de teclado foram tirados: o Z,
    // por exemplo, agora é a espada voadora. A espada não passa por aqui (é o
    // PlayerCombat).
    public void UsarFerramenta(TipoFerramenta tipo)
    {
        switch (tipo)
        {
            case TipoFerramenta.Machado: TryUseTool(axeCost, "UseAxe"); break;
            case TipoFerramenta.Enxada: TryUseTool(hoeCost, "UseHoe"); break;
            case TipoFerramenta.Picareta: TryUseTool(pickaxeCost, "UsePickaxe"); break;
            case TipoFerramenta.Regador: TryUseTool(wateringCanCost, "UseWateringCan"); break;
        }
    }

    private void TryUseTool(int staminaCost, string animationTrigger)
    {
        if (GamePauseManager.Instance != null &&
            GamePauseManager.Instance.IsPaused)
        {
            return;
        }

        // Só atualiza a direção se o jogador realmente vai começar a ação agora.
        // Se ele já estiver ocupado (outra ferramenta/ataque em andamento), essa
        // chamada seria descartada mas ainda contaminaria a direção da ação atual.
        if (!player.CanAct)
        {
            return;
        }

        player.RefreshFacingFromCurrentInput();

        if (!player.TryBeginAction())
        {
            return;
        }

        if (!playerHealth.UseToolStamina(staminaCost))
        {
            player.EndAction();
            Debug.Log("Estamina insuficiente.");
            return;
        }

        animator.SetTrigger(animationTrigger);
    }
}
