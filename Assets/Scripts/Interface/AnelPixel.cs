using UnityEngine;
using UnityEngine.UI;

// Anel (ou um pedaço dele) desenhado em pixels da arte, na mesma grade das peças dos minijogos.
// Como o raio muda o tempo todo (ondas de Qi, respiração), não dá para ser um desenho pronto:
// esticar a imagem deixaria os pixels de tamanhos diferentes.
// Medidas em pixels da arte; ângulos em graus no sentido do relógio, a partir do topo.
[RequireComponent(typeof(CanvasRenderer))]
public class AnelPixel : MaskableGraphic
{
    private float raio = 10f, grossura = 2f, inicio, graus = 360f;

    // Anel com o meio em (x, y), contado do canto de baixo à esquerda do pai (como ArteMinijogo.Solta).
    public static AnelPixel Criar(string nome, Transform pai, float x, float y, Color cor)
    {
        var anel = new GameObject(nome, typeof(RectTransform)).AddComponent<AnelPixel>();
        anel.transform.SetParent(pai, false);
        RectTransform rt = anel.rectTransform;
        rt.anchorMin = rt.anchorMax = Vector2.zero;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(8f, 8f) * ArteMinijogo.E;
        rt.anchoredPosition = new Vector2(x, y) * ArteMinijogo.E;
        anel.raycastTarget = false;
        anel.color = cor;
        return anel;
    }

    public void Definir(float novoRaio, float novaGrossura, float novoInicio = 0f, float novosGraus = 360f)
    {
        novoRaio = Mathf.Round(novoRaio * 2f) / 2f;
        if (novoRaio == raio && novaGrossura == grossura && novoInicio == inicio && novosGraus == graus) return;
        raio = novoRaio;
        grossura = novaGrossura;
        inicio = novoInicio;
        graus = novosGraus;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        float fora = raio + grossura * 0.5f, dentro = Mathf.Max(0f, raio - grossura * 0.5f);
        if (fora <= 0f || grossura <= 0f || graus <= 0f) return;
        int alcance = Mathf.CeilToInt(fora);

        for (int y = -alcance; y < alcance; y++)
        {
            float cy = y + 0.5f, resto = fora * fora - cy * cy;
            if (resto <= 0f) continue;
            int xFora = Mathf.RoundToInt(Mathf.Sqrt(resto));
            int xDentro = Mathf.Abs(cy) < dentro ? Mathf.RoundToInt(Mathf.Sqrt(dentro * dentro - cy * cy)) : 0;
            if (graus >= 360f)
            {
                Faixa(vh, -xFora, -xDentro, y);
                Faixa(vh, xDentro, xFora, y);
            }
            else
            {
                Pedaco(vh, -xFora, -xDentro, y);
                Pedaco(vh, xDentro, xFora, y);
            }
        }
    }

    // Só os pixels da linha que caem dentro do pedaço pedido do anel.
    private void Pedaco(VertexHelper vh, int x0, int x1, int y)
    {
        int comeco = int.MinValue;
        for (int x = x0; x <= x1; x++)
        {
            bool vale = x < x1 && Mathf.Repeat(Mathf.Atan2(x + 0.5f, y + 0.5f) * Mathf.Rad2Deg - inicio, 360f) <= graus;
            if (vale && comeco == int.MinValue) comeco = x;
            else if (!vale && comeco != int.MinValue)
            {
                Faixa(vh, comeco, x, y);
                comeco = int.MinValue;
            }
        }
    }

    private void Faixa(VertexHelper vh, int x0, int x1, int y)
    {
        if (x1 <= x0) return;
        const float e = ArteMinijogo.E;
        int i = vh.currentVertCount;
        vh.AddVert(new Vector3(x0 * e, y * e), color, Vector2.zero);
        vh.AddVert(new Vector3(x0 * e, (y + 1) * e), color, Vector2.up);
        vh.AddVert(new Vector3(x1 * e, (y + 1) * e), color, Vector2.one);
        vh.AddVert(new Vector3(x1 * e, y * e), color, Vector2.right);
        vh.AddTriangle(i, i + 1, i + 2);
        vh.AddTriangle(i, i + 2, i + 3);
    }
}
