using UnityEngine;

// Bloco de obsidiana que lacra a salinha escondida dos andares 41-60 (e às
// vezes 61-100), ver GerenciadorMasmorra.EsculpirSalaObsidiana.
//  - Só a picareta espiritual (nível 3 ou mais) racha: 6 golpes, em 3
//    estágios de rachadura, e estoura em lascas.
//  - Picareta mais fraca: faísca, "0" e o aviso.
// O desenho (16x24, vista 3/4) é feito em memória, sem asset.
public class ObsidianaSelada : Stone
{
    public const int NivelMinimo = 3;
    public const int Golpes = 6;

    private SpriteRenderer desenho;

    private void Awake()
    {
        durability = Golpes;
        dropItemPrefab = null;
        desenho = GetComponent<SpriteRenderer>();
        if (desenho != null) desenho.sprite = Sprites()[0];
    }

    public override void TakeHit(int damage)
    {
        int nivel = FerramentaNaMao.NivelDaJogadora(TipoFerramenta.Picareta);
        Vector3 cima = transform.position + new Vector3(0f, 1.7f, 0f);
        if (nivel < NivelMinimo)
        {
            EfeitoImpacto.Lascas(transform.position + new Vector3(0f, 0.8f, 0f), CoresFaisca, 5, EfeitoImpacto.LadoDaJogadora(transform.position), null);
            NumeroDano.MostrarTexto(cima, "0", TemaUI.CremeApagado, 0.8f);
            NumeroDano.DicaJogadora("Obsidiana selada: precisa de uma picareta espiritual", TemaUI.VermelhoAviso);
            return;
        }

        base.TakeHit(1);   // sempre 6 golpes
        if (durability > 0 && desenho != null)
        {
            int estagio = Mathf.Clamp((Golpes - durability) * 3 / Golpes, 0, 2);
            desenho.sprite = Sprites()[estagio];
        }
    }

    protected override void BreakStone()
    {
        EfeitoImpacto.Lascas(transform.position + new Vector3(0f, 0.8f, 0f), CoresObsidiana, 24, 0f, null);
        AvisoTela.Mostrar("O selo cedeu", "Uma câmara antiga se abre atrás da obsidiana.", TemaUI.Ouro, 2.4f);
        base.BreakStone();
    }

    // ------------------------------------------------------------------
    // Desenho
    // ------------------------------------------------------------------

    private static readonly Color[] CoresObsidiana =
    {
        new Color32(26, 16, 34, 255), new Color32(52, 34, 70, 255), new Color32(98, 70, 130, 255),
    };
    private static readonly Color[] CoresFaisca =
    {
        new Color32(255, 230, 150, 255), new Color32(255, 180, 80, 255), new Color32(255, 255, 220, 255),
    };

    private static Sprite[] sprites;

    // 3 estágios: inteiro, rachado, quase partindo.
    public static Sprite[] Sprites()
    {
        if (sprites != null) return sprites;
        sprites = new Sprite[3];
        for (int i = 0; i < 3; i++) sprites[i] = Desenhar(i);
        return sprites;
    }

    private static Sprite Desenhar(int estagio)
    {
        const int L = 16, A = 24, Topo = 7;
        var contorno = new Color32(14, 8, 20, 255);
        var face = new Color32(30, 20, 42, 255);
        var faceClara = new Color32(48, 32, 66, 255);
        var topo = new Color32(70, 52, 96, 255);
        var topoClaro = new Color32(104, 82, 140, 255);
        var brilho = new Color32(186, 160, 230, 255);
        var selo = new Color32(214, 170, 72, 255);
        var rachadura = new Color32(200, 120, 255, 255);

        var px = new Color32[L * A];
        void P(int x, int y, Color32 c) { if (x >= 0 && y >= 0 && x < L && y < A) px[y * L + x] = c; }

        // Corpo: face da frente embaixo (y 1..A-Topo-1) e topo em cima.
        for (int x = 1; x < L - 1; x++)
        {
            for (int y = 1; y < A - 1; y++)
            {
                bool ehTopo = y >= A - Topo;
                Color32 c = ehTopo ? (x < 6 || y > A - 4 ? topoClaro : topo) : (x < 4 ? faceClara : face);
                P(x, y, c);
            }
        }
        // Sombra de contato e contorno na cor escura da própria pedra.
        for (int x = 0; x < L; x++) { P(x, 0, contorno); P(x, A - 1, contorno); }
        for (int y = 0; y < A; y++) { P(0, y, contorno); P(L - 1, y, contorno); }
        for (int x = 1; x < L - 1; x++) P(x, A - Topo - 1, contorno);   // quina entre topo e face

        // Reflexos de vidro vulcânico (luz de cima à esquerda).
        for (int k = 0; k < 4; k++) P(3 + k, A - 3 - k / 2, brilho);
        P(2, A - Topo - 3, brilho); P(2, A - Topo - 4, brilho); P(3, A - Topo - 5, faceClara);

        // Talismã dourado do selo no meio da face.
        for (int y = 5; y <= 11; y++) { P(7, y, selo); P(8, y, selo); }
        P(6, 11, selo); P(9, 11, selo); P(7, 8, contorno);

        // Rachaduras roxas brilhando conforme apanha.
        if (estagio >= 1)
        {
            int[,] r1 = { { 4, 14 }, { 5, 13 }, { 5, 12 }, { 6, 11 }, { 6, 10 }, { 5, 9 }, { 4, 8 } };
            for (int i = 0; i < r1.GetLength(0); i++) P(r1[i, 0], r1[i, 1], rachadura);
        }
        if (estagio >= 2)
        {
            int[,] r2 = { { 11, 15 }, { 10, 14 }, { 10, 13 }, { 11, 12 }, { 12, 11 }, { 12, 10 }, { 11, 9 }, { 10, 8 }, { 10, 7 }, { 11, 6 }, { 9, 4 }, { 10, 5 }, { 6, 18 }, { 7, 17 }, { 8, 16 } };
            for (int i = 0; i < r2.GetLength(0); i++) P(r2[i, 0], r2[i, 1], rachadura);
        }

        var tex = new Texture2D(L, A) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, L, A), new Vector2(0.5f, 0f), 16f);
    }
}
