using UnityEngine;
using System.Collections.Generic;

public class PlayerPickaxe : MonoBehaviour
{
    private Player player; // Referência ao script principal para acessar as travas e o attackPoint
    private Animator myAnimator;
    private PlayerControls playerControls;

    private void Awake()
    {
        // Pega os componentes que já estão no mesmo objeto da Player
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
        // Verifica as travas LÁ NO SCRIPT PRINCIPAL
        if (player.isDead || player.isAttacking) 
        {
            return; 
        }

        player.isAttacking = true; // Tranca o cadeado no script principal
        myAnimator.SetTrigger("UsePickaxe");
    }

    // A Animação no Unity vai continuar chamando essa função normalmente, 
    // pois o script está no mesmo objeto do Animator!
    public void UsePickaxeHit()
    {
        // Puxa a posição do attackPoint lá do script principal
        Collider2D[] hitObjects = Physics2D.OverlapCircleAll(player.attackPoint.position, 1f);
        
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
}