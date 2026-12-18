using System.Collections;
using UnityEngine;

public class TreeObject : MonoBehaviour
{
    [SerializeField] protected int durability = 5;

    // 1. Variável para guardar o Prefab da madeira
    [SerializeField] protected GameObject dropItemPrefab;
    [Min(1)] [SerializeField] protected int minimoDrops = 7;
    [Min(1)] [SerializeField] protected int maximoDrops = 10;

    [Header("Efeito da machadada")]
    [SerializeField] private float grausBalanco = 1.5f;   // a copa só estremece de leve
    [SerializeField] private int lascasPorGolpe = 6;
    [SerializeField] private int folhasPorGolpe = 3;

    [Header("Queda da árvore")]
    [SerializeField] private float duracaoQueda = 0.8f;
    [SerializeField] private float grausDeitada = 86f;
    [SerializeField] private float grausAntesDeCair = 3f;

    private Coroutine balanco;
    protected bool caindo;

    public virtual void TakeHit(int damage)
    {
        if (caindo) return;

        durability -= damage;

        bool quebrou = durability <= 0;
        SoltarLascas(quebrou);

        if (quebrou)
        {
            StartCoroutine(Cair());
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

    // A árvore range, tomba para o lado oposto ao machado, quica ao bater no
    // chão e só então some e solta o material, no meio do tronco caído.
    private IEnumerator Cair()
    {
        caindo = true;
        foreach (Collider2D colisor in GetComponentsInChildren<Collider2D>()) colisor.enabled = false;
        foreach (BalancoRosa vento in GetComponentsInChildren<BalancoRosa>()) vento.enabled = false;
        foreach (AnimacaoSprite vento in GetComponentsInChildren<AnimacaoSprite>()) vento.enabled = false;
        foreach (PetalasCaindo petalas in GetComponentsInChildren<PetalasCaindo>()) petalas.enabled = false;
        if (balanco != null) StopCoroutine(balanco);

        SpriteRenderer desenho = GetComponentInChildren<SpriteRenderer>();
        float lado = -EfeitoImpacto.LadoDaJogadora(transform.position);
        if (desenho == null)
        {
            SoltarMaterial(Vector3.zero, 0f);
            yield break;
        }

        Transform arvore = desenho.transform;
        arvore.localRotation = Quaternion.identity;
        Material material = desenho.sharedMaterial;
        float altura = desenho.bounds.size.y;

        // Range: inclina um pouco para o lado contrário antes de ceder.
        Sons.Tocar("arvore_range", 0.7f, 0.04f);   // rangido + vento das folhas, dura a queda toda
        for (float t = 0f; t < 0.2f; t += Time.deltaTime)
        {
            Inclinar(arvore, lado, -grausAntesDeCair * Mathf.Sin(t / 0.2f * Mathf.PI));
            yield return null;
        }

        // Queda: começa devagar e acelera, como um tronco pesado.
        for (float t = 0f; t < duracaoQueda; t += Time.deltaTime)
        {
            float k = t / duracaoQueda;
            Inclinar(arvore, lado, grausDeitada * k * k * k);
            yield return null;
        }

        Sons.Tocar("arvore_tomba", 0.9f, 0.04f);   // bateu no chão
        Vector3 direcao = new Vector3(lado, 0f, 0f);
        for (float k = 0.25f; k <= 1f; k += 0.25f)
        {
            EfeitoImpacto.Poeira(transform.position + direcao * altura * k, 5, material);
        }
        EfeitoImpacto.Folhas(transform.position + direcao * altura * 0.8f + Vector3.up, folhasPorGolpe * 3, material);

        // Quique: o tronco sobe um pouco depois de bater.
        for (float t = 0f; t < 0.24f; t += Time.deltaTime)
        {
            Inclinar(arvore, lado, grausDeitada - 7f * Mathf.Sin(t / 0.24f * Mathf.PI));
            yield return null;
        }
        Inclinar(arvore, lado, grausDeitada);

        // Some aos poucos, e o material salta de onde o tronco estava.
        Color cor = desenho.color;
        for (float t = 0f; t < 0.35f; t += Time.deltaTime)
        {
            cor.a = 1f - t / 0.35f;
            desenho.color = cor;
            yield return null;
        }

        SoltarMaterial(direcao, altura);
    }

    // Graus para o lado da queda, girando pela base do tronco.
    private static void Inclinar(Transform arvore, float lado, float graus)
    {
        arvore.localRotation = Quaternion.Euler(0f, 0f, -lado * graus);
    }

    // Quantidade sorteada, espalhada ao longo do tronco caído.
    private void SoltarMaterial(Vector3 direcao, float altura)
    {
        int quantidade = dropItemPrefab != null ? Random.Range(minimoDrops, maximoDrops + 1) : 0;
        for (int i = 0; i < quantidade; i++)
        {
            float ao = (i + 1f) / (quantidade + 1f);
            Vector3 ponto = transform.position + direcao * altura * ao + new Vector3(0f, 0.2f, 0f);
            AnimacaoDrop.Soltar(dropItemPrefab, AnimacaoDrop.Livre(ponto) ? ponto : transform.position);
        }

        Destroy(gameObject);
    }
}
