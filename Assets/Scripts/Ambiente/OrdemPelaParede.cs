using UnityEngine;
using UnityEngine.Rendering;

// Casas, loja e escola têm o pivô na base do desenho, mas a parede sólida
// (o colisor) começa um pouco acima, por causa dos degraus e da frente
// andável. Quando a jogadora encostava na frente da casa, os pés dela ficavam
// acima da base do desenho e o jogo achava que ela estava "atrás": a parede
// cobria as pernas dela.
//
// Solução igual à da jogadora (OrdemPelosPes): o desenho original continua lá,
// mas invisível; uma cópia é desenhada dentro de um SortingGroup posto no meio
// da parede. Na frente da parede = na frente da casa; atrás = atrás.
[RequireComponent(typeof(SpriteRenderer))]
public class OrdemPelaParede : MonoBehaviour
{
    private SpriteRenderer original;
    private SpriteRenderer copia;

    // Põe o componente se o colisor sólido do objeto começar bem acima da
    // base do desenho (casas). Árvores, poço, móveis etc. não precisam.
    public static void SeNecessario(SpriteRenderer sr)
    {
        if (sr == null || sr.sprite == null || sr.GetComponent<OrdemPelaParede>() != null) return;
        var caixa = sr.GetComponent<BoxCollider2D>();
        if (caixa == null || caixa.isTrigger || !caixa.enabled) return;

        float escalaY = sr.transform.lossyScale.y;
        float baseDesenho = sr.transform.position.y + (sr.sprite.bounds.min.y) * escalaY;
        float baseParede = sr.transform.position.y + (caixa.offset.y - caixa.size.y * 0.5f) * escalaY;
        if (baseParede - baseDesenho < 0.3f) return;

        sr.gameObject.AddComponent<OrdemPelaParede>();
    }

    private void Awake()
    {
        original = GetComponent<SpriteRenderer>();
        var caixa = GetComponent<BoxCollider2D>();

        // Ponto de ordem: meio da parede (seguro dos dois lados: quem encosta
        // na frente fica abaixo dele, quem passa atrás do telhado fica acima).
        var ponto = new GameObject("Ordem pela parede");
        ponto.transform.SetParent(transform, false);
        ponto.transform.localPosition = new Vector3(caixa.offset.x, caixa.offset.y, 0f);
        var grupo = ponto.AddComponent<SortingGroup>();
        grupo.sortingLayerID = original.sortingLayerID;
        grupo.sortingOrder = original.sortingOrder;

        var desenho = new GameObject("Desenho");
        desenho.transform.SetParent(ponto.transform, false);
        desenho.transform.localPosition = new Vector3(-caixa.offset.x, -caixa.offset.y, 0f);
        copia = desenho.AddComponent<SpriteRenderer>();
        copia.drawMode = original.drawMode;
        if (original.drawMode != SpriteDrawMode.Simple) copia.size = original.size;

        original.forceRenderingOff = true;   // continua existindo, só não desenha
        Copiar();
    }

    private void LateUpdate()
    {
        Copiar();
    }

    private void Copiar()
    {
        copia.sprite = original.sprite;
        copia.flipX = original.flipX;
        copia.flipY = original.flipY;
        copia.color = original.color;
        copia.enabled = original.enabled;
        copia.sharedMaterial = original.sharedMaterial;
    }

    private void OnDestroy()
    {
        if (original != null) original.forceRenderingOff = false;
    }
}
