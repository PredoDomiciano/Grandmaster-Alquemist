using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems; // Necessário para gerenciar a seleção da UI

public class MenuController : MonoBehaviour
{
    [Header("Configuração de Cena")]
    [SerializeField] private string nomeCenaJogo = "NomeDaSenaDoSeuJogo"; // Mude para o nome da cena do seu personagem andando

    [Header("Elementos da Hierarquia")]
    [SerializeField] private RectTransform manchaSelect; // Arraste o objeto "ManchaSelect" aqui
    [SerializeField] private GameObject botaoJogar;      // Arraste o botão "Jogar" aqui

    private void Start()
    {
        // Força o botão "Jogar" a começar selecionado para quem joga no teclado ou controle
        if (EventSystem.current != null && botaoJogar != null)
        {
            EventSystem.current.SetSelectedGameObject(botaoJogar);
        }
    }

    private void Update()
    {
        if (EventSystem.current == null || manchaSelect == null) return;

        // Pega o objeto que está atualmente destacado (pelo teclado, controle ou mouse)
        GameObject objetoSelecionado = EventSystem.current.currentSelectedGameObject;

        // Se o mouse estiver apenas flutuando sobre um botão (sem clicar), o EventSystem usa o "hovered"
        if (objetoSelecionado == null && EventSystem.current.IsPointerOverGameObject())
        {
            var pointerData = new PointerEventData(EventSystem.current) { position = Input.mousePosition };
            var resultados = new System.Collections.Generic.List<RaycastResult>();
            EventSystem.current.RaycastAll(pointerData, resultados);

            foreach (var res in resultados)
            {
                // Verifica se o objeto que o mouse está em cima é um dos nossos botões
                if (res.gameObject.GetComponent<UnityEngine.UI.Button>() != null || res.gameObject.transform.parent?.GetComponent<UnityEngine.UI.Button>() != null)
                {
                    objetoSelecionado = res.gameObject.GetComponent<UnityEngine.UI.Button>() != null ? res.gameObject : res.gameObject.transform.parent.gameObject;
                    break;
                }
            }
        }

        // Se encontrou um botão selecionado ou com mouse em cima, move a mancha
        if (objetoSelecionado != null && (objetoSelecionado.name == "Jogar" || objetoSelecionado.name == "Opcoes" || objetoSelecionado.name == "Creditos" || objetoSelecionado.name == "Sair"))
        {
            if (!manchaSelect.gameObject.activeSelf) 
            {
                manchaSelect.gameObject.SetActive(true);
            }
            
            // Cola a mancha na posição exata do botão atual
            manchaSelect.position = objetoSelecionado.transform.position;
        }
        else
        {
            // Se o mouse saiu dos botões e nada está selecionado, esconde a mancha
            if (manchaSelect.gameObject.activeSelf)
            {
                manchaSelect.gameObject.SetActive(false);
            }
        }
    }

    // --- FUNÇÕES DOS BOTÕES (Vincule no OnClick de cada um) ---

    public void SelecionouJogar()
    {
        SceneManager.LoadScene(nomeCenaJogo);
    }

    public void SelecionouOpcoes()
    {
        Debug.Log("Abriu o painel de Opções.");
    }

    public void SelecionouCreditos()
    {
        Debug.Log("Abriu o painel de Créditos.");
    }

    public void SelecionouSair()
    {
        Debug.Log("Fechando o jogo...");
        Application.Quit(); // Fecha o jogo quando estiver compilado (.exe)
    }
}
