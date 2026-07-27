using UnityEngine;
using System.Collections.Generic;

public class PlayerAxe : MonoBehaviour
{
    private Player player; 

    private void Awake()
    {
        player = GetComponent<Player>();
    }

    // Função chamada APENAS pelo Animation Event no frame em que o machado bate.
    // O botão, a estamina e a animação já foram resolvidos pelo ToolManager!
    public void UseAxeHit()
    {
        Collider2D[] hitObjects = Physics2D.OverlapCircleAll(player.attackPoint.position, 1f);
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