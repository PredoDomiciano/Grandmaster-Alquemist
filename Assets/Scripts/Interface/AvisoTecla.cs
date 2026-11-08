using UnityEngine;

// Teclinha "E" que flutua sobre o que dá para usar (moradores e baús). É uma
// tecla desenhada em pixel art, clara e com contorno escuro: a letra solta
// que havia antes sumia em cima da grama e das árvores. Entra com um pulinho
// e fica boiando devagar.
public class AvisoTecla : MonoBehaviour
{
    private const float PixelsPorUnidade = 24f;   // tecla menor que o resto da arte (16): em 16 ficava grande demais
    private const int OrdemDesenho = 100;   // na frente de árvores e telhados
    private const float DuracaoEntrada = 0.16f;
    private const float AlturaBoia = 0.07f;
    private const float VelocidadeBoia = 4f;

    // o contorno, h brilho, c topo da tecla, s lateral, d lateral na sombra,
    // e letra, g ponta dourada. Tecla em 3/4: topo claro e lateral embaixo.
    private static readonly string[] Desenho =
    {
        "..ooooooooooo..",
        ".ohhhhhhhhhhco.",
        "ohcccccccccccco",
        "ohcceeeeeeeccco",
        "ohcceeeeeeeccco",
        "ohcceecccccccco",
        "ohcceeeeeecccco",
        "ohcceeeeeecccco",
        "ohcceecccccccco",
        "ohcceeeeeeeccco",
        "ohcceeeeeeeccco",
        "occccccccccccco",
        "ossssssssssssso",
        "ossssssssssssso",
        ".odddddddddddo.",
        "..ooooooooooo..",
        "......ogo......",
        ".......o.......",
    };

    private static Sprite sprite;

    private Vector3 posicaoBase;
    private float escalaBase;
    private float inicio;

    public static AvisoTecla Criar(Transform pai, float altura)
    {
        var go = new GameObject("Aviso Tecla");
        go.transform.SetParent(pai, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Sprite;
        sr.sortingOrder = OrdemDesenho;

        // Tamanho e altura iguais em qualquer objeto, mesmo com escala própria.
        float escalaPai = Mathf.Max(pai.lossyScale.y, 0.01f);
        AvisoTecla aviso = go.AddComponent<AvisoTecla>();
        aviso.escalaBase = 1f / escalaPai;
        aviso.posicaoBase = new Vector3(0f, altura / escalaPai, 0f);
        go.transform.localPosition = aviso.posicaoBase;
        go.SetActive(false);
        return aviso;
    }

    public void Mostrar(bool visivel)
    {
        if (gameObject.activeSelf != visivel) gameObject.SetActive(visivel);
    }

    private void OnEnable()
    {
        inicio = Time.unscaledTime;
        Animar();
    }

    private void Update() => Animar();

    private void Animar()
    {
        float entrada = Mathf.Clamp01((Time.unscaledTime - inicio) / DuracaoEntrada);
        float pulo = entrada + Mathf.Sin(entrada * Mathf.PI) * 0.25f;
        transform.localScale = Vector3.one * (escalaBase * pulo);

        float boia = Mathf.Sin(Time.unscaledTime * VelocidadeBoia) * AlturaBoia * escalaBase;
        transform.localPosition = posicaoBase + new Vector3(0f, boia, 0f);
    }

    private static Sprite Sprite => sprite != null ? sprite : (sprite = Desenhar());

    private static Sprite Desenhar()
    {
        int largura = Desenho[0].Length, altura = Desenho.Length;
        var textura = new Texture2D(largura, altura, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };

        for (int y = 0; y < altura; y++)
        {
            string linha = Desenho[altura - 1 - y];   // a textura começa de baixo
            for (int x = 0; x < largura; x++) textura.SetPixel(x, y, Cor(linha[x]));
        }
        textura.Apply();

        return Sprite.Create(textura, new Rect(0f, 0f, largura, altura), new Vector2(0.5f, 0f), PixelsPorUnidade);
    }

    private static Color32 Cor(char letra)
    {
        switch (letra)
        {
            case 'o': return new Color32(30, 14, 10, 255);
            case 'h': return new Color32(255, 252, 238, 255);
            case 'c': return new Color32(250, 236, 200, 255);
            case 's': return new Color32(214, 170, 96, 255);
            case 'd': return new Color32(150, 100, 52, 255);
            case 'e': return new Color32(136, 26, 22, 255);
            case 'g': return new Color32(236, 196, 104, 255);
            default: return new Color32(0, 0, 0, 0);
        }
    }
}
