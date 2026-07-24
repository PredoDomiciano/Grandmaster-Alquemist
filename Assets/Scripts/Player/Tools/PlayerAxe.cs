using UnityEngine;
using System.Collections.Generic;

public class PlayerAxe : MonoBehaviour
{
    private Player player; 
    private Animator myAnimator;
    private PlayerControls playerControls;

    private void Awake()
    {
        player = GetComponent<Player>();
        myAnimator = GetComponent<Animator>();
        playerControls = new PlayerControls();
    }

    private void OnEnable()
    {
        playerControls.Enable();
        // Lembrar de criar a ação "Axe" no seu arquivo de controles
        playerControls.Player.Axe.started += AxeInput; 
    }

    private void OnDisable()
    {
        playerControls.Player.Axe.started -= AxeInput;
        playerControls.Disable();
    }

    private void AxeInput(UnityEngine.InputSystem.InputAction.CallbackContext context)
    {
        if (player.isDead || player.isAttacking) 
        {
            return; 
        }
        player.isAttacking = true; 
        myAnimator.SetTrigger("UseAxe"); 
    }

    // Função chamada pelo Animation Event no frame em que o machado bate
    public void UseAxeHit()
    {
        // Cria o círculo de impacto (usando o raio de 1f que já funcionou antes)
        Collider2D[] hitObjects = Physics2D.OverlapCircleAll(player.attackPoint.position, 1f);
        
        // Lista para evitar dano duplo se a árvore tiver mais de um colisor
        List<TreeObject> arvoresAcertadas = new List<TreeObject>();

        foreach (Collider2D obj in hitObjects)
        {
            if (obj.CompareTag("Tree"))
            {
                TreeObject tree = obj.GetComponent<TreeObject>();
                
                if (tree != null && !arvoresAcertadas.Contains(tree))
                {
                    tree.TakeHit(1); 
                    arvoresAcertadas.Add(tree); 
                }
            }
        }
    }
}