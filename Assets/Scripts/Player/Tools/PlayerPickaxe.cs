using UnityEngine;
using System.Collections.Generic;

public class PlayerPickaxe : MonoBehaviour
{
    private Player player; 

    [Header("Configurações da Picareta")]
    public Vector2 boxSize = new Vector2(0.8f, 1.2f); 

    private void Awake()
    {
        player = GetComponent<Player>();
    }

    private Vector2 GetAdjustedBoxSize()
    {
        if (Mathf.Abs(player.attackPoint.localPosition.x) > 0.1f)
        {
            return new Vector2(boxSize.y, boxSize.x);
        }
        return boxSize;
    }

    public void UsePickaxeHit()
    {
        Vector2 finalBoxSize = GetAdjustedBoxSize();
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

    private void OnDrawGizmosSelected()
    {
        Player p = player;
        if (p == null) p = GetComponent<Player>();
        
        if (p == null || p.attackPoint == null) return;

        Gizmos.color = Color.cyan;
        Vector2 drawBoxSize = boxSize;
        
        if (Mathf.Abs(p.attackPoint.localPosition.x) > 0.1f)
        {
            drawBoxSize = new Vector2(boxSize.y, boxSize.x);
        }

        Gizmos.DrawWireCube(p.attackPoint.position, drawBoxSize);
    }
}