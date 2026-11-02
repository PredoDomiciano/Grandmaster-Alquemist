using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Botão da janela de confirmação. Passar o mouse por cima seleciona o botão,
// então o destaque (cor, tamanho e setas) fica sempre em um só deles.
public class BotaoDialogo : MonoBehaviour, IPointerEnterHandler, ISelectHandler, IDeselectHandler
{
    private static readonly Color CorNormal = new Color(0.16f, 0.18f, 0.21f, 1f);
    private static readonly Color CorDestaque = new Color(0.22f, 0.58f, 0.43f, 1f);
    private static readonly Color TextoNormal = new Color(0.7f, 0.72f, 0.75f, 1f);

    private Image fundo;
    private TextMeshProUGUI rotulo;
    private string textoBase = "";
    private bool destacado;

    public string Rotulo
    {
        set
        {
            textoBase = value;
            Atualizar();
        }
    }

    public void Configurar(Image imagem, TextMeshProUGUI texto)
    {
        fundo = imagem;
        rotulo = texto;
        Atualizar();
    }

    public void OnPointerEnter(PointerEventData dados)
    {
        if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != gameObject)
        {
            EventSystem.current.SetSelectedGameObject(gameObject);
        }
    }

    public void OnSelect(BaseEventData dados)
    {
        destacado = true;
        Atualizar();
    }

    public void OnDeselect(BaseEventData dados)
    {
        destacado = false;
        Atualizar();
    }

    private void OnDisable()
    {
        destacado = false;
        Atualizar();
    }

    private void Atualizar()
    {
        if (fundo == null || rotulo == null)
        {
            return;
        }

        fundo.color = destacado ? CorDestaque : CorNormal;
        rotulo.color = destacado ? Color.white : TextoNormal;
        rotulo.text = destacado ? $"> {textoBase} <" : textoBase;
        transform.localScale = destacado ? new Vector3(1.08f, 1.08f, 1f) : Vector3.one;
    }
}
