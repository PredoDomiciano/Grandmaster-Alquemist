using TMPro;
using UnityEngine;

// Nome escrito numa placa do mundo ("LOJA", "ESCOLA"...). O texto é criado ao
// iniciar porque a fonte do jogo (TemaUI.Fonte) só fica disponível em jogo.
public class PlacaTexto : MonoBehaviour
{
    public string texto = "";
    public float tamanho = 2.4f;

    private void Start()
    {
        var t = gameObject.AddComponent<TextMeshPro>();
        t.font = TemaUI.Fonte;
        t.text = texto;
        t.fontSize = tamanho;
        t.fontStyle = FontStyles.Bold;
        t.alignment = TextAlignmentOptions.Center;
        t.color = TemaUI.Ouro;
        t.outlineWidth = 0.25f;
        t.outlineColor = new Color32(40, 14, 10, 255);
        t.rectTransform.sizeDelta = new Vector2(8f, 1.2f);
        t.sortingOrder = 30;
    }
}
