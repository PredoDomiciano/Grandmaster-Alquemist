#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

// Pixel art (16 px por unidade) para os interiores das casas, já que o pacote
// não tem móveis nem paredes internas: piso de tábuas, parede de reboco com
// viga e lambri, janela, estante, armário, fogão a lenha, tapete e criado-mudo.
// Gera os PNGs em Assets/Tiles/Art/Interior (e Tiles para piso/parede).
public static class ArteInterior
{
    public const string Pasta = "Assets/Tiles/Art/Interior";
    private const int T = 16;

    // Madeira dos móveis (mesma família de cor da ponte).
    private static readonly Color32 Contorno = C(52, 32, 20);
    private static readonly Color32 MadEscura = C(96, 60, 34);
    private static readonly Color32 MadMedia = C(136, 88, 50);
    private static readonly Color32 MadClara = C(172, 118, 70);
    private static readonly Color32 MadBrilho = C(202, 152, 100);

    // Piso um pouco mais claro que os móveis, para eles destacarem.
    private static readonly Color32 PisoBase = C(160, 112, 72);
    private static readonly Color32 PisoClaro = C(184, 134, 88);
    private static readonly Color32 PisoEscuro = C(120, 82, 52);
    private static readonly Color32 PisoFresta = C(88, 58, 36);

    private static readonly Color32 Reboco = C(222, 206, 172);
    private static readonly Color32 RebocoSombra = C(204, 186, 150);
    private static readonly Color32 RebocoLuz = C(234, 222, 194);

    private static readonly Color32 Vidro = C(112, 162, 204);
    private static readonly Color32 VidroClaro = C(156, 200, 232);
    private static readonly Color32 Reflexo = C(226, 242, 250);

    private static readonly Color32 Ferro = C(50, 50, 58);
    private static readonly Color32 FerroMedio = C(76, 76, 86);
    private static readonly Color32 FerroClaro = C(112, 112, 124);
    private static readonly Color32 FogoAmarelo = C(255, 214, 96);
    private static readonly Color32 FogoLaranja = C(242, 128, 44);
    private static readonly Color32 FogoVermelho = C(196, 58, 30);

    private static readonly Color32 TapeteFundo = C(132, 42, 46);
    private static readonly Color32 TapeteClaro = C(166, 60, 58);
    private static readonly Color32 TapeteEscuro = C(88, 26, 32);
    private static readonly Color32 Dourado = C(214, 172, 92);

    private static readonly Color32 Vazio = new Color32(0, 0, 0, 0);

    public struct Pecas
    {
        public TileBase Piso;
        public TileBase ParedeTopo;
        public TileBase ParedeMeio;
        public TileBase ParedeBase;
        public string Janela, Estante, Armario, Fogao, Tapete, CriadoMudo, Sombra;
    }

    public static Pecas Criar()
    {
        Directory.CreateDirectory(Pasta);
        return new Pecas
        {
            Piso = SalvarTile("Piso_Tabuas", PisoTabuas()),
            ParedeTopo = SalvarTile("Parede_Topo", ParedeTopo()),
            ParedeMeio = SalvarTile("Parede_Meio", ParedeMeio()),
            ParedeBase = SalvarTile("Parede_Base", ParedeBase()),
            Janela = SalvarSprite("Janela", JanelaDesenho(), true),
            Estante = SalvarSprite("Estante", EstanteDesenho(), true),
            Armario = SalvarSprite("Armario", ArmarioDesenho(), true),
            Fogao = SalvarSprite("Fogao_Lenha", FogaoDesenho(), true),
            Tapete = SalvarSprite("Tapete", TapeteDesenho(), false),
            CriadoMudo = SalvarSprite("Criado_Mudo", CriadoMudoDesenho(), true),
            Sombra = SalvarSprite("Sombra_Movel", SombraDesenho(), false),
        };
    }

    // ------------------------------------------------------------------
    // Tela de pixels simples (origem embaixo à esquerda, como na textura)
    // ------------------------------------------------------------------

    private class Tela
    {
        public readonly int L, A;
        public readonly Color32[] Px;

        public Tela(int l, int a)
        {
            L = l;
            A = a;
            Px = new Color32[l * a];
        }

        public void P(int x, int y, Color32 c)
        {
            if (x >= 0 && y >= 0 && x < L && y < A) Px[y * L + x] = c;
        }

        public void Ret(int x, int y, int l, int a, Color32 c)
        {
            for (int i = x; i < x + l; i++)
                for (int j = y; j < y + a; j++)
                    P(i, j, c);
        }

        public void Moldura(int x, int y, int l, int a, Color32 c)
        {
            for (int i = x; i < x + l; i++) { P(i, y, c); P(i, y + a - 1, c); }
            for (int j = y; j < y + a; j++) { P(x, j, c); P(x + l - 1, j, c); }
        }

