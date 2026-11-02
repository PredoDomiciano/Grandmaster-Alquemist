using UnityEngine;

// Moita de mato decorativa: a jogadora atravessa, mas um golpe de espada
// corta tudo, soltando pedacinhos de folha.
public class MatoCortavel : MonoBehaviour
{
    public void Cortar()
    {
        SpriteRenderer desenho = GetComponentInChildren<SpriteRenderer>();
        Material material = desenho != null ? desenho.sharedMaterial : null;
        float lado = -EfeitoImpacto.LadoDaJogadora(transform.position);   // voa para longe da espada
        Vector3 meio = transform.position + new Vector3(0f, 0.4f, 0f);

        EfeitoImpacto.Lascas(meio, EfeitoImpacto.CoresFolha, 12, lado, material);
        EfeitoImpacto.Folhas(meio + new Vector3(0f, 0.4f, 0f), 5, material);
        Destroy(gameObject);
    }
}
