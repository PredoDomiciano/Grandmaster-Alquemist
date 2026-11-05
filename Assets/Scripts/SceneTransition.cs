using UnityEngine;

public class SceneTransition : MonoBehaviour
{
    [Header("Configurações da Porta")]
    [Tooltip("O nome exato da cena que você quer carregar")]
    public string sceneToLoad;

    [Header("Transição")]
    [Min(0f)]
    [SerializeField] private float fadeOutDuration = 0.5f;
    [Min(0f)]
    [SerializeField] private float fadeInDuration = 0.5f;

    private bool jaAtivada;

    // A chegada posiciona a jogadora colada na saída que leva de volta, e o
    // gatilho é grande o bastante para ela nascer dentro dele. Nesse caso a
    // porta só vale depois que ela sair uma vez — senão dispararia sozinha.
    private bool podeAtivar = true;

    private void Start()
    {
        Collider2D meuGatilho = GetComponent<Collider2D>();
        Player jogadora = FindAnyObjectByType<Player>();

        if (meuGatilho == null || jogadora == null)
        {
            return;
        }

        // A cena acabou de carregar: garante as posições antes de testar.
        Physics2D.SyncTransforms();

        foreach (Collider2D dela in jogadora.GetComponentsInChildren<Collider2D>())
        {
            if (!dela.isTrigger && meuGatilho.IsTouching(dela))
            {
                podeAtivar = false;
                return;
            }
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            podeAtivar = true;
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (jaAtivada || !podeAtivar || !collision.CompareTag("Player"))
        {
            return;
        }

        // Enquanto a cortina do fade ainda está rodando, a troca é recusada.
        // Sair daqui SEM marcar jaAtivada: marcar mataria a porta para sempre.
        if (SceneFader.Instance != null && SceneFader.Instance.IsTransitioning)
        {
            return;
        }

        jaAtivada = true;
        Debug.Log("Saindo da cena, carregando: " + sceneToLoad);
        // Na cena nova, a jogadora aparece pela saída que volta para esta.
        ChegadaEntreCenas.AnotarOrigem(gameObject.scene.name);
        EstadoMundo.Capturar();   // relógio, vida, solo e plantas seguem para a próxima cena

        if (SceneFader.Instance == null)
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene(sceneToLoad);
            return;
        }

        SceneFader.Instance.TransitionToScene(
            sceneToLoad,
            fadeOutDuration,
            0f,
            fadeInDuration);
    }
}
