using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Botão das janelas do jogo. Passar o mouse por cima seleciona o botão, então
// o destaque (placa clara com friso dourado, texto branco e um leve aumento)
// fica sempre em um só deles.
public class BotaoDialogo : MonoBehaviour, IPointerEnterHandler, ISelectHandler, IDeselectHandler
{
    private Image fundo;
    private TextMeshProUGUI rotulo;
    private bool destacado;

    public string Rotulo
    {
        set
        {
            if (rotulo != null) rotulo.text = value;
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

        fundo.sprite = destacado ? TemaUI.BotaoDestaque : TemaUI.Botao;
        rotulo.color = destacado ? Color.white : TemaUI.CremeApagado;
        rotulo.outlineWidth = destacado ? 0.2f : 0f;
        rotulo.outlineColor = new Color32(60, 14, 10, 255);
        transform.localScale = destacado ? new Vector3(1.06f, 1.06f, 1f) : Vector3.one;
    }
}
