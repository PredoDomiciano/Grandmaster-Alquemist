using UnityEngine;

public class TreeObject : MonoBehaviour
{
    [SerializeField] private int durability = 5; 
    
    // 1. Variável para guardar o Prefab da madeira
    [SerializeField] private GameObject dropItemPrefab; 

    public void TakeHit(int damage)
    {
        durability -= damage;
        Debug.Log("Árvore atingida! Durabilidade: " + durability);

        if (durability <= 0)
        {
            BreakTree();
        }
    }

    private void BreakTree()
    {
        Debug.Log("Árvore destruída!");
        
        // 2. A LINHA MÁGICA: Cria o item na exata posição em que a árvore está, sem rotação
        if (dropItemPrefab != null)
        {
            Instantiate(dropItemPrefab, transform.position, Quaternion.identity);
        }
        
        Destroy(gameObject); 
    }
}