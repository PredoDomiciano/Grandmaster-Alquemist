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
    [SerializeField] private string nomeCenaMenuPrincipal = "MainMenu"; // Nome exato da cena do Menu Principal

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
    [SerializeField] private GameObject botaoVoltarOpcoes; 
    [SerializeField] private Vector3 ajusteMancha = new Vector3(0f, 0f, 0f);

    [Header("Elementos de Seleção (Seta das Opções)")]
    [SerializeField] private RectTransform setaSelect;
    [Tooltip("Folga entre a borda direita do texto selecionado e a seta.")]
    [SerializeField] private Vector3 ajusteSeta = new Vector3(10f, 0f, 0f);

    [Header("Cores dos Textos")]
    [SerializeField] private Color corTextoNormal = Color.black;
    [SerializeField] private Color corTextoSelecionado = Color.white;
    [SerializeField] private Color corTextoSetaSelecionado = new Color(0.6f, 0.2f, 0.2f); 

    private GameObject ultimoBotaoSelecionado;
    private GameObject ultimoSliderSelecionado;
    private Vector2 ultimaPosicaoMouse;
    private Canvas canvasRaiz;

    // Botões que usam a MANCHA
    private List<string> botoesComMancha = new List<string> 
    { 
        "Jogar", "Opcoes", "Creditos", "Sair", 
        "Audio", "Video", "Controles", "Linguagem", "Voltar", "TelaInicial" 
    };

    // Sliders que usam a SETA e o NEGRITO
    private List<string> itensComSeta = new List<string>
    {
        "Geral", "Musica", "Ambiente"
    };

    private void Awake()
    {
        canvasRaiz = GetComponentInParent<Canvas>();

        if (canvasRaiz != null)
        {
            canvasRaiz = canvasRaiz.rootCanvas;
        }

        // Faz as abas de Opções funcionarem (volumes, vídeo, controles, idioma); ver OpcoesMenu.
        // (Na HUD o campo painelOpcoes fica vazio; aí vale a área onde ficam as abas.)
        GameObject areaOpcoes = painelOpcoes != null ? painelOpcoes : abaAudio != null ? abaAudio.transform.parent.gameObject : null;
        OpcoesMenu.Ligar(gameObject, areaOpcoes);
    }

    private void Start()
    {
        // Se houver mais de uma cena aberta OU se não houver PainelPrincipal (estamos no gameplay)
        if (SceneManager.sceneCount > 1 || painelPrincipal == null)
        {
            
            if (painelPrincipal != null) painelPrincipal.SetActive(false);
            if (painelOpcoes != null) painelOpcoes.SetActive(true);
            if (painelCreditos != null) painelCreditos.SetActive(false);

            if (imagemBackground != null && arteMenuOpcoes != null)
            {
                imagemBackground.sprite = arteMenuOpcoes;
            }

            SelecionouAudio(); 
        }
        else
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
    }

    private void Update()
    {
        if (EventSystem.current == null) return;

        Vector2 posicaoMouseAtual = Mouse.current.position.ReadValue();
        
        if (posicaoMouseAtual != ultimaPosicaoMouse)
        {
            var pointerData = new PointerEventData(EventSystem.current) { position = posicaoMouseAtual };
            var resultados = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointerData, resultados);

            foreach (var res in resultados)
            {
                GameObject objetoEncontrado = null;
                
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

        // 1. LÓGICA DA MANCHA
        if (objetoSelecionado != null && botoesComMancha.Contains(objetoSelecionado.name))
        {
            if (manchaSelect != null && !manchaSelect.gameObject.activeSelf) manchaSelect.gameObject.SetActive(true);
            if (manchaSelect != null) manchaSelect.position = objetoSelecionado.transform.position + ajusteMancha * EscalaAtualDoCanvas();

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

        // 2. LÓGICA DA SETA E NEGRITO
        if (objetoSelecionado != null && itensComSeta.Contains(objetoSelecionado.name))
        {
            if (setaSelect != null && !setaSelect.gameObject.activeSelf) setaSelect.gameObject.SetActive(true);
            if (setaSelect != null) setaSelect.position = CalcularPosicaoDaSeta(objetoSelecionado);

            if (ultimoSliderSelecionado != objetoSelecionado)
            {
                if (ultimoSliderSelecionado != null) DestacarTexto(ultimoSliderSelecionado, false);
                DestacarTexto(objetoSelecionado, true);
                ultimoSliderSelecionado = objetoSelecionado;
            }
        }
        else
        {
            if (setaSelect != null && setaSelect.gameObject.activeSelf) setaSelect.gameObject.SetActive(false);
            if (ultimoSliderSelecionado != null)
            {
                DestacarTexto(ultimoSliderSelecionado, false);
                ultimoSliderSelecionado = null;
            }
        }
    }

    // Os ajustes (ajusteMancha/ajusteSeta) foram calibrados na resolução de referência do Canvas.
    // Multiplicar pelo scaleFactor mantém o deslocamento correto em qualquer tamanho de tela.
    private float EscalaAtualDoCanvas()
    {
        return canvasRaiz != null ? canvasRaiz.scaleFactor : 1f;
    }

    // A seta é posicionada a partir da borda direita real do texto (não um número fixo),
    // porque cada item ("Geral", "Musica", "Ambiente") tem uma largura de texto diferente.
    private Vector3 CalcularPosicaoDaSeta(GameObject objetoSelecionado)
    {
        TextMeshProUGUI texto = objetoSelecionado.GetComponentInChildren<TextMeshProUGUI>();

        if (texto == null)
        {
            return objetoSelecionado.transform.position + ajusteSeta * EscalaAtualDoCanvas();
        }

        RectTransform textoRect = texto.rectTransform;
        Vector3 bordaDireitaLocal = new Vector3(textoRect.rect.xMin + texto.preferredWidth, 0f, 0f);
        Vector3 bordaDireitaMundo = textoRect.TransformPoint(bordaDireitaLocal);

        return bordaDireitaMundo + ajusteSeta * EscalaAtualDoCanvas();
    }

    private void MudarCorDoTexto(GameObject objeto, Color cor)
    {
        TextMeshProUGUI texto = objeto.GetComponentInChildren<TextMeshProUGUI>();
        if (texto != null) texto.color = cor;
    }

    private void DestacarTexto(GameObject objeto, bool destacar)
    {
        TextMeshProUGUI texto = objeto.GetComponentInChildren<TextMeshProUGUI>();
        if (texto != null)
        {
            if (destacar)
            {
                texto.fontStyle = FontStyles.Bold;
                texto.color = corTextoSetaSelecionado;
            }
            else
            {
                texto.fontStyle = FontStyles.Normal;
                texto.color = corTextoNormal;
            }
        }
    }

    // --- FUNÇÕES DE NAVEGAÇÃO ---

    // Ação do Botão "Voltar" (Fecha o pause e volta para o jogo)
    public void FecharOpcoes()
    {
        PauseMenuController pauseController = FindAnyObjectByType<PauseMenuController>();
        if (pauseController != null)
        {
            pauseController.FecharPause();
        }
        else
        {
            // Se estiver no Menu Principal
            if (painelOpcoes != null) painelOpcoes.SetActive(false);
            if (painelPrincipal != null) painelPrincipal.SetActive(true);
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
    }

    // Ação do Botão "TelaInicial" (Volta para o Menu Principal)
    public void VoltarParaTelaInicial()
    {
        Time.timeScale = 1f; // Descongela o tempo ao mudar de cena
        SalvarAoSair.Salvar("voltou para a tela inicial");   // antes da troca, com a cena do jogo ainda aberta
        TransicaoTela.TrocarCena(nomeCenaMenuPrincipal);
    }

    public void SelecionouJogar()
    {
        TransicaoTela.TrocarCena(nomeCenaJogo);
    }

    public void SelecionouOpcoes()
    {
        if (painelPrincipal != null) painelPrincipal.SetActive(false);
        if (painelOpcoes != null) painelOpcoes.SetActive(true);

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

    public void SelecionouCreditos()
    {
        if (painelPrincipal != null) painelPrincipal.SetActive(false);
        if (painelCreditos != null) painelCreditos.SetActive(true);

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
        if (painelCreditos != null) painelCreditos.SetActive(false);
        if (painelPrincipal != null) painelPrincipal.SetActive(true);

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
        Debug.Log("Fechando a aplicação...");

#if UNITY_EDITOR
        // Application.Quit() não faz nada dentro do Editor,
        // então aqui paramos o Play mode para dar pra testar.
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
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

    // As barras chamam estes métodos (ligados no prefab); o valor fica guardado nas ConfiguracoesJogo.
    public void AlterarVolumeGeral(float valor) => ConfiguracoesJogo.VolumeGeral = valor;

    public void AlterarVolumeMusica(float valor) => ConfiguracoesJogo.VolumeMusica = valor;

    public void AlterarVolumeAmbiente(float valor) => ConfiguracoesJogo.VolumeAmbiente = valor;
}