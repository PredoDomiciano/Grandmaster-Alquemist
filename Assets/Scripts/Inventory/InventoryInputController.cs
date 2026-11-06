using UnityEngine;
using UnityEngine.InputSystem; // Necessário para usar o novo Input System

public class InventoryInputController : MonoBehaviour
{
    [Header("Painel do Inventário/Mochila")]
    [SerializeField] private GameObject inventoryUI; // Arraste o painel da UI aqui

    private bool isInventoryOpen = false;

    // A dica com o nome do item só aparece com a mochila aberta.
    public static bool Aberta { get; private set; }

    // O HudCultivo põe o quadro do reino em cima deste painel.
    public GameObject Painel => inventoryUI;

    private void OnDestroy() => Aberta = false;

    void Update()
    {
        // Verifica se o teclado atual existe e se a tecla 'I' foi pressionada
        if (Keyboard.current != null && Keyboard.current.iKey.wasPressedThisFrame)
        {
            isInventoryOpen = !isInventoryOpen;
            Aberta = isInventoryOpen;

            // Ativa ou desativa o painel na tela
            if (inventoryUI != null)
            {
                inventoryUI.SetActive(isInventoryOpen);
            }

            // Pausa ou despausa o jogo
            if (isInventoryOpen)
            {
                Time.timeScale = 0f; // Congela o tempo do jogo
            }
            else
            {
                Time.timeScale = 1f; // Retorna o tempo normal
            }
        }
    }
}