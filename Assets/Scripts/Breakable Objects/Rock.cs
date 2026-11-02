using UnityEngine;

public class Stone : MonoBehaviour
{
    [SerializeField] private int durability = 3; 
    
    // 1. Variável para guardar o Prefab do minério/pedra quebrada
    [SerializeField] private GameObject dropItemPrefab; 

    // Usado pela masmorra: cada tipo de minério solta o seu próprio item.
    public void DefinirDrop(GameObject novoDrop)
    {
        dropItemPrefab = novoDrop;
    }

    // Quantos golpes de picareta aguenta (as pedrinhas de enfeite: 1).
    public void DefinirResistencia(int golpes)
    {
        durability = Mathf.Max(1, golpes);
    }

    [Header("Efeito da picaretada")]
    [SerializeField] private int lascasPorGolpe = 7;

    private Coroutine tremor;

    public void TakeHit(int damage)
    {
        durability -= damage;
        Debug.Log("Pedra atingida! Durabilidade: " + durability);

        bool quebrou = durability <= 0;
        SoltarLascas(quebrou);

        if (quebrou)
        {
            BreakStone();
        }
    }

    // Lascas de pedra pulam do lado em que a picareta bateu, sobe um pouco de
    // poeira e a pedra treme 1 px (sem girar: pedra não balança).
    private void SoltarLascas(bool quebrou)
    {
        SpriteRenderer desenho = GetComponentInChildren<SpriteRenderer>();
        Material material = desenho != null ? desenho.sharedMaterial : null;
        float lado = EfeitoImpacto.LadoDaJogadora(transform.position);
        float meio = desenho != null ? desenho.bounds.extents.y : 0.5f;

        Vector3 impacto = transform.position + new Vector3(lado * 0.35f, meio, 0f);
        EfeitoImpacto.Lascas(impacto, EfeitoImpacto.CoresPedra, quebrou ? lascasPorGolpe * 3 : lascasPorGolpe, lado, material);
        EfeitoImpacto.Poeira(transform.position + new Vector3(0f, meio * 0.6f, 0f), quebrou ? 8 : 3, material);

        if (!quebrou && desenho != null)
        {
            Transform alvo = desenho.transform;
            if (tremor != null)
            {
                StopCoroutine(tremor);
                alvo.localPosition = posicaoOriginal;   // golpe no meio do tremor: volta ao lugar
            }
            else
            {
                posicaoOriginal = alvo.localPosition;
            }
            tremor = StartCoroutine(TremerEVoltar(alvo));
        }
    }

    private Vector3 posicaoOriginal;

    private System.Collections.IEnumerator TremerEVoltar(Transform alvo)
    {
        yield return EfeitoImpacto.Tremer(alvo, 1f, 0.15f);
        tremor = null;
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