using UnityEngine;

public class Stone : MonoBehaviour
{
    [SerializeField] private int durability = 3; // Quantos hits a pedra aguenta

    public void TakeHit(int damage)
    {
        durability -= damage;
        Debug.Log("Pedra atingida! Durabilidade: " + durability);

        // Se você tiver uma animação da pedra tremendo ou soltando faísca, o gatilho iria aqui!

        if (durability <= 0)
        {
            BreakStone();
        }
    }

    private void BreakStone()
    {
        Debug.Log("Pedra destruída!");
        
        // No futuro, aqui vai o código para spawnar o item de pedra/minério no chão
        
        Destroy(gameObject); // Destrói a pedra da cena
    }
}