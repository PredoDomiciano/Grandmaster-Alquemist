using UnityEngine;
using UnityEngine.InputSystem;

public class PauseMenuController : MonoBehaviour
{
    [Header("Painel de Pause/Opções")]
    [SerializeField] private GameObject painelOpcoes; // Arraste o PainelOpcoes aqui

    public bool IsPauseOpen => isPauseOpen;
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

            TogglePauseMenu();
        }
    }

    public void TogglePauseMenu()
    {
        isPauseOpen = !isPauseOpen;

        if (painelOpcoes != null)
        {
            painelOpcoes.SetActive(isPauseOpen);
        }

        if (isPauseOpen)
        {
            Time.timeScale = 0f; // Congela o jogo
            
            // Desativa os controles de movimento do jogador
            Player player = FindFirstObjectByType<Player>();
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

        if (painelOpcoes != null)
        {
            painelOpcoes.SetActive(false);
        }

        Time.timeScale = 1f; // Retoma o jogo

        // Reativa os controles do jogador
        Player player = FindFirstObjectByType<Player>();
        if (player != null) player.AtivarControles();
    }
}