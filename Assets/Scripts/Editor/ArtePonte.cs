#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

// Desenha (em pixel art 16x16, mesma escala do jogo) as peças de uma ponte
// de madeira, já que o pacote de arte não tem ponte: tábuas, corrimão de
// cima, corrimão da frente e sombra na água. Gera PNG + Tile em
// Assets/Tiles/Art/Ponte e devolve os Tiles prontos para pintar.
public static class ArtePonte
{
    private const string Pasta = "Assets/Tiles/Art/Ponte";
    private const int T = 16;

    // Paleta de madeira puxada para os tons quentes do resto do jogo.
    private static readonly Color32 Contorno = new Color32(58, 36, 22, 255);
    private static readonly Color32 Escura = new Color32(98, 62, 36, 255);
    private static readonly Color32 Media = new Color32(138, 90, 52, 255);
    private static readonly Color32 Clara = new Color32(176, 122, 74, 255);
    private static readonly Color32 Brilho = new Color32(204, 156, 104, 255);
    private static readonly Color32 Prego = new Color32(70, 66, 64, 255);
    private static readonly Color32 Vazio = new Color32(0, 0, 0, 0);

    // Laca vermelha e ouro para o corrimão chinês; pedra para a base dos pilares.
    private static readonly Color32[] Laca =
    {
        new Color32(70, 14, 14, 255), new Color32(112, 24, 22, 255), new Color32(156, 38, 32, 255),
        new Color32(196, 64, 50, 255), new Color32(230, 110, 84, 255),
    };
    private static readonly Color32 Ouro = new Color32(224, 180, 82, 255);
    private static readonly Color32 OuroEscuro = new Color32(160, 118, 46, 255);
    private static readonly Color32[] PedraP =
    {
        new Color32(70, 72, 80, 255), new Color32(110, 112, 118, 255), new Color32(150, 152, 156, 255), new Color32(186, 188, 190, 255),
    };

    public struct Pecas
    {
        public TileBase TabuaA;
        public TileBase TabuaB;
        public TileBase GradeFundo;  // corrimão do lado de cima (atrás da jogadora)
        public TileBase GradeFrente; // viga + corrimão do lado de baixo (na frente)
        public TileBase Sombra;
        public TileBase Pilar;       // pilar das pontas (no lugar das pedras)
    }

    public static Pecas Criar()
    {
        Directory.CreateDirectory(Pasta);
        return new Pecas
        {
            TabuaA = Salvar("Ponte_Tabuas_A", DesenharTabuas(0)),
            TabuaB = Salvar("Ponte_Tabuas_B", DesenharTabuas(1)),
            GradeFundo = Salvar("Ponte_Corrimao_Fundo", DesenharCorrimaoFundo()),
            GradeFrente = Salvar("Ponte_Corrimao_Frente", DesenharFrente(), 24),
            Sombra = Salvar("Ponte_Sombra", DesenharSombra()),
            Pilar = Salvar("Ponte_Pilar", DesenharPilar(), 24),
        };
    }

    // Tábuas atravessadas (a estrada corre de leste a oeste): 4 tábuas de 4 px
    // por peça, fresta escura entre elas, emendas desencontradas, nós e pregos.
    private static Color32[] DesenharTabuas(int variacao)
    {
        var px = new Color32[T * T];
        int[] emenda = variacao == 0 ? new[] { 5, 11, 2, 8 } : new[] { 9, 3, 13, 6 };

        for (int tabua = 0; tabua < 4; tabua++)
        {
            int x0 = tabua * 4;
            for (int y = 0; y < T; y++)
            {
                for (int dx = 0; dx < 4; dx++)
                {
                    Color32 c = dx == 0 ? Brilho : dx == 1 ? Clara : dx == 2 ? Media : Contorno;   // fresta
                    if (dx == 1 && (y + tabua * 3) % 7 == 0) c = Media;                         // veio
                    if (dx == 2 && (y + tabua * 5 + variacao) % 9 == 0) c = Escura;             // nó
                    if (y == emenda[tabua] && dx < 3) c = Escura;                               // emenda
                    px[y * T + x0 + dx] = c;
                }
            }
            px[((emenda[tabua] + 2) % T) * T + x0 + 1] = Prego;
            px[((emenda[tabua] + T - 2) % T) * T + x0 + 1] = Prego;
        }
        return px;
    }

