using UnityEngine;
using UnityEngine.SceneManagement;

// Faz a jogadora chegar pelo lugar certo ao trocar de cena. Antes ela sempre
// aparecia onde está posicionada em cada cena (na fazenda, perto da casa),
// mesmo vindo da pedreira. Agora:
//  - quem sai por uma saída (SceneTransition) anota a cena de origem;
//  - na cena nova, ela aparece logo depois da saída que leva de volta para
//    a origem, um pouco para dentro do mapa;
//  - saindo da masmorra, aparece na frente do portal da pedreira.
// Morrer/dormir não anotam origem, então continuam levando para casa.
public static class ChegadaEntreCenas
{
    private static string origem;

    public static void AnotarOrigem(string cena) => origem = cena;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Iniciar()
    {
        SceneManager.sceneLoaded += (cena, modo) => Posicionar();
    }

    private static void Posicionar()
    {
        string de = origem;
        origem = null;
        if (string.IsNullOrEmpty(de))
        {
            return;
        }

        Player jogadora = Object.FindAnyObjectByType<Player>();
        if (jogadora == null)
        {
            return;
        }
        Vector3 inicial = jogadora.transform.position;

        Vector3? destino = null;
        // Vindo da masmorra: na frente do portal.
        foreach (PassagemMasmorra portal in Object.FindObjectsByType<PassagemMasmorra>(FindObjectsSortMode.None))
        {
            if (!string.IsNullOrEmpty(portal.CenaDestino) && portal.CenaDestino == de)
            {
                destino = portal.transform.position + new Vector3(0f, -1.6f, 0f);
            }
        }
        // Vindo de outra cena: logo depois da saída que volta para lá,
        // andando 2,5 unidades na direção do ponto inicial da cena.
        if (destino == null)
        {
            foreach (SceneTransition saida in Object.FindObjectsByType<SceneTransition>(FindObjectsSortMode.None))
            {
                if (saida.sceneToLoad != de)
                {
                    continue;
                }
                Vector3 centro = saida.GetComponent<Collider2D>() != null ? (Vector3)saida.GetComponent<Collider2D>().bounds.center : saida.transform.position;
                Vector3 paraDentro = (inicial - centro);
                paraDentro.z = 0f;
                paraDentro = paraDentro.sqrMagnitude > 0.01f ? paraDentro.normalized : Vector3.down;
                // Anda só no eixo principal, para não sair de lado do caminho.
                paraDentro = Mathf.Abs(paraDentro.x) > Mathf.Abs(paraDentro.y) ? new Vector3(Mathf.Sign(paraDentro.x), 0f, 0f) : new Vector3(0f, Mathf.Sign(paraDentro.y), 0f);
                destino = centro + paraDentro * 2.5f;
                break;
            }
        }
        if (destino == null)
        {
            return;
        }

        Vector3 pos = new Vector3(destino.Value.x, destino.Value.y, inicial.z);
        jogadora.transform.position = pos;
        var corpo = jogadora.GetComponent<Rigidbody2D>();
        if (corpo != null) corpo.position = pos;

        // Câmera já começa nela (sem deslizar pelo mapa).
        Camera cam = Camera.main;
        if (cam != null)
        {
            cam.transform.position = new Vector3(pos.x, pos.y, cam.transform.position.z);
        }
    }
}
