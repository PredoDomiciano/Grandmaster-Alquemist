using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Plaquinha com o nome do item, que segue o mouse enquanto ele está sobre um
// espaço do inventário com a mochila aberta (quem avisa é o UISlot).
public class DicaItem : MonoBehaviour
{
    private const int OrdemCanvas = 500;   // acima da mochila e de tudo mais
    private const float AlturaCaixa = 46f;
    private const float Margem = 18f;      // folga do texto dentro da placa
    private const float DistanciaMouse = 18f;

    private static DicaItem instancia;

    private Canvas canvas;
    private RectTransform caixa;
    private TextMeshProUGUI texto;

    public static void Mostrar(string nome)
    {
        if (instancia == null) Criar();
        instancia.Exibir(nome);
    }

    public static void Esconder()
    {
        if (instancia != null) instancia.caixa.gameObject.SetActive(false);
    }

    private static void Criar()
    {
        Canvas canvas = TemaUI.CriarCanvas("Dica do Item", OrdemCanvas);
        instancia = canvas.gameObject.AddComponent<DicaItem>();
        instancia.canvas = canvas;

        Image placa = TemaUI.CriarImagem("Placa", canvas.transform, TemaUI.PlacaPequena, Color.white, new Vector2(200f, AlturaCaixa), true);
        placa.raycastTarget = false;
        instancia.caixa = (RectTransform)placa.transform;

        instancia.texto = TemaUI.CriarTexto("Nome", placa.transform, 24, TemaUI.Creme, new Vector2(200f, AlturaCaixa), Vector2.zero);
        instancia.texto.fontStyle = FontStyles.Bold;
        instancia.texto.textWrappingMode = TextWrappingModes.NoWrap;
        TemaUI.Esticar((RectTransform)instancia.texto.transform);
        placa.gameObject.SetActive(false);
    }

    private void Exibir(string nome)
    {
        texto.text = nome;
        caixa.sizeDelta = new Vector2(texto.GetPreferredValues(nome).x + Margem * 2f, AlturaCaixa);
        caixa.gameObject.SetActive(true);
        SeguirMouse();
    }

    private void Update()
    {
        if (!caixa.gameObject.activeSelf) return;

        if (!InventoryInputController.Aberta)
        {
            Esconder();
            return;
        }
        SeguirMouse();
    }

    // Abaixo e à direita do cursor; perto da borda, vira para o outro lado.
    private void SeguirMouse()
    {
        if (Mouse.current == null) return;

        Vector2 mouse = Mouse.current.position.ReadValue();
        float escala = canvas.scaleFactor;
        float largura = caixa.sizeDelta.x * escala;
        float folga = DistanciaMouse * escala;
        bool virar = mouse.x + folga + largura > Screen.width;

        caixa.pivot = new Vector2(virar ? 1f : 0f, 1f);
        caixa.position = mouse + new Vector2(virar ? -folga : folga, -folga);
    }
}