    // Corrimão do fundo (atrás do tabuleiro): poste com capitel dourado,
    // travessa de baixo e de cima (topo iluminado) e ripas no meio. Um tom
    // mais escuro que o da frente, porque fica mais longe.
    private static Color32[] DesenharCorrimaoFundo()
    {
        var px = Vazios(T, T);
        Corrimao(px, T, 0, -1, true);
        return px;
    }

    // Peça da frente (16x24, sobe 8 px por cima do tabuleiro): sombra na água,
    // viga vermelha que mostra a grossura da ponte e o corrimão da frente.
    private static Color32[] DesenharFrente()
    {
        int a = 24;
        var px = Vazios(T, a);
        for (int y = 0; y < 10; y++)                                      // sombra na água
            for (int x = 0; x < T; x++)
                px[y * T + x] = new Color32(10, 20, 40, (byte)Mathf.Lerp(30f, 120f, y / 9f));
        for (int x = 0; x < T; x++)                                       // viga (lateral do tabuleiro)
        {
            px[10 * T + x] = Laca[0];
            for (int y = 11; y < 15; y++) px[y * T + x] = Laca[2];
            px[13 * T + x] = Laca[1];
            px[15 * T + x] = Laca[4];                                     // aresta de cima pegando luz
            if (x % 8 == 4) px[12 * T + x] = Ouro;                        // cravos dourados
        }
        Corrimao(px, a, 16, 0, false);
        return px;
    }

    // Corrimão começando na linha y0: poste à esquerda, travessas e ripas.
    private static void Corrimao(Color32[] px, int altura, int y0, int desloc, bool fundo)
    {
        Color32 Tom(int i) => Laca[Mathf.Clamp(i + desloc, 0, 4)];
        int topo = y0 + (fundo ? 11 : 7);
        for (int x = 0; x < T; x++)
        {
            px[(y0 + 0) * T + x] = Tom(1);                                // travessa de baixo
            px[(y0 + 1) * T + x] = Tom(3);
            px[(topo - 2) * T + x] = Tom(1);                              // travessa de cima
            px[(topo - 1) * T + x] = Tom(2);
            px[topo * T + x] = Tom(4);                                    // topo iluminado
        }
        for (int y = y0 + 2; y < topo - 2; y++)                           // ripas
        {
            foreach (int x in new[] { 7, 11 }) { px[y * T + x] = Tom(2); px[y * T + x + 1] = Tom(1); }
            if (y == (y0 + topo) / 2) for (int x = 4; x < T; x++) px[y * T + x] = Tom(2);
        }
        int alturaPoste = Mathf.Min(altura - 1, topo + 2);
        for (int y = y0; y <= alturaPoste; y++)                           // poste cilíndrico
        {
            px[y * T + 0] = Tom(4); px[y * T + 1] = Tom(2); px[y * T + 2] = Tom(1);
        }
        px[alturaPoste * T + 0] = Ouro; px[alturaPoste * T + 1] = Ouro; px[alturaPoste * T + 2] = OuroEscuro;
        if (alturaPoste - 1 > y0) { px[(alturaPoste - 1) * T + 0] = OuroEscuro; px[(alturaPoste - 1) * T + 1] = Ouro; }
    }

