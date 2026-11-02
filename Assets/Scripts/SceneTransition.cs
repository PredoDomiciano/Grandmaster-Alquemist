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

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (jaAtivada || !collision.CompareTag("Player"))
        {
            return;
        }

        jaAtivada = true;
        Debug.Log("Saindo da cena, carregando: " + sceneToLoad);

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