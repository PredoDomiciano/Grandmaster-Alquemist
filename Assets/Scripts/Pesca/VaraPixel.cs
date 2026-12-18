using System.Collections.Generic;
using UnityEngine;

// Vara de pesca e linha desenhadas pixel a pixel (16 pixels por unidade, como o resto
// da arte), numa textura que acompanha a mão da jogadora. Antes eram LineRenderers:
// uma faixa lisa e borrada que não combinava com a pixel art (pedido do Diogo, 18/12).
// A cada quadro a Pescaria chama Comecar → Linha → Vara → Aplicar.
// Vara: cabo de laca vermelha com sombra, anel dourado, bambu com nós e ponta clara,
// contorno marrom-escuro (a cor escura da própria vara). Linha: 1 pixel creme.
public class VaraPixel : MonoBehaviour
{
    private const int PPU = 16;
    private const int Tamanho = 256;   // 16 x 16 unidades em volta da mão

    private static readonly Color32 Vazio = new Color32(0, 0, 0, 0);
    private static readonly Color32 Contorno = new Color32(52, 30, 18, 255);
    private static readonly Color32 Laca = new Color32(184, 44, 36, 255);
    private static readonly Color32 LacaSombra = new Color32(118, 26, 24, 255);
    private static readonly Color32 LacaBrilho = new Color32(232, 96, 72, 255);
    private static readonly Color32 Anel = new Color32(236, 192, 84, 255);
    private static readonly Color32 Bambu = new Color32(204, 172, 92, 255);
    private static readonly Color32 BambuNo = new Color32(140, 104, 48, 255);
    private static readonly Color32 Ponta = new Color32(232, 214, 150, 255);
    private static readonly Color32 CorLinha = new Color32(238, 232, 214, 210);

    private Texture2D tex;
    private Color32[] px, limpo;
    private bool[] ehVara;
    private SpriteRenderer sr;
    private Vector2Int origem;   // pixel do mundo no canto de baixo/esquerdo da textura

    public static VaraPixel Criar(int ordem)
    {
        var go = new GameObject("Vara de Pesca");
        var v = go.AddComponent<VaraPixel>();
        v.tex = new Texture2D(Tamanho, Tamanho, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        v.px = new Color32[Tamanho * Tamanho];
        v.limpo = new Color32[Tamanho * Tamanho];
        v.ehVara = new bool[Tamanho * Tamanho];
        v.sr = go.AddComponent<SpriteRenderer>();
        v.sr.sprite = Sprite.Create(v.tex, new Rect(0, 0, Tamanho, Tamanho), Vector2.zero, PPU);
        v.sr.sortingOrder = ordem;
        return v;
    }

    private void OnDestroy()
    {
        if (sr != null && sr.sprite != null) Destroy(sr.sprite);
        if (tex != null) Destroy(tex);
    }

    // Limpa e centraliza a textura neste ponto do mundo (preso à grade de pixels).
    public void Comecar(Vector3 centro)
    {
        System.Array.Copy(limpo, px, px.Length);
        System.Array.Clear(ehVara, 0, ehVara.Length);
        origem = new Vector2Int(Mathf.FloorToInt(centro.x * PPU) - Tamanho / 2, Mathf.FloorToInt(centro.y * PPU) - Tamanho / 2);
        transform.position = new Vector3((float)origem.x / PPU, (float)origem.y / PPU, 0f);
    }

    // Linha da ponta da vara até a boia (curva de a até b passando perto de m).
    public void Linha(Vector3 a, Vector3 m, Vector3 b)
    {
        foreach (Vector2Int p in Tracar(a, m, b)) Pintar(p, CorLinha, false);
    }

    // Vara da mão (a) até a ponta (b), envergando por m.
    public void Vara(Vector3 a, Vector3 m, Vector3 b)
    {
        List<Vector2Int> pts = Tracar(a, m, b);
        int n = pts.Count;
        if (n == 0) return;
        int fimCabo = Mathf.Max(2, Mathf.RoundToInt(n * 0.3f));
        for (int i = 0; i < n; i++)
        {
            Color32 c;
            if (i < fimCabo) c = i == 0 ? LacaSombra : Laca;
            else if (i == fimCabo) c = Anel;
            else if (i >= n - 2) c = Ponta;
            else c = (i - fimCabo) % 5 == 0 ? BambuNo : Bambu;
            Pintar(pts[i], c, true);
            // O cabo é mais grosso: um pixel de sombra embaixo e um brilho em cima.
            if (i < fimCabo)
            {
                Pintar(pts[i] + Vector2Int.down, LacaSombra, true, false);
                if (i > 0 && i < fimCabo - 1) Pintar(pts[i] + Vector2Int.up, LacaBrilho, true, false);
            }
        }
        // Contorno: em volta de cada pixel da vara, na cor escura dela.
        for (int y = 1; y < Tamanho - 1; y++)
            for (int x = 1; x < Tamanho - 1; x++)
            {
                int k = y * Tamanho + x;
                if (ehVara[k]) continue;
                if (ehVara[k - 1] || ehVara[k + 1] || ehVara[k - Tamanho] || ehVara[k + Tamanho]) px[k] = Contorno;
            }
    }

    public void Aplicar()
    {
        tex.SetPixels32(px);
        tex.Apply(false);
    }

    private void Pintar(Vector2Int p, Color32 c, bool vara, bool porCima = true)
    {
        int x = p.x - origem.x, y = p.y - origem.y;
        if (x < 1 || y < 1 || x >= Tamanho - 1 || y >= Tamanho - 1) return;
        int k = y * Tamanho + x;
        if (!porCima && ehVara[k]) return;
        px[k] = c;
        if (vara) ehVara[k] = true;
    }

    // Pixels de uma curva (quadrática a → m → b), um por passo, sem "degraus" duplos:
    // quando três pixels seguidos fazem um L, o do canto sai (linha de pixel art limpa).
    private static List<Vector2Int> Tracar(Vector3 a, Vector3 m, Vector3 b)
    {
        var lista = new List<Vector2Int>();
        float comprimento = (Vector3.Distance(a, m) + Vector3.Distance(m, b)) * PPU;
        int passos = Mathf.Max(2, Mathf.CeilToInt(comprimento * 3f));
        for (int i = 0; i <= passos; i++)
        {
            float u = i / (float)passos;
            Vector3 p = Vector3.Lerp(Vector3.Lerp(a, m, u), Vector3.Lerp(m, b, u), u);
            var q = new Vector2Int(Mathf.FloorToInt(p.x * PPU), Mathf.FloorToInt(p.y * PPU));
            if (lista.Count == 0 || lista[lista.Count - 1] != q) lista.Add(q);
        }
        for (int i = 1; i < lista.Count - 1; i++)
        {
            Vector2Int d = lista[i + 1] - lista[i - 1];
            if (Mathf.Abs(d.x) == 1 && Mathf.Abs(d.y) == 1) { lista.RemoveAt(i); i--; }
        }
        return lista;
    }
}
