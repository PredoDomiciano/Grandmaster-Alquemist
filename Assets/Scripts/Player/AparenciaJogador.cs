using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Veste a jogadora com a skin escolhida na tela de criação (EstadoMundo.Atual.skin).
// O Animator e o código da pesca continuam pondo os quadros da arte atual (MCFem) no
// SpriteRenderer; depois deles (LateUpdate), este componente troca o quadro pelo de
// mesmo nome da skin. Assim nenhuma animação, clipe ou prefab precisa ser refeito.
// Quadro sem par na skin (ou save antigo, sem skin) fica com a arte de sempre.
[DefaultExecutionOrder(1000)]
public class AparenciaJogador : MonoBehaviour
{
    private SpriteRenderer corpo;
    private Dictionary<Sprite, Sprite> mapa;
    private Sprite ultimoOriginal, ultimaTroca;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Iniciar()
    {
        SceneManager.sceneLoaded += (cena, modo) => Vestir();
    }

    // Também chamada pela tela de criação, se um dia o jogo começar na mesma cena.
    public static void Vestir()
    {
        Player jogadora = Object.FindAnyObjectByType<Player>();
        if (jogadora == null) return;

        SkinJogador skin = SkinJogador.Carregar(EstadoMundo.Atual != null ? EstadoMundo.Atual.skin : null);
        var atual = jogadora.GetComponent<AparenciaJogador>();
        if (skin == null || skin.Mapa.Count == 0)
        {
            if (atual != null) Destroy(atual);
            return;
        }
        if (atual == null) atual = jogadora.gameObject.AddComponent<AparenciaJogador>();
        atual.corpo = jogadora.Corpo;
        atual.mapa = skin.Mapa;
        atual.ultimoOriginal = atual.ultimaTroca = null;
    }

    private void LateUpdate()
    {
        if (corpo == null || mapa == null) return;
        Sprite agora = corpo.sprite;
        if (agora == null || agora == ultimaTroca) return;   // ninguém mexeu desde a última troca

        if (agora != ultimoOriginal)
        {
            ultimoOriginal = agora;
            ultimaTroca = mapa.TryGetValue(agora, out Sprite troca) ? troca : agora;
        }
        corpo.sprite = ultimaTroca;
    }
}