        public void LinhaH(int x, int y, int l, Color32 c) => Ret(x, y, l, 1, c);
        public void LinhaV(int x, int y, int a, Color32 c) => Ret(x, y, 1, a, c);
    }

    // ------------------------------------------------------------------
    // Piso e paredes (tiles 16x16)
    // ------------------------------------------------------------------

    // Tábuas horizontais de 4 px. Só metade das tábuas tem emenda em cada
    // peça e o contraste é baixo, para o piso não "brigar" com os móveis.
    private static Tela PisoTabuas()
    {
        var t = new Tela(T, T);
        int[] emenda = { 11, -1, 4, -1 };
        int[] veio = { 3, 9, 13, 6 };
        for (int linha = 0; linha < 4; linha++)
        {
            int y0 = linha * 4;
            t.Ret(0, y0, T, 4, PisoBase);
            t.LinhaH(0, y0 + 3, T, PisoClaro);   // borda de cima iluminada
            t.LinhaH(0, y0, T, PisoEscuro);      // borda de baixo na sombra
            t.P(veio[linha], y0 + 2, PisoEscuro);       // veio discreto
            t.P(veio[linha] + 1, y0 + 2, PisoEscuro);
            if (emenda[linha] >= 0)
            {
                t.LinhaV(emenda[linha], y0, 3, PisoFresta);
                t.P(emenda[linha] + 1, y0 + 3, PisoEscuro);
            }
        }
        return t;
    }

    // Sombra oval suave para pôr sob os móveis (dá a impressão de apoio no chão).
    private static Tela SombraDesenho()
    {
        var t = new Tela(32, 10);
        for (int x = 0; x < 32; x++)
        {
            for (int y = 0; y < 10; y++)
            {
                float dx = (x + 0.5f - 16f) / 16f;
                float dy = (y + 0.5f - 5f) / 5f;
                float d = dx * dx + dy * dy;
                if (d < 1f)
                {
                    t.P(x, y, new Color32(30, 18, 10, (byte)(90 * (1f - d))));
                }
            }
        }
        return t;
    }

    // Viga de madeira encostada no teto, com o reboco abaixo.
    private static Tela ParedeTopo()
    {
        var t = ParedeMeio();
        t.Ret(0, 9, T, 7, MadMedia);
        t.LinhaH(0, 15, T, MadClara);
        t.LinhaH(0, 14, T, MadBrilho);
        t.LinhaH(0, 10, T, MadEscura);
        t.LinhaH(0, 9, T, Contorno);
        t.LinhaH(0, 8, T, RebocoSombra); // sombra da viga no reboco
        t.P(3, 12, MadEscura); t.P(11, 11, MadEscura); // nós da madeira
        return t;
    }

    // Reboco claro com textura leve.
    private static Tela ParedeMeio()
    {
        var t = new Tela(T, T);
        t.Ret(0, 0, T, T, Reboco);
        int[,] manchas = { { 2, 3 }, { 9, 6 }, { 13, 12 }, { 5, 11 }, { 11, 1 }, { 7, 14 } };
        for (int i = 0; i < manchas.GetLength(0); i++)
        {
            t.P(manchas[i, 0], manchas[i, 1], RebocoSombra);
            t.P(manchas[i, 0] + 1, manchas[i, 1], RebocoLuz);
        }
        return t;
    }

    // Lambri de madeira na parte de baixo da parede.
    private static Tela ParedeBase()
    {
        var t = ParedeMeio();
        t.Ret(0, 0, T, 9, MadMedia);
        for (int x = 0; x < T; x += 4)
        {
            t.LinhaV(x, 0, 9, MadEscura);
            t.LinhaV(x + 1, 0, 9, MadClara);
        }
        t.LinhaH(0, 9, T, Contorno);
        t.LinhaH(0, 10, T, MadBrilho);   // acabamento do lambri
        t.LinhaH(0, 11, T, RebocoSombra);
        t.LinhaH(0, 0, T, Contorno);
        return t;
    }

    // ------------------------------------------------------------------
    // Móveis
    // ------------------------------------------------------------------

