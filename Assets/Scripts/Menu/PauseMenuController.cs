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
            if (MinigameAlquimia.Aberto) return;
            // Com a mochila aberta, o Esc só fecha a mochila.
            if (InventoryInputController.FecharSeAberta()) return;

            TogglePauseMenu();
        }
    }

    public void TogglePauseMenu()
    {
        isPauseOpen = !isPauseOpen;
        Aberto = isPauseOpen;

        if (painelOpcoes != null)
        {
            painelOpcoes.SetActive(isPauseOpen);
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

    public void FecharPause()
    {
        isPauseOpen = false;
        Aberto = false;

        if (painelOpcoes != null)
        {
            painelOpcoes.SetActive(false);
        }

        Time.timeScale = 1f; // Retoma o jogo

        // Reativa os controles do jogador
        Player player = FindAnyObjectByType<Player>();
        if (player != null) player.AtivarControles();
    }
}