using UnityEngine;
using UnityEngine.SceneManagement;

// Faz todos os sprites da cena serem ordenados pela base (pivô) e não pelo
// centro. Sem isso, objetos altos (árvores, casas) usam o meio do desenho
// para decidir quem fica na frente, e a personagem aparece por cima do
// tronco mesmo estando atrás dele.
public static class OrdenarPelaBase
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Iniciar()
    {
        Aplicar();
        SceneManager.sceneLoaded += (cena, modo) => Aplicar();
    }

    private static void Aplicar()
    {
        foreach (SpriteRenderer sr in Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            sr.spriteSortPoint = SpriteSortPoint.Pivot;
        }

        // A jogadora é ordenada pelos pés (o pivô dela fica no meio do corpo)
        // e ganha o marcador do quadrado que a enxada/regador vão atingir.
        foreach (Player jogadora in Object.FindObjectsByType<Player>(FindObjectsSortMode.None))
        {
            if (jogadora.GetComponent<OrdemPelosPes>() == null) jogadora.gameObject.AddComponent<OrdemPelosPes>();
            if (jogadora.GetComponent<MarcadorAlvo>() == null) jogadora.gameObject.AddComponent<MarcadorAlvo>();
            if (jogadora.GetComponent<UsarItemDaMao>() == null) jogadora.gameObject.AddComponent<UsarItemDaMao>();
        }
    }
}
