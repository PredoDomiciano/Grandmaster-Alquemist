using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using TMPro;
using System.Collections.Generic;

public class MenuController : MonoBehaviour
{
    [Header("Configuração de Cena")]
    [SerializeField] private string nomeCenaJogo = "NomeDaSenaDoSeuJogo";

    [Header("Telas do Menu")]
    [SerializeField] private GameObject painelPrincipal;
    [SerializeField] private GameObject painelOpcoes;    
    [SerializeField] private GameObject painelCreditos;

    [Header("Imagens de Fundo")]
    [SerializeField] private Image imagemBackground; 
    [SerializeField] private Sprite arteMenuPrincipal; 
    [SerializeField] private Sprite arteMenuOpcoes;    
    [SerializeField] private Sprite arteMenuCreditos; // NOVO: Arte para a tela de créditos

    [Header("Elementos da Hierarquia")]
    [SerializeField] private RectTransform manchaSelect; 
    [SerializeField] private GameObject botaoJogar;
    [SerializeField] private GameObject botaoVoltarOpcoes; 
    [SerializeField] private GameObject botaoVoltarCreditos; 

    [Header("Ajuste Visual")]
    [SerializeField] private Vector3 ajusteMancha = new Vector3(0f, 0f, 0f);

    [Header("Cores dos Textos")]
    [SerializeField] private Color corTextoNormal = Color.black;
    [SerializeField] private Color corTextoSelecionado = Color.white;

    private GameObject ultimoBotaoSelecionado;
    private Vector2 ultimaPosicaoMouse; 

    private List<string> botoesComMancha = new List<string> 
    { 
        "Jogar", "Opcoes", "Creditos", "Sair", 
        "Audio", "Video", "Controles", "Linguagem", "Voltar" 
    };

    private void Start()
    {
        // Garante que apenas o menu principal comece ativado
        if (painelPrincipal != null) painelPrincipal.SetActive(true);
        if (painelOpcoes != null) painelOpcoes.SetActive(false);
        if (painelCreditos != null) painelCreditos.SetActive(false);
        
        // Garante que o jogo comece com a arte correta
        if (imagemBackground != null && arteMenuPrincipal != null)
        {
            imagemBackground.sprite = arteMenuPrincipal;
        }

        // Seleciona o botão Jogar automaticamente
        if (EventSystem.current != null && botaoJogar != null)
        {
            EventSystem.current.SetSelectedGameObject(botaoJogar);
        }
    }

    private void Update()
    {
        if (EventSystem.current == null || manchaSelect == null) return;

        Vector2 posicaoMouseAtual = Mouse.current.position.ReadValue();
        
        if (posicaoMouseAtual != ultimaPosicaoMouse)
        {
            var pointerData = new PointerEventData(EventSystem.current) { position = posicaoMouseAtual };
            var resultados = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointerData, resultados);

            foreach (var res in resultados)
            {
                GameObject botaoEncontrado = null;
                
                if (res.gameObject.GetComponent<Button>() != null)
                {
                    botaoEncontrado = res.gameObject;
                }
                else if (res.gameObject.transform.parent != null && res.gameObject.transform.parent.GetComponent<Button>() != null)
                {
                    botaoEncontrado = res.gameObject.transform.parent.gameObject;
                }

                if (botaoEncontrado != null && botoesComMancha.Contains(botaoEncontrado.name))
                {
                    EventSystem.current.SetSelectedGameObject(botaoEncontrado);
                    break; 
                }
            }
            
            ultimaPosicaoMouse = posicaoMouseAtual;
        }

        GameObject objetoSelecionado = EventSystem.current.currentSelectedGameObject;

        if (objetoSelecionado != null && botoesComMancha.Contains(objetoSelecionado.name))
        {
            if (!manchaSelect.gameObject.activeSelf) manchaSelect.gameObject.SetActive(true);
            
            manchaSelect.position = objetoSelecionado.transform.position + ajusteMancha;

            if (ultimoBotaoSelecionado != objetoSelecionado)
            {
                if (ultimoBotaoSelecionado != null) MudarCorDoTexto(ultimoBotaoSelecionado, corTextoNormal);
                MudarCorDoTexto(objetoSelecionado, corTextoSelecionado);
                ultimoBotaoSelecionado = objetoSelecionado;
            }
        }
        else
        {
            if (manchaSelect.gameObject.activeSelf) manchaSelect.gameObject.SetActive(false);

            if (ultimoBotaoSelecionado != null)
            {
                MudarCorDoTexto(ultimoBotaoSelecionado, corTextoNormal);
                ultimoBotaoSelecionado = null;
            }
        }
    }

    private void MudarCorDoTexto(GameObject botao, Color cor)
    {
        TextMeshProUGUI texto = botao.GetComponentInChildren<TextMeshProUGUI>();
        if (texto != null) texto.color = cor;
    }

    // --- FUNÇÕES DO MENU PRINCIPAL ---

    public void SelecionouJogar()
    {
        SceneManager.LoadScene(nomeCenaJogo);
    }

    public void SelecionouOpcoes()
    {
        painelPrincipal.SetActive(false);
        painelOpcoes.SetActive(true);

        // Troca a arte de fundo para a versão das opções
        if (imagemBackground != null && arteMenuOpcoes != null)
        {
            imagemBackground.sprite = arteMenuOpcoes;
        }

        if (EventSystem.current != null && botaoVoltarOpcoes != null)
        {
            EventSystem.current.SetSelectedGameObject(botaoVoltarOpcoes);
        }
    }

    public void FecharOpcoes()
    {
        painelOpcoes.SetActive(false);
        painelPrincipal.SetActive(true);

        // Devolve a arte de fundo do menu principal
        if (imagemBackground != null && arteMenuPrincipal != null)
        {
            imagemBackground.sprite = arteMenuPrincipal;
        }

        if (EventSystem.current != null && botaoJogar != null)
        {
            EventSystem.current.SetSelectedGameObject(botaoJogar);
        }
    }

    public void SelecionouCreditos()
    {
        painelPrincipal.SetActive(false);
        painelCreditos.SetActive(true);

        // NOVO: Troca a arte de fundo para a versão dos créditos
        if (imagemBackground != null && arteMenuCreditos != null)
        {
            imagemBackground.sprite = arteMenuCreditos;
        }

        // Move a seleção para o botão voltar dos créditos
        if (EventSystem.current != null && botaoVoltarCreditos != null)
        {
            EventSystem.current.SetSelectedGameObject(botaoVoltarCreditos);
        }
    }

    public void FecharCreditos()
    {
        painelCreditos.SetActive(false);
        painelPrincipal.SetActive(true);

        // NOVO: Devolve a arte de fundo para o menu principal
        if (imagemBackground != null && arteMenuPrincipal != null)
        {
            imagemBackground.sprite = arteMenuPrincipal;
        }

        // Devolve a seleção para o botão jogar no menu principal
        if (EventSystem.current != null && botaoJogar != null)
        {
            EventSystem.current.SetSelectedGameObject(botaoJogar);
        }
    }

    public void SelecionouSair()
    {
        Debug.Log("Fechando o jogo...");
        Application.Quit();
    }

    // --- FUNÇÕES DO MENU DE OPÇÕES ---

    public void SelecionouAudio()
    {
        Debug.Log("Abrindo configurações de Áudio...");
    }

    public void SelecionouVideo()
    {
        Debug.Log("Abrindo configurações de Vídeo...");
    }

    public void SelecionouControles()
    {
        Debug.Log("Abrindo configurações de Controles...");
    }

    public void SelecionouLinguagem()
    {
        Debug.Log("Abrindo configurações de Linguagem...");
    }
}