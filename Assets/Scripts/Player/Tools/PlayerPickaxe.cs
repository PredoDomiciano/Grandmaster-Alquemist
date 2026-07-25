using UnityEngine;
using System.Collections.Generic;

public class PlayerPickaxe : MonoBehaviour
{
    private Player player; 
    private Animator myAnimator;
    private PlayerControls playerControls;

    [Header("Configurações da Picareta")]
    public Vector2 boxSize = new Vector2(0.8f, 1.2f); // Tamanho base (Retângulo em pé)

    private void Awake()
    {
        player = GetComponent<Player>();
        myAnimator = GetComponent<Animator>();
        playerControls = new PlayerControls();
    }

    private void OnEnable()
    {
        playerControls.Enable();
        playerControls.Player.Mine.started += MineInput; 
    }

    private void OnDisable()
    {
        playerControls.Player.Mine.started -= MineInput;
        playerControls.Disable();
    }

    private void MineInput(UnityEngine.InputSystem.InputAction.CallbackContext context)
    {
        if (player.isDead || player.isAttacking) 
        {
            return; 
        }

        player.isAttacking = true; 
        myAnimator.SetTrigger("UsePickaxe");
    }

    // --- LÓGICA DO RETÂNGULO ---
    // Essa função vira o retângulo dependendo de onde o attackPoint está
    private Vector2 GetAdjustedBoxSize()
    {
        // Se o attackPoint está nos lados (posição X não é zero)
        if (Mathf.Abs(player.attackPoint.localPosition.x) > 0.1f)
        {
            // Inverte os valores: a altura vira largura, deitando a caixa para frente!
            return new Vector2(boxSize.y, boxSize.x);
        }
        
        // Se estiver olhando para cima ou para baixo, mantém em pé
        return boxSize;
    }

    public void UsePickaxeHit()
    {
        // Pega o tamanho já girado corretamente
        Vector2 finalBoxSize = GetAdjustedBoxSize();

        // Usa o tamanho ajustado para bater
        Collider2D[] hitObjects = Physics2D.OverlapBoxAll(player.attackPoint.position, finalBoxSize, 0f);
        
        List<Stone> pedrasAcertadas = new List<Stone>();

        foreach (Collider2D obj in hitObjects)
        {
            if (obj.CompareTag("Stone"))
            {
                Stone stone = obj.GetComponent<Stone>();
                
                if (stone != null && !pedrasAcertadas.Contains(stone))
                {
                    stone.TakeHit(1); 
                    pedrasAcertadas.Add(stone); 
                }
            }
        }
    }

    // --- DESENHO DO HITBOX ---
    private void OnDrawGizmosSelected()
    {
        // Garante que o editor ache o script do Player mesmo com o jogo parado
        Player p = player;
        if (p == null) p = GetComponent<Player>();
        
        if (p == null || p.attackPoint == null) return;

        Gizmos.color = Color.cyan;

        // Desenha a caixa usando a mesma lógica para virar de lado no Editor!
        Vector2 drawBoxSize = boxSize;
        if (Mathf.Abs(p.attackPoint.localPosition.x) > 0.1f)
        {
            drawBoxSize = new Vector2(boxSize.y, boxSize.x);
        }

        Gizmos.DrawWireCube(p.attackPoint.position, drawBoxSize);
    }
}