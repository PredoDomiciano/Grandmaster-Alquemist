using UnityEngine;
using UnityEngine.Rendering;

// O desenho da jogadora tem o pivô no meio do corpo (~1 unidade acima dos
// pés), enquanto casas, árvores e objetos são ordenados pela base. Com isso o
// jogo achava que ela estava "atrás" de tudo o que ficava logo acima dos pés,
// e a parede de uma casa aparecia por cima dela (parecia que ela entrava na
// construção).
//
// Solução sem mexer nas animações: o SpriteRenderer original continua sendo
// animado, mas fica invisível; uma cópia dele é desenhada dentro de um
// SortingGroup posicionado nos pés, e é essa posição que decide quem fica
// na frente.
//
// Roda depois da AparenciaJogador (ordem 1000), para copiar o quadro já trocado pela skin.
[RequireComponent(typeof(SpriteRenderer))]
[DefaultExecutionOrder(1100)]
public class OrdemPelosPes : MonoBehaviour
{
    [Tooltip("Do pivô até a sola das botas (o mesmo valor do feetOffset do PlayerActionArea).")]
    [SerializeField] private float alturaDosPes = -1.05f;

    private SpriteRenderer original;
    private SpriteRenderer copia;

    private void Awake()
    {
        original = GetComponent<SpriteRenderer>();

        var pontoDeOrdem = new GameObject("Ordem pelos pes");
        pontoDeOrdem.transform.SetParent(transform, false);
        pontoDeOrdem.transform.localPosition = new Vector3(0f, alturaDosPes, 0f);
        var grupo = pontoDeOrdem.AddComponent<SortingGroup>();
        grupo.sortingLayerID = original.sortingLayerID;
        grupo.sortingOrder = original.sortingOrder;

        var visual = new GameObject("Visual");
        visual.transform.SetParent(pontoDeOrdem.transform, false);
        visual.transform.localPosition = new Vector3(0f, -alturaDosPes, 0f);
        copia = visual.AddComponent<SpriteRenderer>();
        copia.sharedMaterial = original.sharedMaterial;

        original.forceRenderingOff = true;   // continua animado, só não desenha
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
        copia.transform.localScale = Vector3.one;
    }

    private void OnDestroy()
    {
        if (original != null)
        {
            original.forceRenderingOff = false;
        }
    }
}
