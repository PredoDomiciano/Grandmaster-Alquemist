using UnityEngine;

public class TreeObject : MonoBehaviour
{
    // O SerializeField deixa você digitar a vida da árvore lá no Inspector!
    [SerializeField] private int durability = 5; 

    public void TakeHit(int damage)
    {
        durability -= damage;
        Debug.Log("Árvore atingida! Durabilidade: " + durability);

        // Se você tiver uma animação da árvore tremendo ou folhas caindo, o gatilho iria aqui!

        if (durability <= 0)
        {
            BreakTree();
        }
    }

    private void BreakTree()
    {
        Debug.Log("Árvore destruída!");
        
        // No futuro, aqui vai o código para spawnar o item de madeira no chão
        
        Destroy(gameObject); // Destrói a árvore da cena
    }
}