using UnityEngine;

// Sprites do cultivo desenhados em código (aura, faísca de Qi e barra do HUD),
// em branco para serem tingidos com a cor do reino.
public static class ArteCultivo
{
    private const int PPU = 16;

    private static Sprite aura;
    private static Sprite anel;
    private static Sprite faisca;
    private static Sprite branco;

    // Brilho redondo e macio, mais forte no centro (fica atrás do corpo).
    public static Sprite Aura => aura != null ? aura : (aura = CriarAura());

    // Anel achatado no chão, em volta dos pés.
    public static Sprite Anel => anel != null ? anel : (anel = CriarAnel());

    // Partícula de Qi em pixel art: losango de 5x5 com miolo claro.
    public static Sprite Faisca => faisca != null ? faisca : (faisca = CriarFaisca());

    // Quadrado branco 4x4 para barras do HUD.
    public static Sprite Branco => branco != null ? branco : (branco = CriarBranco());

    private static Sprite circulo;
    private static Sprite ponto;

    // Anel redondo de 60 px (o meridiano do minigame), com 5 px de espessura.
    public static Sprite Circulo => circulo != null ? circulo : (circulo = CriarCirculo());

    // Bolinha de Qi de 9 px com brilho no meio.
    public static Sprite Ponto => ponto != null ? ponto : (ponto = CriarPonto());

    // Raio do meio do anel, em fração do lado do sprite (para posicionar a
    // bolinha em cima do anel).
    public const float RaioMeioCirculo = 26.5f / 60f;

    private static Sprite CriarCirculo()
    {
        const int lado = 60;
        Texture2D tex = NovaTextura(lado, lado);
        for (int y = 0; y < lado; y++)
        {
            for (int x = 0; x < lado; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(lado / 2f, lado / 2f));
                tex.SetPixel(x, y, d <= 29f && d >= 24f ? Color.white : Color.clear);
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, lado, lado), new Vector2(0.5f, 0.5f), PPU);
    }

    private static Sprite CriarPonto()
    {
        const int lado = 9;
        Texture2D tex = NovaTextura(lado, lado);
        for (int y = 0; y < lado; y++)
        {
            for (int x = 0; x < lado; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(lado / 2f, lado / 2f));
                Color c = d <= 2f ? Color.white : d <= 4.5f ? new Color(0.85f, 0.85f, 0.85f, 1f) : Color.clear;
                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, lado, lado), new Vector2(0.5f, 0.5f), PPU);
    }

    private static Texture2D NovaTextura(int largura, int altura)
    {
        var tex = new Texture2D(largura, altura, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
        };
        return tex;
    }

    private static Sprite CriarAura()
    {
        const int lado = 48;
        Texture2D tex = NovaTextura(lado, lado);
        float raio = lado / 2f;
        for (int y = 0; y < lado; y++)
        {
            for (int x = 0; x < lado; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(raio, raio)) / raio;
                // Degraus de transparência, para manter o visual pixelado.
                float a = d >= 1f ? 0f : Mathf.Floor((1f - d) * 5f) / 5f;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * 0.55f));
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, lado, lado), new Vector2(0.5f, 0.5f), PPU);
    }

    private static Sprite CriarAnel()
    {
        const int largura = 40, altura = 16;
        Texture2D tex = NovaTextura(largura, altura);
        for (int y = 0; y < altura; y++)
        {
            for (int x = 0; x < largura; x++)
            {
                float dx = (x + 0.5f - largura / 2f) / (largura / 2f);
                float dy = (y + 0.5f - altura / 2f) / (altura / 2f);
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = 0f;
                if (d < 1f && d > 0.78f) a = 0.9f;          // contorno do anel
                else if (d <= 0.78f) a = 0.18f;             // miolo translúcido
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, largura, altura), new Vector2(0.5f, 0.5f), PPU);
    }

    private static Sprite CriarFaisca()
    {
        string[] grade =
        {
            "..o..",
            ".oxo.",
            "oxXxo",
            ".oxo.",
            "..o..",
        };
        Texture2D tex = NovaTextura(5, 5);
        for (int y = 0; y < 5; y++)
        {
            for (int x = 0; x < 5; x++)
            {
                char c = grade[4 - y][x];
                float a = c == 'X' ? 1f : c == 'x' ? 0.85f : c == 'o' ? 0.4f : 0f;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 5, 5), new Vector2(0.5f, 0.5f), PPU);
    }

    private static Sprite CriarBranco()
    {
        Texture2D tex = NovaTextura(4, 4);
        for (int y = 0; y < 4; y++)
            for (int x = 0; x < 4; x++)
                tex.SetPixel(x, y, Color.white);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), PPU);
    }
}
