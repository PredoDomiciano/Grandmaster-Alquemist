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

    private static InventoryInputController instancia;

    private void Awake() => instancia = this;

    private void OnDestroy() => Aberta = false;

    // Usado pelo Esc (PauseMenuController): fecha a mochila se estiver aberta.
    public static bool FecharSeAberta()
    {
        if (!Aberta || instancia == null) return false;
        instancia.Definir(false);
        return true;
    }

    void Update()
    {
        // Verifica se o teclado atual existe e se a tecla 'I' foi pressionada
        if (Keyboard.current != null && Keyboard.current.iKey.wasPressedThisFrame &&
            !JanelaCaldeirao.Aberta && !JanelaRompimento.Aberta && !JanelaEscola.Aberta && !MinigameAlquimia.Aberto && !MinigameRompimento.Aberto && !MinigameCultivo.Aberto && !PauseMenuController.Aberto && !MenuAtalhos.Aberto && !Tutorial.Aberto)
        {
            Definir(!isInventoryOpen);
        }
    }

    // Abre ou fecha a mochila (tecla I ou baú).
    public void Definir(bool aberta)
    {
        isInventoryOpen = aberta;
        Aberta = aberta;
        if (!aberta) BauUI.AoFecharMochila();

        // Ativa ou desativa o painel na tela
        if (inventoryUI != null)
        {
            inventoryUI.SetActive(aberta);
        }

        // Pausa ou despausa o jogo
        Time.timeScale = aberta ? 0f : 1f;
    }
}