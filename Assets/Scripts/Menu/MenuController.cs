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

    [Header("Abas de Opções (Conteúdo da Direita)")]
    [SerializeField] private GameObject abaAudio;
    [SerializeField] private GameObject abaVideo;
    [SerializeField] private GameObject abaControles;
    [SerializeField] private GameObject abaLinguagems; 

    [Header("Configurações de Áudio (Barras)")]
    [SerializeField] private Slider sliderSomGeral;
    [SerializeField] private Slider sliderMusica;
    [SerializeField] private Slider sliderAmbiente;

    [Header("Imagens de Fundo")]
    [SerializeField] private Image imagemBackground; 
    [SerializeField] private Sprite arteMenuPrincipal; 
    [SerializeField] private Sprite arteMenuOpcoes;    
    [SerializeField] private Sprite arteMenuCreditos; 

    [Header("Elementos de Seleção (Mancha)")]
    [SerializeField] private RectTransform manchaSelect; 
    [SerializeField] private GameObject botaoJogar;
    [SerializeField] private GameObject botaoAudio; 
    [SerializeField] private GameObject botaoVoltarCreditos; 
    [SerializeField] private Vector3 ajusteMancha = new Vector3(0f, 0f, 0f);

    [Header("Elementos de Seleção (Seta das Opções)")]
    [SerializeField] private RectTransform setaSelect; // NOVO: A sua Seta
    [SerializeField] private Vector3 ajusteSeta = new Vector3(-100f, 0f, 0f); // Ajuste para a seta ficar à esquerda do texto

    [Header("Cores dos Textos")]
    [SerializeField] private Color corTextoNormal = Color.black;
    [SerializeField] private Color corTextoSelecionado = Color.white;
    [SerializeField] private Color corTextoSetaSelecionado = new Color(0.6f, 0.2f, 0.2f); // Cor avermelhada da sua print

    private GameObject ultimoBotaoSelecionado;
    private GameObject ultimoSliderSelecionado; // NOVO: Controla qual slider estava selecionado
    private Vector2 ultimaPosicaoMouse; 

    // Botões que usam a MANCHA
    private List<string> botoesComMancha = new List<string> 
    { 
        "Jogar", "Opcoes", "Creditos", "Sair", 
        "Audio", "Video", "Controles", "Linguagem", "Voltar" 
    };

    // Sliders que usam a SETA e o NEGRITO
    private List<string> itensComSeta = new List<string>
    {
        "Geral", "Musica", "Ambiente"
    };

    private void Start()
    {
        if (painelPrincipal != null) painelPrincipal.SetActive(true);
        if (painelOpcoes != null) painelOpcoes.SetActive(false);
        if (painelCreditos != null) painelCreditos.SetActive(false);
        DesligarTodasAsAbas();
        
        if (imagemBackground != null && arteMenuPrincipal != null)
        {
            imagemBackground.sprite = arteMenuPrincipal;
        }

        if (EventSystem.current != null && botaoJogar != null)
        {
            EventSystem.current.SetSelectedGameObject(botaoJogar);
        }
    }

    private void Update()
    {
        if (EventSystem.current == null) return;

        Vector2 posicaoMouseAtual = Mouse.current.position.ReadValue();
        
        // Lógica para detectar se o mouse se moveu sobre algo
        if (posicaoMouseAtual != ultimaPosicaoMouse)
        {
            var pointerData = new PointerEventData(EventSystem.current) { position = posicaoMouseAtual };
            var resultados = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointerData, resultados);

            foreach (var res in resultados)
            {
                GameObject objetoEncontrado = null;
                
                // Verifica se é botão ou slider
                if (res.gameObject.GetComponent<Selectable>() != null)
                {
                    objetoEncontrado = res.gameObject;
                }
                else if (res.gameObject.transform.parent != null && res.gameObject.transform.parent.GetComponent<Selectable>() != null)
                {
                    objetoEncontrado = res.gameObject.transform.parent.gameObject;
                }

                if (objetoEncontrado != null && (botoesComMancha.Contains(objetoEncontrado.name) || itensComSeta.Contains(objetoEncontrado.name)))
                {
                    EventSystem.current.SetSelectedGameObject(objetoEncontrado);
                    break; 
                }
            }
            ultimaPosicaoMouse = posicaoMouseAtual;
        }

        GameObject objetoSelecionado = EventSystem.current.currentSelectedGameObject;

        // 1. LÓGICA DA MANCHA (Menu Principal e Lateral)
        if (objetoSelecionado != null && botoesComMancha.Contains(objetoSelecionado.name))
        {
            if (manchaSelect != null && !manchaSelect.gameObject.activeSelf) manchaSelect.gameObject.SetActive(true);
            if (manchaSelect != null) manchaSelect.position = objetoSelecionado.transform.position + ajusteMancha;

            if (ultimoBotaoSelecionado != objetoSelecionado)
            {
                if (ultimoBotaoSelecionado != null) MudarCorDoTexto(ultimoBotaoSelecionado, corTextoNormal);
                MudarCorDoTexto(objetoSelecionado, corTextoSelecionado);
                ultimoBotaoSelecionado = objetoSelecionado;
            }
        }
        else
        {
            if (manchaSelect != null && manchaSelect.gameObject.activeSelf) manchaSelect.gameObject.SetActive(false);
            if (ultimoBotaoSelecionado != null)
            {
                MudarCorDoTexto(ultimoBotaoSelecionado, corTextoNormal);
                ultimoBotaoSelecionado = null;
            }
        }

        // 2. LÓGICA DA SETA E NEGRITO (Barras de Opções)
        if (objetoSelecionado != null && itensComSeta.Contains(objetoSelecionado.name))
        {
            if (setaSelect != null && !setaSelect.gameObject.activeSelf) setaSelect.gameObject.SetActive(true);
            if (setaSelect != null) setaSelect.position = objetoSelecionado.transform.position + ajusteSeta;

            if (ultimoSliderSelecionado != objetoSelecionado)
            {
                if (ultimoSliderSelecionado != null) DestacarTexto(ultimoSliderSelecionado, false);
                DestacarTexto(objetoSelecionado, true); // Liga o negrito e a cor avermelhada
                ultimoSliderSelecionado = objetoSelecionado;
            }
        }
        else
        {
            if (setaSelect != null && setaSelect.gameObject.activeSelf) setaSelect.gameObject.SetActive(false);
            if (ultimoSliderSelecionado != null)
            {
                DestacarTexto(ultimoSliderSelecionado, false); // Desliga o negrito
                ultimoSliderSelecionado = null;
            }
        }
    }

    private void MudarCorDoTexto(GameObject objeto, Color cor)
    {
        TextMeshProUGUI texto = objeto.GetComponentInChildren<TextMeshProUGUI>();
        if (texto != null) texto.color = cor;
    }

    // NOVO: Função para deixar o texto do Slider em negrito
    private void DestacarTexto(GameObject objeto, bool destacar)
    {
        TextMeshProUGUI texto = objeto.GetComponentInChildren<TextMeshProUGUI>();
        if (texto != null)
        {
            if (destacar)
            {
                texto.fontStyle = FontStyles.Bold;
                texto.color = corTextoSetaSelecionado; // Usa a cor avermelhada que você mostrou na print
            }
            else
            {
                texto.fontStyle = FontStyles.Normal;
                texto.color = corTextoNormal; // Volta para a cor padrão
            }
        }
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

        if (imagemBackground != null && arteMenuOpcoes != null)
        {
            imagemBackground.sprite = arteMenuOpcoes;
        }

        DesligarTodasAsAbas();

        if (EventSystem.current != null && botaoAudio != null)
        {
            EventSystem.current.SetSelectedGameObject(botaoAudio);
        }
    }

    public void FecharOpcoes()
    {
        painelOpcoes.SetActive(false);
        painelPrincipal.SetActive(true);
        DesligarTodasAsAbas();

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

        if (imagemBackground != null && arteMenuCreditos != null)
        {
            imagemBackground.sprite = arteMenuCreditos;
        }

        if (EventSystem.current != null && botaoVoltarCreditos != null)
        {
            EventSystem.current.SetSelectedGameObject(botaoVoltarCreditos);
        }
    }

    public void FecharCreditos()
    {
        painelCreditos.SetActive(false);
        painelPrincipal.SetActive(true);

        if (imagemBackground != null && arteMenuPrincipal != null)
        {
            imagemBackground.sprite = arteMenuPrincipal;
        }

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

    // --- FUNÇÕES DO MENU DE OPÇÕES (ABAS) ---

    private void DesligarTodasAsAbas()
    {
        if (abaAudio != null) abaAudio.SetActive(false);
        if (abaVideo != null) abaVideo.SetActive(false);
        if (abaControles != null) abaControles.SetActive(false);
        if (abaLinguagems != null) abaLinguagems.SetActive(false);
    }

    public void SelecionouAudio()
    {
        DesligarTodasAsAbas();
        if (abaAudio != null) abaAudio.SetActive(true);
    }

    public void SelecionouVideo()
    {
        DesligarTodasAsAbas();
        if (abaVideo != null) abaVideo.SetActive(true);
    }

    public void SelecionouControles()
    {
        DesligarTodasAsAbas();
        if (abaControles != null) abaControles.SetActive(true);
    }

    public void SelecionouLinguagem()
    {
        DesligarTodasAsAbas();
        if (abaLinguagems != null) abaLinguagems.SetActive(true);
    }

    // --- FUNÇÕES DAS BARRAS DE ÁUDIO ---

    public void AlterarVolumeGeral(float valor)
    {
        Debug.Log("Volume Geral alterado para: " + valor);
    }

    public void AlterarVolumeMusica(float valor)
    {
        Debug.Log("Volume da Música alterado para: " + valor);
    }

    public void AlterarVolumeAmbiente(float valor)
    {
        Debug.Log("Volume do Ambiente alterado para: " + valor);
    }
}