    // Pilar das pontas (16x24): base de pedra em 3/4, coluna vermelha grossa
    // e capitel dourado em forma de botão de lótus.
    private static Color32[] DesenharPilar()
    {
        int a = 24;
        var px = Vazios(T, a);
        for (int x = 3; x < 13; x++)                                      // base de pedra
        {
            for (int y = 0; y < 4; y++) px[y * T + x] = x < 5 ? PedraP[3] : x > 10 ? PedraP[1] : PedraP[2];
            px[4 * T + x] = PedraP[3];
            px[0 * T + x] = PedraP[0];
        }
        for (int y = 5; y < 19; y++)                                      // coluna
        {
            for (int x = 5; x < 11; x++)
            {
                int tom = x == 5 ? 4 : x < 8 ? 3 : x < 10 ? 2 : 1;
                px[y * T + x] = Laca[tom];
            }
            if (y == 15) for (int x = 5; x < 11; x++) px[y * T + x] = Ouro;   // aro dourado
        }
        for (int y = 19; y < 23; y++)                                     // botão de lótus
        {
            int meia = y < 21 ? 3 : y == 21 ? 2 : 1;
            for (int x = 8 - meia; x < 8 + meia; x++) px[y * T + x] = x < 8 ? Ouro : OuroEscuro;
        }
        px[23 * T + 7] = new Color32(255, 230, 150, 255);
        Contornar(px, T, a);
        return px;
    }

    // Sombra suave da ponte sobre a água (continua a da peça da frente).
    private static Color32[] DesenharSombra()
    {
        var px = new Color32[T * T];
        for (int y = 0; y < T; y++)
        {
            byte alfa = (byte)Mathf.Lerp(0f, 40f, y / (float)(T - 1));
            for (int x = 0; x < T; x++) px[y * T + x] = new Color32(10, 20, 40, alfa);
        }
        return px;
    }

    private static Color32[] Vazios(int l, int a)
    {
        var px = new Color32[l * a];
        for (int i = 0; i < px.Length; i++) px[i] = Vazio;
        return px;
    }

    // Contorno na cor escura do próprio desenho (só em volta do que é sólido).
    private static void Contornar(Color32[] px, int l, int a)
    {
        var copia = (Color32[])px.Clone();
        for (int x = 0; x < l; x++)
            for (int y = 0; y < a; y++)
            {
                if (copia[y * l + x].a > 128) continue;
                foreach (var (vx, vy) in new[] { (x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1) })
                {
                    if (vx < 0 || vy < 0 || vx >= l || vy >= a) continue;
                    Color32 v = copia[vy * l + vx];
                    if (v.a <= 128) continue;
                    px[y * l + x] = new Color32((byte)(v.r * 0.32f + 6), (byte)(v.g * 0.32f + 6), (byte)(v.b * 0.34f + 10), 255);
                    break;
                }
            }
    }

    // Peças mais altas que 16 px (corrimão da frente, pilar) sobem por cima da
    // célula de cima: o pivô fica no centro da parte de baixo (16x16).
    private static TileBase Salvar(string nome, Color32[] pixels, int altura = T)
    {
        string png = $"{Pasta}/{nome}.png";
        var tex = new Texture2D(T, altura, TextureFormat.RGBA32, false);
        tex.SetPixels32(pixels);
        tex.Apply();
        File.WriteAllBytes(png, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(png);
        var importador = (TextureImporter)AssetImporter.GetAtPath(png);
        importador.textureType = TextureImporterType.Sprite;
        importador.spriteImportMode = SpriteImportMode.Single;
        importador.spritePixelsPerUnit = T;
        importador.filterMode = FilterMode.Point;
        importador.textureCompression = TextureImporterCompression.Uncompressed;
        importador.mipmapEnabled = false;
        importador.wrapMode = TextureWrapMode.Clamp;
        var config = new TextureImporterSettings();
        importador.ReadTextureSettings(config);
        config.spriteAlignment = (int)SpriteAlignment.Custom;
        config.spritePivot = new Vector2(0.5f, (T / 2f) / altura);
        importador.SetTextureSettings(config);
        importador.SaveAndReimport();

        string caminhoTile = $"{Pasta}/{nome}.asset";
        Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(caminhoTile);
        if (tile == null)
        {
            tile = ScriptableObject.CreateInstance<Tile>();
            AssetDatabase.CreateAsset(tile, caminhoTile);
        }
        tile.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(png);
        tile.colliderType = Tile.ColliderType.None;
        EditorUtility.SetDirty(tile);
        AssetDatabase.SaveAssets();
        return tile;
    }
}
#endif
