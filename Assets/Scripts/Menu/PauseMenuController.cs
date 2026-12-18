using UnityEngine;
using UnityEngine.InputSystem;

public class PauseMenuController : MonoBehaviour
{
    [Header("Painel de Pause/Opções")]
    [SerializeField] private GameObject painelOpcoes; // Arraste o PainelOpcoes aqui

    public bool IsPauseOpen => isPauseOpen;

    // O menu de pausa está aberto? (a mochila e o F10 não abrem por cima dele)
    public static bool Aberto { get; private set; }

    private void OnDestroy() => Aberto = false;
    private bool isPauseOpen = false;

    void Update()
    {
        // Detecta o pressionamento da tecla ESC no novo Input System
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            // O Esc do tutorial só pula a lição.
            if (Tutorial.Aberto) return;
            // Com o baú ou o caldeirão aberto, o Esc só fecha a janela.
            if (BauUI.Aberto)
            {
                BauUI.Fechar();
                return;
            }
            if (JanelaEscola.Aberta)
            {
                JanelaEscola.Fechar();
                return;
            }
            if (JanelaRompimento.Aberta)
            {
                JanelaRompimento.Fechar();
                return;
            }
            if (JanelaCaldeirao.Aberta)
            {
                JanelaCaldeirao.Fechar();
                return;
            }
            if (MenuAtalhos.Aberto)
            {
                MenuAtalhos.Fechar();
                return;
            }
            if (MinigameAlquimia.Aberto || MinigamePesca.Aberto || MinigameRompimento.Aberto || MinigameCultivo.Aberto) return;
            // Com a mochila aberta, o Esc só fecha a mochila.
            if (InventoryInputController.FecharSeAberta()) return;
            // Dentro das Opções da pausa nova, o Esc volta para os botões da pausa.
            if (isPauseOpen && PausaNova.VoltarPorDentro()) return;

            TogglePauseMenu();
        }
    }

    public void TogglePauseMenu()
    {
        isPauseOpen = !isPauseOpen;
        Aberto = isPauseOpen;

        // Pausa nova (pixel art de Docs/Menu, 17/12) no lugar do painel antigo do prefab, que fica desligado.
        if (PausaNova.Disponivel)
        {
            if (painelOpcoes != null) painelOpcoes.SetActive(false);
            if (isPauseOpen) PausaNova.Abrir(this); else PausaNova.Fechar();
        }
        else if (painelOpcoes != null)
        {
            painelOpcoes.SetActive(isPauseOpen);
            if (isPauseOpen) PorNaFrente();   // depois de ligar: com o objeto desligado o Unity ignora o overrideSorting
        }

        if (isPauseOpen)
        {
            Time.timeScale = 0f; // Congela o jogo
            
            // Desativa os controles de movimento do jogador
            Player player = FindAnyObjectByType<Player>();
            if (player != null) player.DesativarControles();
        }
        else
        {
            FecharPause();
        }
    }

    // A placa do relógio (criada pela HudNova) fica no mesmo Canvas e era desenhada por cima da pausa.
    // Um Canvas próprio com ordem alta põe o painel de pausa na frente de toda a HUD.
    private void PorNaFrente()
    {
        Canvas canvas = painelOpcoes.GetComponent<Canvas>();
        if (canvas == null) canvas = painelOpcoes.AddComponent<Canvas>();
        canvas.overrideSorting = true;
        canvas.sortingOrder = 400;
        if (painelOpcoes.GetComponent<UnityEngine.UI.GraphicRaycaster>() == null) painelOpcoes.AddComponent<UnityEngine.UI.GraphicRaycaster>();
    }

    public void FecharPause()
    {
        isPauseOpen = false;
        Aberto = false;

        if (painelOpcoes != null)
        {
            painelOpcoes.SetActive(false);
        }
        PausaNova.Fechar();

        Time.timeScale = 1f; // Retoma o jogo

        // Reativa os controles do jogador
        Player player = FindAnyObjectByType<Player>();
        if (player != null) player.AtivarControles();
    }
}