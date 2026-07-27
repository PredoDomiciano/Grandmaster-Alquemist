using UnityEngine;
using UnityEngine.InputSystem;

public class ToolManager : MonoBehaviour
{
    private Player player; 
    private Animator myAnimator;
    private PlayerHealth playerHealth;
    private PlayerControls playerControls;

    [Header("Custos de Energia")]
    public int axeCost = 2;
    public int hoeCost = 2;
    public int pickaxeCost = 2;
    public int wateringCanCost = 2;

    private void Awake()
    {
        player = GetComponent<Player>();
        myAnimator = GetComponent<Animator>();
        playerHealth = GetComponent<PlayerHealth>();
        playerControls = new PlayerControls();
    }

    private void OnEnable()
    {
        playerControls.Enable();
        // Conecta cada botão a uma função que diz qual ferramenta usar
        playerControls.Player.Axe.started += OnAxe;
        playerControls.Player.Hoe.started += OnHoe;
        playerControls.Player.Mine.started += OnMine;
        playerControls.Player.Water.started += OnWater;
    }

    private void OnDisable()
    {
        playerControls.Player.Axe.started -= OnAxe;
        playerControls.Player.Hoe.started -= OnHoe;
        playerControls.Player.Mine.started -= OnMine;
        playerControls.Player.Water.started -= OnWater;
        playerControls.Disable();
    }

    // --- FUNÇÕES DOS BOTÕES ---
    private void OnAxe(InputAction.CallbackContext context) { TryUseTool(axeCost, "UseAxe"); }
    private void OnHoe(InputAction.CallbackContext context) { TryUseTool(hoeCost, "UseHoe"); }
    private void OnMine(InputAction.CallbackContext context) { TryUseTool(pickaxeCost, "UsePickaxe"); }
    private void OnWater(InputAction.CallbackContext context) { TryUseTool(wateringCanCost, "UseWateringCan"); }

    // --- O CÉREBRO DO GERENCIADOR ---
    // Essa função serve para TODAS as ferramentas. Ela recebe o custo e o nome da animação.
    private void TryUseTool(int staminaCost, string animationTrigger)
    {
        if (player.isDead || player.isAttacking) return; 

        // Tenta gastar a estamina centralizada
        if (playerHealth.UseToolStamina(staminaCost))
        {
            player.isAttacking = true; 
            myAnimator.SetTrigger(animationTrigger); 
        }
    }
}