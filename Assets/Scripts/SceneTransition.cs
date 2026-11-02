using UnityEngine;
using UnityEngine.SceneManagement; // Biblioteca necessária para carregar cenas!

public class SceneTransition : MonoBehaviour
{
    [Header("Configurações da Porta")]
    [Tooltip("O nome exato da cena que você quer carregar")]
    public string sceneToLoad;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        // Verifica se quem pisou na porta foi a Player (e não um gato ou um item jogado)
        if (collision.CompareTag("Player"))
        {
            Debug.Log("Saindo da cena, carregando: " + sceneToLoad);
            TransicaoTela.TrocarCena(sceneToLoad);
        }
    }
}