    // Janela de duas folhas (32x24) com moldura, reflexo e parapeito.
    private static Tela JanelaDesenho()
    {
        var t = new Tela(32, 24);
        t.Ret(2, 3, 28, 20, MadMedia);
        t.Moldura(2, 3, 28, 20, Contorno);
        t.Ret(4, 5, 24, 16, Vidro);
        t.Ret(4, 13, 24, 8, VidroClaro);         // céu mais claro em cima
        t.LinhaV(15, 5, 16, MadMedia);           // divisória central
        t.LinhaV(16, 5, 16, MadEscura);
        t.LinhaH(4, 12, 24, MadMedia);           // travessa
        for (int i = 0; i < 5; i++)              // reflexos diagonais
        {
            t.P(6 + i, 19 - i, Reflexo);
            t.P(19 + i, 19 - i, Reflexo);
            t.P(7 + i, 19 - i, Reflexo);
        }
        t.Ret(0, 0, 32, 3, MadClara);            // parapeito
        t.LinhaH(0, 2, 32, MadBrilho);
        t.LinhaH(0, 0, 32, Contorno);
        return t;
    }

    // Estante (32x48) com três prateleiras de livros coloridos e um vaso.
    private static Tela EstanteDesenho()
    {
        var t = new Tela(32, 48);
        t.Ret(1, 0, 30, 47, MadMedia);
        t.Moldura(1, 0, 30, 47, Contorno);
        t.Ret(4, 3, 24, 40, MadEscura);          // fundo da estante
        t.Ret(0, 44, 32, 4, MadClara);           // tampo
        t.LinhaH(0, 47, 32, Contorno);
        t.LinhaH(0, 46, 32, MadBrilho);

        Color32[] capas =
        {
            C(62, 92, 150), C(150, 52, 50), C(64, 122, 72), C(200, 160, 62), C(112, 72, 132), C(176, 96, 60),
        };
        int[] alturaPrateleira = { 3, 16, 29 };
        int cor = 0;
        foreach (int y0 in alturaPrateleira)
        {
            t.Ret(3, y0 - 1, 26, 2, MadClara);   // prateleira
            t.LinhaH(3, y0 - 2, 26, Contorno);
            int x = 5;
            while (x < 26)
            {
                int largura = 2 + (cor % 2);
                int altura = 8 + (cor * 3) % 4;
                Color32 capa = capas[cor % capas.Length];
                t.Ret(x, y0 + 1, largura, altura, capa);
                t.LinhaV(x, y0 + 1, altura, Escurecer(capa));
                t.LinhaH(x, y0 + altura - 2, largura, Dourado); // detalhe na lombada
                x += largura + 1;
                cor++;
                if (y0 == 29 && x > 18) break;   // espaço para o vaso na prateleira de cima
            }
        }

        // Vaso na prateleira de cima.
        t.Ret(21, 30, 5, 6, C(92, 140, 150));
        t.Ret(22, 36, 3, 2, C(70, 110, 120));
        t.P(22, 33, C(140, 190, 196));
        return t;
    }

    // Armário de duas portas (32x48) com puxadores e moldura no topo.
    private static Tela ArmarioDesenho()
    {
        var t = new Tela(32, 48);
        t.Ret(2, 0, 28, 44, MadMedia);
        t.Moldura(2, 0, 28, 44, Contorno);
        t.Ret(0, 43, 32, 5, MadClara);           // cornija
        t.LinhaH(0, 47, 32, Contorno);
        t.LinhaH(0, 46, 32, MadBrilho);
        t.LinhaH(0, 43, 32, Contorno);

        foreach (int x0 in new[] { 4, 17 })      // duas portas
        {
            t.Ret(x0, 4, 11, 36, MadClara);
            t.Moldura(x0, 4, 11, 36, MadEscura);
            t.Moldura(x0 + 2, 8, 7, 12, MadEscura);   // almofadas da porta
            t.Moldura(x0 + 2, 24, 7, 12, MadEscura);
            t.LinhaV(x0 + 1, 5, 34, MadBrilho);
        }
        t.Ret(13, 20, 2, 3, Dourado);            // puxadores
        t.Ret(17, 20, 2, 3, Dourado);
        t.Ret(2, 0, 28, 2, MadEscura);           // rodapé do móvel
        return t;
    }

