using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Depois de desmaiar ou ao continuar o jogo salvo, a jogadora acorda dentro de casa,
// ao lado da cama (antes aparecia do lado de fora, no ponto inicial da fazenda).
// Quem chama: PlayerHealth (desmaio) e MenuSalvamento (Continuar). Ao carregar a MainFarm,
// leva a jogadora pelo mesmo caminho da porta da casa (PortaInterior.LevarPara), com a
// câmera presa no interior.
public static class AcordarEmCasa
{
    private static bool pendente;

    public static void Pedir() => pendente = true;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Iniciar()
    {
        SceneManager.sceneLoaded += (cena, modo) =>
        {
            if (!pendente || cena.name != "MainFarm") return;
            pendente = false;
            // espera os Start da cena (câmera, interiores) antes de mexer na jogadora
            new GameObject("~AcordarEmCasa").AddComponent<Executor>();
        };
    }

    private class Executor : MonoBehaviour
    {
        private IEnumerator Start()
        {
            yield return null;
            Levar();
            yield return null;
            CameraFollow.EncaixarTodas();
            Destroy(gameObject);
        }
    }

    private static void Levar()
    {
        Player jogadora = Object.FindAnyObjectByType<Player>();
        CamaInterativa cama = Object.FindAnyObjectByType<CamaInterativa>();
        if (jogadora == null || cama == null) return;

        // A porta que entra na casa: o destino dela fica no interior, perto da cama.
        PortaInterior entrada = null;
        float menor = float.MaxValue;
        foreach (PortaInterior porta in Object.FindObjectsByType<PortaInterior>(FindObjectsSortMode.None))
        {
            if (porta.Destino == null || porta.LimiteCameraDestino == null) continue;
            float d = (porta.Destino.position - cama.transform.position).sqrMagnitude;
            if (d < menor) { menor = d; entrada = porta; }
        }
        if (entrada == null) return;

        PortaInterior.LevarPara(jogadora, PontoAoLadoDaCama(cama, entrada.Destino.position), entrada.LimiteCameraDestino);
    }

    // Um ponto livre ao lado da cama, fora do gatilho dela (senão já pergunta se quer dormir).
    private static Vector3 PontoAoLadoDaCama(CamaInterativa cama, Vector3 reserva)
    {
        Physics2D.SyncTransforms();
        Collider2D gatilho = cama.GetComponent<Collider2D>();
        // O tamanho da cama vem do desenho dela (o gatilho é só o colchão, na parte de cima):
        // os pés da jogadora vão para o chão logo abaixo ou ao lado, nunca por trás da cama.
        Bounds b = new Bounds(cama.transform.position, Vector3.one);
        bool primeiro = true;
        foreach (SpriteRenderer sr in cama.GetComponentsInChildren<SpriteRenderer>())
        {
            if (primeiro) { b = sr.bounds; primeiro = false; } else b.Encapsulate(sr.bounds);
        }
        if (gatilho != null) b.Encapsulate(gatilho.bounds);
        // de pé ao lado da cama (pedido do Diogo: não em cima dela nem na entrada); se o lado
        // estiver ocupado, no chão logo abaixo dela
        Vector2[] pesTentativas =
        {
            new Vector2(b.max.x + 0.8f, b.min.y + 0.3f), new Vector2(b.min.x - 0.8f, b.min.y + 0.3f),
            new Vector2(b.max.x + 0.8f, b.min.y - 0.6f), new Vector2(b.center.x, b.min.y - 0.6f),
            new Vector2(b.min.x - 0.8f, b.min.y - 0.6f), new Vector2(b.center.x, b.min.y - 1.4f),
        };
        foreach (Vector2 pes in pesTentativas)
        {
            if (gatilho != null && gatilho.bounds.Intersects(new Bounds(pes, new Vector3(0.9f, 0.6f, 1f)))) continue;
            if (Livre(pes)) return new Vector3(pes.x, pes.y + 1f, 0f);   // pivô da jogadora 1 unidade acima dos pés
        }
        return reserva;   // o ponto de chegada da porta, que sempre é livre
    }

    private static bool Livre(Vector2 pes)
    {
        foreach (Collider2D c in Physics2D.OverlapBoxAll(pes, new Vector2(0.8f, 0.5f), 0f))
            if (!c.isTrigger && c.GetComponentInParent<Player>() == null) return false;
        return true;
    }
}
