using UnityEngine;

public class Stone : MonoBehaviour
{
    [SerializeField] private int durability = 3; 
    
    // 1. Variável para guardar o Prefab do minério/pedra quebrada
    [SerializeField] private GameObject dropItemPrefab; 

    public void TakeHit(int damage)
    {
        durability -= damage;
        Debug.Log("Pedra atingida! Durabilidade: " + durability);

        if (durability <= 0)
        {
            BreakStone();
        }
    }

    private void BreakStone()
    {
        Debug.Log("Pedra destruída!");
        
        // 2. A LINHA MÁGICA: Cria o item na exata posição em que a pedra está
        if (dropItemPrefab != null)
        {
            Instantiate(dropItemPrefab, transform.position, Quaternion.identity);
        }
        
        Destroy(gameObject); 
    }
}