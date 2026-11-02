using UnityEngine;

public class TreeObject : MonoBehaviour
{
    [SerializeField] private int durability = 5;

    // 1. Variável para guardar o Prefab da madeira
    [SerializeField] private GameObject dropItemPrefab;

    [Header("Efeito da machadada")]
    [SerializeField] private float grausBalanco = 1.5f;   // a copa só estremece de leve
    [SerializeField] private int lascasPorGolpe = 6;
    [SerializeField] private int folhasPorGolpe = 3;

    private Coroutine balanco;

    public void TakeHit(int damage)
    {
        durability -= damage;
        Debug.Log("Árvore atingida! Durabilidade: " + durability);

        bool quebrou = durability <= 0;
        SoltarLascas(quebrou);

        if (quebrou)
        {
            BreakTree();
        }
    }

    // Lascas de madeira saem do tronco do lado em que o machado bateu, algumas
    // folhas caem da copa e a árvore estremece um pouquinho.
    private void SoltarLascas(bool quebrou)
    {
        SpriteRenderer desenho = GetComponentInChildren<SpriteRenderer>();
        Material material = desenho != null ? desenho.sharedMaterial : null;
        float lado = EfeitoImpacto.LadoDaJogadora(transform.position);

        Vector3 tronco = transform.position + new Vector3(lado * 0.3f, 0.5f, 0f);
        EfeitoImpacto.Lascas(tronco, EfeitoImpacto.CoresMadeira, quebrou ? lascasPorGolpe * 3 : lascasPorGolpe, lado, material);

        if (desenho != null)
        {
            Vector3 copa = new Vector3(desenho.bounds.center.x, desenho.bounds.max.y - 1f, 0f);
            EfeitoImpacto.Folhas(copa, quebrou ? folhasPorGolpe * 4 : folhasPorGolpe, material);

            if (!quebrou)
            {
                if (balanco != null)
                {
                    StopCoroutine(balanco);
                    desenho.transform.localRotation = Quaternion.identity;
                }
                balanco = StartCoroutine(EfeitoImpacto.Balancar(desenho.transform, grausBalanco, 0.3f, -lado));
            }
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
