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
    private static string alvo;

    public static void AnotarOrigem(string cena) => origem = cena;

    // Teleporte do menu de atalhos: aparece na frente (abaixo) do objeto com
    // esse nome na cena nova. Aceita alternativas separadas por "|".
    public static void AnotarAlvo(string nomes) => alvo = nomes;

    // Teleporte para um ponto fixo da cena nova (mestres das escolas, que nascem
    // junto com a cena e podem ainda não existir quando isto roda).
    private static Vector2? posicaoFixa;
    public static void AnotarPosicao(Vector2 pivoJogadora) => posicaoFixa = pivoJogadora;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Iniciar()
    {
        SceneManager.sceneLoaded += (cena, modo) => Posicionar();
    }

    // Procura, nas 4 direções a partir da saída e a algumas distâncias, um
    // ponto onde os pés da jogadora não encostem em nada sólido (parede,
    // barreira, árvore) e fora do próprio gatilho da saída. Entre os livres,
    // prefere o mais perto do ponto inicial da cena. Sem nenhum livre, não
    // mexe (fica no ponto inicial, que sempre é seguro).
    private static Vector3? PontoLivreAoLado(Vector3 centro, Collider2D gatilho, Vector3 inicial)
    {
        Physics2D.SyncTransforms();   // a cena acabou de carregar: garante as colisões no lugar
        Vector3? melhor = null;
        float menor = float.MaxValue;
        Vector3[] direcoes = { Vector3.down, Vector3.up, Vector3.left, Vector3.right };
        foreach (float distancia in new[] { 2f, 2.5f, 3.2f, 4f })
        {
            foreach (Vector3 dir in direcoes)
            {
                Vector3 ponto = centro + dir * distancia;
                if (gatilho != null && gatilho.OverlapPoint(ponto)) continue;
                if (TemSolido(ponto)) continue;
                float d = (ponto - inicial).sqrMagnitude;
                if (d < menor) { menor = d; melhor = ponto; }
            }
            if (melhor != null) return melhor;   // a menor distância que funcionar
        }
        return null;
    }

    // Os pés da jogadora ficam ~1 unidade abaixo do pivô: testa uma área ali.
    private static bool TemSolido(Vector3 pivo)
    {
        Vector2 pes = new Vector2(pivo.x, pivo.y - 0.6f);
        foreach (Collider2D c in Physics2D.OverlapBoxAll(pes, new Vector2(0.9f, 0.9f), 0f))
        {
            if (!c.isTrigger && c.GetComponentInParent<Player>() == null) return true;
        }
        return false;
    }

    private static void Posicionar()
    {
        string de = origem;
        string nomesAlvo = alvo;
        Vector2? fixa = posicaoFixa;
        origem = null;
        alvo = null;
        posicaoFixa = null;
        if (string.IsNullOrEmpty(de) && string.IsNullOrEmpty(nomesAlvo) && fixa == null)
        {
            return;
        }

        Player jogadora = Object.FindAnyObjectByType<Player>();
        if (jogadora == null)
        {
            return;
        }
        Vector3 inicial = jogadora.transform.position;

        Vector3? destino = fixa.HasValue ? (Vector3?)new Vector3(fixa.Value.x, fixa.Value.y, 0f) : null;
        // Teleporte: na frente do objeto pedido (prefere o lado de baixo, onde fica a porta).
        if (!string.IsNullOrEmpty(nomesAlvo))
        {
            foreach (string nome in nomesAlvo.Split('|'))
            {
                GameObject objeto = GameObject.Find(nome);
                if (objeto == null) continue;
                Vector3 baseObjeto = objeto.transform.position;
                destino = PontoLivreAoLado(baseObjeto + Vector3.down * 0.5f, null, baseObjeto + Vector3.down * 4f);
                break;
            }
        }
        // Vindo da masmorra: na frente do portal.
        foreach (PassagemMasmorra portal in Object.FindObjectsByType<PassagemMasmorra>())
        {
            if (!string.IsNullOrEmpty(portal.CenaDestino) && portal.CenaDestino == de)
            {
                destino = portal.transform.position + new Vector3(0f, -1.6f, 0f);
            }
        }
        // Vindo de outra cena: logo depois da saída que volta para lá,
        // andando 2,5 unidades na direção do ponto inicial da cena.
        if (destino == null && !string.IsNullOrEmpty(de))
        {
            foreach (SceneTransition saida in Object.FindObjectsByType<SceneTransition>())
            {
                if (saida.sceneToLoad != de)
                {
                    continue;
                }
                Collider2D gatilho = saida.GetComponent<Collider2D>();
                Vector3 centro = gatilho != null ? gatilho.bounds.center : saida.transform.position;
                destino = PontoLivreAoLado(centro, gatilho, inicial);
                break;
            }
        }
        if (destino == null)
        {
            return;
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