    // Fogão a lenha de ferro (32x48) com fogo aceso e chaminé até o teto.
    private static Tela FogaoDesenho()
    {
        var t = new Tela(32, 48);
        // Chaminé.
        t.Ret(20, 22, 6, 26, FerroMedio);
        t.LinhaV(20, 22, 26, Ferro);
        t.LinhaV(25, 22, 26, Ferro);
        t.LinhaV(22, 22, 26, FerroClaro);
        t.Ret(19, 34, 8, 2, Ferro);              // anel da chaminé

        // Corpo.
        t.Ret(2, 3, 28, 19, FerroMedio);
        t.Moldura(2, 3, 28, 19, Ferro);
        t.Ret(1, 20, 30, 3, FerroClaro);         // chapa de cima
        t.LinhaH(1, 22, 30, C(150, 150, 160));
        t.LinhaH(1, 20, 30, Ferro);
        t.Ret(5, 21, 6, 1, C(150, 70, 40));      // brilho quente da chapa

        // Porta com fogo.
        t.Ret(6, 6, 14, 11, Ferro);
        t.Ret(7, 7, 12, 9, FogoVermelho);
        t.Ret(8, 7, 10, 6, FogoLaranja);
        t.Ret(10, 7, 6, 4, FogoAmarelo);
        t.P(9, 13, FogoLaranja); t.P(13, 14, FogoLaranja); t.P(16, 13, FogoLaranja);
        t.Ret(7, 7, 12, 1, C(60, 30, 20));       // lenha
        t.LinhaV(10, 7, 9, Ferro);               // grade da porta
        t.LinhaV(15, 7, 9, Ferro);
        t.Ret(23, 10, 3, 3, FerroClaro);         // regulador

        // Pés.
        t.Ret(3, 0, 3, 3, Ferro);
        t.Ret(26, 0, 3, 3, Ferro);
        return t;
    }

    // Tapete retangular (64x40) com borda dourada, losango central e franjas.
    private static Tela TapeteDesenho()
    {
        var t = new Tela(64, 40);
        t.Ret(3, 0, 58, 40, TapeteFundo);
        t.Moldura(5, 2, 54, 36, Dourado);
        t.Moldura(7, 4, 50, 32, TapeteEscuro);
        t.Ret(8, 5, 48, 30, TapeteClaro);
        t.Ret(10, 7, 44, 26, TapeteFundo);

        // Losango central.
        for (int i = 0; i < 10; i++)
        {
            t.LinhaH(32 - i * 2, 20 + i, i * 4 + 1, Dourado);
            t.LinhaH(32 - i * 2, 19 - i, i * 4 + 1, Dourado);
        }
        for (int i = 0; i < 7; i++)
        {
            t.LinhaH(32 - i * 2, 20 + i, i * 4 + 1, TapeteEscuro);
            t.LinhaH(32 - i * 2, 19 - i, i * 4 + 1, TapeteEscuro);
        }

        // Franjas nas pontas.
        for (int y = 1; y < 39; y += 2)
        {
            t.Ret(0, y, 3, 1, C(226, 210, 170));
            t.Ret(61, y, 3, 1, C(226, 210, 170));
        }
        return t;
    }

    // Criado-mudo (16x20) com uma gaveta.
    private static Tela CriadoMudoDesenho()
    {
        var t = new Tela(16, 20);
        t.Ret(1, 0, 14, 17, MadMedia);
        t.Moldura(1, 0, 14, 17, Contorno);
        t.Ret(0, 16, 16, 4, MadClara);
        t.LinhaH(0, 19, 16, Contorno);
        t.LinhaH(0, 18, 16, MadBrilho);
        t.Ret(3, 8, 10, 6, MadClara);            // gaveta
        t.Moldura(3, 8, 10, 6, MadEscura);
        t.Ret(7, 10, 2, 2, Dourado);
        t.Ret(1, 0, 14, 2, MadEscura);
        return t;
    }

    // ------------------------------------------------------------------
    // Salvamento
    // ------------------------------------------------------------------

    private static Color32 C(byte r, byte g, byte b) => new Color32(r, g, b, 255);

    private static Color32 Escurecer(Color32 c)
    {
        return new Color32((byte)(c.r * 0.7f), (byte)(c.g * 0.7f), (byte)(c.b * 0.7f), 255);
    }

    private static string SalvarPng(string nome, Tela t, bool pivoNaBase)
    {
        string png = $"{Pasta}/{nome}.png";
        var tex = new Texture2D(t.L, t.A, TextureFormat.RGBA32, false);
        tex.SetPixels32(t.Px);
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
        config.spriteAlignment = (int)(pivoNaBase ? SpriteAlignment.BottomCenter : SpriteAlignment.Center);
        importador.SetTextureSettings(config);
        importador.SaveAndReimport();
        return png;
    }

    private static string SalvarSprite(string nome, Tela t, bool pivoNaBase)
    {
        return SalvarPng(nome, t, pivoNaBase);
    }

    private static TileBase SalvarTile(string nome, Tela t)
    {
        string png = SalvarPng(nome, t, false);
        string caminhoTile = $"{Pasta}/{nome}.asset";
        Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(caminhoTile);
        if (tile == null)
        {
            tile = ScriptableObject.CreateInstance<Tile>();
            AssetDatabase.CreateAsset(tile, caminhoTile);
        }
        tile.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(png);
        tile.colliderType = Tile.ColliderType.Grid;
        EditorUtility.SetDirty(tile);
        AssetDatabase.SaveAssets();
        return tile;
    }
}
#endif
