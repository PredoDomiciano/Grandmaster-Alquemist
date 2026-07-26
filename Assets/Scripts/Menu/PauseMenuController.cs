using UnityEngine;
using UnityEngine.InputSystem;

public class PauseMenuController : MonoBehaviour
{
    [Header("Painel de Pause/Opções")]
    [SerializeField] private GameObject painelOpcoes; // Arraste o PainelOpcoes aqui

    private bool isPauseOpen = false;

    void Update()
    {
        // Detecta o pressionamento da tecla ESC no novo Input System
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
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
        }
        else
        {
            Time.timeScale = 1f; // Retoma o jogo
        }
    }
}