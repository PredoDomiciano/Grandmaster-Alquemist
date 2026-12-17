#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

// Casas em estilo chinês em vista 3/4 (projeção oblíqua: a casa aparece "de
// ladinho", mostrando a fachada e a parede lateral recuando para cima e para
// a direita), desenhadas em pixel art a 16 px por unidade.
//
// Faces: base de pedra (frente e lateral), fachada iluminada (colunas,
// janelas de treliça, porta), parede lateral na sombra, faixa de vigas
// pintadas contornando as duas faces, telhado de quatro águas com a encosta
// da frente e a encosta lateral (mais escura), beiral curvo com as pontas
// levantadas, cumeeira deslocada pela profundidade com ornamentos.
public static class ArteCasasChinesas
{
    public const string PastaArte = "Assets/Tiles/Art/Casas Chinesas";
    public const string PastaPrefab = "Assets/Prefab/Houses/Chinesas";

    public const string CasaFazenda = PastaPrefab + "/Casa_Fazenda.prefab";
    public const string CasaGrande = PastaPrefab + "/Casa_Grande.prefab";
    public const string CasaPequena = PastaPrefab + "/Casa_Pequena.prefab";
    public const string Loja = PastaPrefab + "/Loja.prefab";
    // Prédios únicos, com cara própria para o jogador saber o que é o quê.
    public const string LojaWangFu = PastaPrefab + "/Loja_Wang_Fu.prefab";
    public const string EscolaMarcial = PastaPrefab + "/Escola_Marcial.prefab";

    private class Config
    {
        public string Nome;
        public int Frente;            // largura da fachada (px)
        public int Corpo;             // altura das paredes
        public int Base = 6;          // altura da plataforma de pedra
        public int Beiral = 10;       // quanto o telhado passa da parede
        public int Dx = 16, Dy = 10;  // profundidade da casa na projeção (para a direita e para cima)
        public int Subida = 34;       // altura do telhado acima do beiral
        public int Colunas = 4;
        public bool TelhadoVerde;
        public string Telha;          // "vermelha" ou "azul": telhado de outra cor
        public bool Toldo;            // toldo listrado de comércio na fachada
        public bool PlacaGrande;
        public bool Enxaimel;
        public bool Placa;
        public bool Lanternas = true;
        public int LarguraPorta = 18;

        public int L => Beiral + Frente + Dx + Beiral;
        public int A => Base + Corpo + 3 + Subida + Dy + 12;
    }

    private static readonly Config[] Casas =
    {
        new Config { Nome = "Casa_Fazenda", Frente = 104, Corpo = 40, Subida = 34 },
        new Config { Nome = "Casa_Grande", Frente = 144, Corpo = 46, Beiral = 12, Dx = 18, Dy = 12, Subida = 40, Colunas = 6, LarguraPorta = 22 },
        new Config { Nome = "Casa_Pequena", Frente = 76, Corpo = 34, Beiral = 8, Dx = 14, Dy = 9, Subida = 28, Colunas = 2, Enxaimel = true, LarguraPorta = 16 },
        new Config { Nome = "Loja", Frente = 116, Corpo = 44, Subida = 36, TelhadoVerde = true, Placa = true, LarguraPorta = 22 },
        new Config { Nome = "Loja_Wang_Fu", Frente = 128, Corpo = 46, Subida = 38, Telha = "vermelha", Placa = true, PlacaGrande = true, Toldo = true, LarguraPorta = 24 },
        new Config { Nome = "Escola_Marcial", Frente = 184, Corpo = 52, Beiral = 14, Dx = 20, Dy = 13, Subida = 50, Colunas = 8, Telha = "azul", Placa = true, PlacaGrande = true, LarguraPorta = 30 },
    };

    // ------------------------------------------------------------------
    // Casas novas (dez/2026): fazenda, grande e pequena têm desenho novo, feito
    // pelo Docs/Casas/gerador/casas_novas.js (node ... --assets grava o PNG em
    // PastaArte). Aqui ficam só as medidas dele, para o colisor do prefab e a
    // posição da porta; mudar uma medida = mudar também no casas_novas.js.
    // ------------------------------------------------------------------
    private class CasaNova
    {
        public string Nome;
        public int Frente, Lado, Parede, Telhado, Porta;
        public int TelhadoDeCima;     // > 0 = casa de dois telhados (a grande)

        private const int Beiral = 11;
        public int L => Frente + Lado + Beiral * 2 + 4;
        public int A => 7 + (TelhadoDeCima > 0 ? TelhadoDeCima + 9 : 0) + Telhado + Parede + 6 + 4;
        public int X0 => Beiral + 2;               // começo da fachada
        public int X1 => X0 + Frente - 1;          // fim da fachada
        public int ParedeBaixo => 9;               // linha de baixo da parede, contada de baixo do desenho
        public int ParedeCima => ParedeBaixo + Parede - 1;

        // Meio da porta em px (o gerador usa Math.round, que arredonda .5 para cima).
        public float MeioPorta
        {
            get
            {
                int px0 = Mathf.FloorToInt((X0 + X1) / 2f - Porta / 2f + 0.5f);
                return px0 + Porta / 2f;
            }
        }
    }

    private static readonly CasaNova[] CasasNovas =
    {
        new CasaNova { Nome = "Casa_Fazenda", Frente = 96, Lado = 18, Parede = 46, Telhado = 40, Porta = 18 },
        new CasaNova { Nome = "Casa_Grande", Frente = 132, Lado = 22, Parede = 48, Telhado = 26, Porta = 22, TelhadoDeCima = 26 },
        new CasaNova { Nome = "Casa_Pequena", Frente = 66, Lado = 16, Parede = 40, Telhado = 32, Porta = 14 },
    };

    private static CasaNova Nova(string nome)
    {
        foreach (CasaNova n in CasasNovas)
        {
            if (n.Nome == nome) return n;
        }
        return null;
    }

    // Fração da largura do desenho onde fica o meio da porta (a fachada não
    // está centralizada no desenho por causa da parede lateral).
    public static float FracaoPorta(string prefab)
    {
        foreach (CasaNova n in CasasNovas)
        {
            if (prefab.EndsWith(n.Nome + ".prefab")) return n.MeioPorta / n.L;
        }
        foreach (Config c in Casas)
        {
            if (prefab.EndsWith(c.Nome + ".prefab"))
            {
                return (c.Beiral + c.Frente / 2f) / c.L;
            }
        }
        return 0.5f;
    }

    // ------------------------------------------------------------------
    // Paleta (luz vindo da esquerda e de cima)
    // ------------------------------------------------------------------

    private static readonly Color32[] TelhaCinza = { C(30, 34, 42), C(52, 60, 72), C(76, 86, 100), C(108, 120, 134), C(146, 156, 168) };
    private static readonly Color32[] TelhaVerde = { C(20, 48, 42), C(34, 82, 68), C(52, 116, 92), C(84, 154, 122), C(136, 196, 160) };
    private static readonly Color32[] TelhaVermelha = { C(70, 18, 18), C(116, 30, 26), C(160, 50, 38), C(198, 84, 58), C(232, 136, 100) };
    private static readonly Color32[] TelhaAzul = { C(18, 26, 52), C(30, 44, 84), C(48, 68, 118), C(78, 102, 152), C(128, 152, 196) };

    private static readonly Color32 Contorno = C(32, 22, 20);
    private static readonly Color32 Reboco = C(232, 224, 204);
    private static readonly Color32 RebocoSombra = C(206, 196, 174);
    private static readonly Color32 RebocoLateral = C(178, 166, 146);
    private static readonly Color32 RebocoLateralEscuro = C(150, 138, 120);
    private static readonly Color32[] Madeira = { C(64, 38, 24), C(96, 60, 36), C(128, 82, 50), C(158, 108, 66) };
    private static readonly Color32[] Coluna = { C(96, 20, 20), C(150, 34, 30), C(186, 56, 46), C(220, 92, 70) };
    private static readonly Color32 VigaVerde = C(44, 104, 96);
    private static readonly Color32 VigaAzul = C(48, 78, 132);
    private static readonly Color32 Ouro = C(226, 182, 84);
    private static readonly Color32 OuroEscuro = C(164, 120, 46);
    private static readonly Color32[] Pedra = { C(92, 90, 88), C(124, 120, 116), C(154, 150, 144), C(186, 182, 174) };
    private static readonly Color32 Papel = C(240, 226, 188);
    private static readonly Color32 PapelSombra = C(214, 196, 152);
    private static readonly Color32 Trelica = C(84, 48, 28);
    private static readonly Color32 Porta = C(138, 32, 28);
    private static readonly Color32 PortaLuz = C(174, 52, 40);
    private static readonly Color32 Lanterna = C(208, 46, 36);
    private static readonly Color32 LanternaLuz = C(248, 116, 74);

    // Só os prédios únicos (não redesenha as casas que já estão nas cenas).
    public static void CriarLojaEEscola()
    {
        Directory.CreateDirectory(PastaArte);
        Directory.CreateDirectory(PastaPrefab);
        foreach (Config c in Casas)
        {
            if (c.Nome == "Loja_Wang_Fu" || c.Nome == "Escola_Marcial") Criar(c);
        }
        AssetDatabase.SaveAssets();
    }

    public static void CriarTodas()
    {
        Directory.CreateDirectory(PastaArte);
        Directory.CreateDirectory(PastaPrefab);
        foreach (Config c in Casas)
        {
            // As 3 casas novas não são mais desenhadas aqui (o desenho vem do node).
            if (Nova(c.Nome) != null) continue;
            Criar(c);
        }
        AplicarCasasNovas();
        AssetDatabase.SaveAssets();
    }

    // Usa os PNGs novos (gravados pelo casas_novas.js --assets): acerta a
    // importação e refaz o prefab com o colisor nas medidas novas. As cenas
    // usam esses prefabs, então atualizam sozinhas (sem regerar nada).
    public static int AplicarCasasNovas()
    {
        Directory.CreateDirectory(PastaPrefab);
        int feitas = 0;
        foreach (CasaNova n in CasasNovas)
        {
            string png = $"{PastaArte}/{n.Nome}.png";
            if (!File.Exists(png))
            {
                Debug.LogError($"[Casas Chinesas] Falta {png}. Rode na raiz do projeto: node Docs/Casas/gerador/casas_novas.js --assets");
                continue;
            }
            AssetDatabase.ImportAsset(png, ImportAssetOptions.ForceUpdate);
            Importar(png);

            var textura = AssetDatabase.LoadAssetAtPath<Texture2D>(png);
            if (textura != null && (textura.width != n.L || textura.height != n.A))
            {
                Debug.LogWarning($"[Casas Chinesas] {n.Nome}.png tem {textura.width}x{textura.height}, esperado {n.L}x{n.A}: " +
                                 "as medidas do casas_novas.js e do CasasNovas (ArteCasasChinesas.cs) estão diferentes; o colisor pode ficar torto.");
            }

            float meio = n.L / 2f;
            float esquerda = (n.X0 - 3 - meio) / 16f;
            float direita = (n.X1 + n.Lado + 2 - meio) / 16f;
            float baixo = (n.ParedeBaixo + 3) / 16f;                 // logo acima dos degraus
            float cima = (n.ParedeCima + n.Lado / 2) / 16f;          // a lateral sobe 1 px a cada 2
            SalvarPrefab(n.Nome, png, esquerda, direita, baixo, cima);
            feitas++;
        }
        return feitas;
    }

    // ------------------------------------------------------------------
    // Desenho
    // ------------------------------------------------------------------

    private static void Criar(Config c)
    {
        var t = new Tela(c.L, c.A);
        int x0 = c.Beiral;                    // fachada: x0..x1, y0..y1
        int x1 = c.Beiral + c.Frente - 1;
        int y0 = c.Base;
        int y1 = c.Base + c.Corpo;
        int portaX0 = x0 + c.Frente / 2 - c.LarguraPorta / 2;
        int portaX1 = portaX0 + c.LarguraPorta - 1;

        DesenharBase(t, c, x0, x1, portaX0, portaX1);
        DesenharLateral(t, c, x1, y0, y1);
        DesenharFachada(t, c, x0, x1, y0, y1, portaX0, portaX1);
        DesenharVigas(t, c, x0, x1, y1);
        DesenharTelhado(t, c, x0, x1, y1);
        if (c.Toldo) DesenharToldo(t, x0, x1, y1, portaX0, portaX1);
        if (c.Lanternas) DesenharLanternas(t, x0, x1, y1);
        if (c.Placa) DesenharPlaca(t, c, x0, y1);
        Contornar(t);

        string png = Salvar(c.Nome, t);
        CriarPrefab(c, png, x0, x1, y0, y1);
    }

    // Plataforma de pedra: face da frente, face lateral (em perspectiva) e degraus.
    private static void DesenharBase(Tela t, Config c, int x0, int x1, int portaX0, int portaX1)
    {
        int bx0 = x0 - 4, bx1 = x1 + 4;

        // Sombra da casa projetada no chão, à direita (luz vindo da esquerda).
        for (int i = 0; i <= c.Dx + 4; i++)
        {
            int limite = Mathf.Min(c.Dy + 2, i * c.Dy / Mathf.Max(1, c.Dx) + 2);
            for (int y = 0; y < limite; y++)
            {
                t.P(bx1 + 1 + i, y, new Color32(20, 30, 20, (byte)(110 - i * 3)));
            }
        }

        for (int i = 0; i <= c.Dx; i++)
        {
            int x = bx1 + 1 + i;
            int deslocY = i * c.Dy / Mathf.Max(1, c.Dx);
            for (int y = 0; y < c.Base; y++)
            {
                t.P(x, y + deslocY, (y + i) % 7 == 0 ? Pedra[0] : Pedra[1]);
            }
        }
        t.Ret(bx0, 0, bx1 - bx0 + 1, c.Base, Pedra[2]);
        t.LinhaH(bx0, c.Base - 1, bx1 - bx0 + 1, Pedra[3]);
        t.LinhaH(bx0, 0, bx1 - bx0 + 1, Pedra[0]);
        for (int x = bx0 + 5; x < bx1; x += 10)
        {
            t.LinhaV(x, 1, c.Base - 2, Pedra[1]);
            t.LinhaV(x + 5, 1, c.Base / 2, Pedra[1]);
        }
        for (int d = 0; d < 2; d++)
        {
            int y = d * 3;
            int dx0 = portaX0 - 5 + d * 2, dx1 = portaX1 + 5 - d * 2;
            t.Ret(dx0, y, dx1 - dx0 + 1, 3, Pedra[3]);
            t.LinhaH(dx0, y, dx1 - dx0 + 1, Pedra[1]);
            t.LinhaV(dx1, y, 3, Pedra[1]);
        }
    }

    // Parede lateral na sombra, com coluna no canto de trás e uma janela.
    private static void DesenharLateral(Tela t, Config c, int x1, int y0, int y1)
    {
        int jBaixo = c.Corpo / 3, jCima = c.Corpo / 3 + c.Corpo / 3;
        for (int i = 1; i <= c.Dx; i++)
        {
            int x = x1 + i;
            float s = i / (float)c.Dx;
            int deslocY = Mathf.RoundToInt(s * c.Dy);
            for (int y = y0; y < y1; y++)
            {
                int h = y - y0;
                Color32 cor = h > c.Corpo - 5 ? RebocoLateralEscuro : RebocoLateral;
                if (c.Enxaimel && (Mathf.Abs(h - c.Corpo / 2) <= 1 || i % 12 < 2)) cor = Madeira[0];
                if (h < 3) cor = Madeira[0];

                bool janela = s > 0.3f && s < 0.72f && h > jBaixo && h < jCima;
                if (janela)
                {
                    bool borda = s < 0.36f || s > 0.66f || h == jBaixo + 1 || h == jCima - 1;
                    cor = borda ? Trelica : ((i % 3 == 0 || h % 3 == 0) ? Trelica : PapelSombra);
                }
                t.P(x, y + deslocY, cor);
            }
        }

        int xc = x1 + c.Dx - 2;
        for (int y = y0; y < y1 + 2; y++)
        {
            t.P(xc, y + c.Dy, Coluna[0]);
            t.P(xc + 1, y + c.Dy, Coluna[1]);
            t.P(xc + 2, y + c.Dy, Coluna[0]);
        }
    }

    private static void DesenharFachada(Tela t, Config c, int x0, int x1, int y0, int y1, int portaX0, int portaX1)
    {
        for (int x = x0; x <= x1; x++)
        {
            for (int y = y0; y < y1; y++)
            {
                int h = y - y0;
                Color32 cor = h > c.Corpo - 6 ? RebocoSombra : Reboco;
                if (c.Enxaimel)
                {
                    bool montante = (x - x0) % 12 < 3;
                    bool travessa = Mathf.Abs(h - c.Corpo / 2) <= 1;
                    if (montante || travessa)
                    {
                        int k = montante ? (x - x0) % 12 : 1;
                        cor = k == 0 ? Madeira[3] : k == 2 ? Madeira[1] : Madeira[2];
                    }
                }
                t.P(x, y, cor);
            }
        }
        t.Ret(x0, y0, x1 - x0 + 1, 3, Madeira[1]);
        t.LinhaH(x0, y0 + 3, x1 - x0 + 1, Madeira[2]);

        DesenharJanelas(t, c, x0, x1, y0, portaX0, portaX1);
        DesenharPorta(t, c, portaX0, portaX1, y0);
        DesenharColunas(t, c, x0, x1, y0, y1, portaX0, portaX1);
    }

    private static void DesenharJanelas(Tela t, Config c, int x0, int x1, int y0, int portaX0, int portaX1)
    {
        int alturaJanela = c.Corpo / 2 - 2;
        int jy0 = y0 + c.Corpo / 3;
        int n = Mathf.Max(2, c.Colunas);
        for (int i = 0; i < n - 1; i++)
        {
            int cx0 = x0 + (x1 - x0) * i / (n - 1) + 6;
            int cx1 = x0 + (x1 - x0) * (i + 1) / (n - 1) - 6;
            if (cx1 >= portaX0 - 3 && cx0 <= portaX1 + 3) continue;
            int largura = cx1 - cx0 + 1;
            if (largura < 8) continue;

            t.Ret(cx0 - 1, jy0 - 1, largura + 2, alturaJanela + 2, Trelica);
            t.Ret(cx0, jy0, largura, alturaJanela, Papel);
            t.Ret(cx0, jy0, largura, 2, PapelSombra);
            for (int x = cx0 + 2; x < cx1; x += 3) t.LinhaV(x, jy0, alturaJanela, Trelica);
            for (int y = jy0 + 2; y < jy0 + alturaJanela; y += 3) t.LinhaH(cx0, y, largura, Trelica);
            t.Ret(cx0 - 2, jy0 - 3, largura + 4, 2, Madeira[2]);
            t.LinhaH(cx0 - 2, jy0 - 3, largura + 4, Madeira[0]);
            t.LinhaH(cx0 - 1, jy0 + alturaJanela, largura + 2, Madeira[3]);
        }
    }

    private static void DesenharPorta(Tela t, Config c, int x0, int x1, int y0)
    {
        int altura = (int)(c.Corpo * 0.78f);
        int largura = x1 - x0 + 1;
        t.Ret(x0 - 2, y0, largura + 4, altura + 3, Contorno);
        t.Ret(x0 - 1, y0, largura + 2, altura + 2, Madeira[1]);
        t.Ret(x0, y0, largura, altura, Porta);
        int meio = x0 + largura / 2;
        t.LinhaV(meio, y0, altura, Contorno);
        t.LinhaV(x0 + 1, y0, altura, PortaLuz);
        t.LinhaV(meio + 1, y0, altura, PortaLuz);
        for (int y = y0 + 4; y < y0 + altura - 2; y += 4)
        {
            for (int x = x0 + 3; x < x1 - 1; x += 4)
            {
                if (x != meio && x != meio + 1) t.P(x, y, Ouro);
            }
        }
        t.Ret(meio - 3, y0 + altura / 2, 2, 2, Ouro);
        t.Ret(meio + 2, y0 + altura / 2, 2, 2, Ouro);
        t.Ret(x0 - 3, y0 + altura + 2, largura + 6, 2, Coluna[1]);
    }

    private static void DesenharColunas(Tela t, Config c, int x0, int x1, int y0, int y1, int portaX0, int portaX1)
    {
        int n = Mathf.Max(2, c.Colunas);
        for (int i = 0; i < n; i++)
        {
            int x = x0 + (x1 - x0) * i / (n - 1) - 2;
            if (i != 0 && i != n - 1 && x + 4 >= portaX0 - 3 && x <= portaX1 + 3) continue;

            t.Ret(x, y0, 5, y1 - y0 + 2, Coluna[1]);
            t.LinhaV(x, y0, y1 - y0 + 2, Coluna[2]);
            t.LinhaV(x + 1, y0, y1 - y0 + 2, Coluna[3]);
            t.LinhaV(x + 4, y0, y1 - y0 + 2, Coluna[0]);
            t.Ret(x - 1, y0, 7, 2, Pedra[3]);
            t.LinhaH(x - 1, y0, 7, Pedra[1]);
        }
    }

    // Faixa de vigas pintadas na frente e continuando pela lateral (mais escura).
    private static void DesenharVigas(Tela t, Config c, int x0, int x1, int y1)
    {
        for (int x = x0 - 3; x <= x1 + c.Dx; x++)
        {
            bool lateral = x > x1;
            int deslocY = lateral ? (x - x1) * c.Dy / Mathf.Max(1, c.Dx) : 0;
            int k = ((x - x0) % 12 + 12) % 12;
            Color32 pintura = k < 6 ? VigaVerde : VigaAzul;
            if (k == 3 || k == 9) pintura = Ouro;
            float f = lateral ? 0.7f : 1f;
            t.P(x, y1 + deslocY, Contorno);
            t.P(x, y1 + 1 + deslocY, Escurecer(Coluna[1], f));
            t.P(x, y1 + 2 + deslocY, Escurecer(pintura, f));
            t.P(x, y1 + 3 + deslocY, Escurecer(pintura, f));
            t.P(x, y1 + 4 + deslocY, Escurecer(Coluna[2], f));
        }
    }

    // Telhado de quatro águas em perspectiva: encosta lateral (sombra) e
    // encosta da frente (luz), com beiral curvo e cumeeira com ornamentos.
    private static void DesenharTelhado(Tela t, Config c, int x0, int x1, int y1)
    {
        Color32[] cor = c.Telha == "vermelha" ? TelhaVermelha : c.Telha == "azul" ? TelhaAzul : c.TelhadoVerde ? TelhaVerde : TelhaCinza;
        int yE = y1 + 3;
        int xL = x0 - c.Beiral + 1;
        int xR = x1 + c.Beiral - 1;
        int recuo = (int)(c.Frente * 0.2f);
        int yR = yE + c.Subida;
        var RL = new Vector2(xL + recuo + c.Dx / 2f, yR);
        var RR = new Vector2(xR - recuo + c.Dx / 2f, yR);
        var A = new Vector2(xR, yE + Levante(1f));
        var B = new Vector2(xR + c.Dx, yE + c.Dy + Levante(0.6f));

        // 1. Encosta lateral (triângulo A-B-RR), na sombra.
        Vector2 dirBeiral = (B - A).normalized;
        int minX = Mathf.FloorToInt(Mathf.Min(A.x, RR.x)), maxX = Mathf.CeilToInt(B.x);
        for (int x = minX; x <= maxX; x++)
        {
            for (int y = (int)A.y - 2; y <= yR; y++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f);
                if (!DentroTriangulo(p, A, B, RR)) continue;
                float u = Vector2.Dot(p - A, dirBeiral);
                int k = ((int)Mathf.Floor(u) % 4 + 4) % 4;
                int tom = k == 0 ? 2 : k == 3 ? 0 : 1;
                if ((y - (int)A.y) % 6 == 5) tom = Mathf.Max(0, tom - 1);
                t.P(x, y, cor[tom]);
            }
        }
        LinhaBeiral(t, A, B, cor);

        // 2. Encosta da frente.
        for (int x = xL; x <= xR; x++)
        {
            float d = Mathf.Abs(x + 0.5f - (xL + xR) / 2f) / ((xR - xL) / 2f);
            int yBaixo = yE + Levante(d);
            int yTopo;
            if (x < RL.x) yTopo = Mathf.RoundToInt(Mathf.Lerp(yE + Levante(1f), yR, (x - xL) / (RL.x - xL)));
            else if (x > RR.x) yTopo = Mathf.RoundToInt(Mathf.Lerp(yR, yE + Levante(1f), (x - RR.x) / (xR - RR.x)));
            else yTopo = yR;

            for (int y = yBaixo; y <= yTopo; y++)
            {
                float alturaRel = (y - yE) / (float)c.Subida;
                int k = x % 4;
                int tom = k == 0 ? 3 : k == 3 ? 1 : 2;
                if ((y - yBaixo) % 6 == 5 && k != 3) tom--;
                if (alturaRel < 0.18f && tom > 1) tom--;
                if (alturaRel > 0.8f && tom < 4 && k == 0) tom++;
                if (x > RR.x) tom = Mathf.Max(0, tom - 1);
                t.P(x, y, cor[tom]);
            }

            t.P(x, yBaixo - 1, Contorno);
            t.P(x, yBaixo, cor[0]);
            t.P(x, yBaixo + 1, (x % 4 == 1 || x % 4 == 2) ? cor[4] : cor[1]);
            t.P(x, yBaixo + 2, (x % 4 == 1 || x % 4 == 2) ? cor[3] : cor[1]);
        }

        // Espigão entre a encosta da frente e a lateral.
        Linha(t, A, RR, cor[3]);

        // 3. Cumeeira com faixa de luz.
        for (int x = Mathf.RoundToInt(RL.x); x <= Mathf.RoundToInt(RR.x); x++)
        {
            t.P(x, yR - 1, cor[0]);
            t.P(x, yR, cor[1]);
            t.P(x, yR + 1, cor[1]);
            t.P(x, yR + 2, cor[3]);
            t.P(x, yR + 3, Contorno);
        }
        foreach (int lado in new[] { -1, 1 })
        {
            int px = Mathf.RoundToInt(lado < 0 ? RL.x : RR.x);
            for (int i = 0; i < 7; i++)
            {
                int y = yR + 1 + (i * i) / 8;
                t.P(px + lado * i, y - 1, cor[0]);
                t.P(px + lado * i, y, cor[1]);
                t.P(px + lado * i, y + 1, cor[3]);
            }
            t.P(px + lado * 7, yR + 8, Ouro);
            t.P(px + lado * 7, yR + 9, Ouro);
        }
        int meio = Mathf.RoundToInt((RL.x + RR.x) / 2f);
        t.Ret(meio - 2, yR + 3, 4, 3, Ouro);
        t.P(meio - 2, yR + 5, OuroEscuro);

        int Levante(float dist) => Mathf.RoundToInt(Mathf.Pow(Mathf.Clamp01(dist), 3.4f) * 9f);
    }

    private static void LinhaBeiral(Tela t, Vector2 a, Vector2 b, Color32[] cor)
    {
        int passos = Mathf.CeilToInt(Vector2.Distance(a, b));
        for (int i = 0; i <= passos; i++)
        {
            Vector2 p = Vector2.Lerp(a, b, i / (float)passos);
            int x = Mathf.RoundToInt(p.x), y = Mathf.RoundToInt(p.y);
            t.P(x, y - 1, Contorno);
            t.P(x, y, cor[0]);
            t.P(x, y + 1, i % 4 < 2 ? cor[2] : cor[0]);
        }
    }

    private static void DesenharLanternas(Tela t, int x0, int x1, int y1)
    {
        foreach (int x in new[] { x0 + 2, x1 - 6 })
        {
            int topo = y1 + 2;
            t.LinhaV(x + 2, topo - 3, 3, Contorno);
            t.Ret(x, topo - 11, 5, 8, Lanterna);
            t.Ret(x - 1, topo - 9, 7, 4, Lanterna);
            t.LinhaV(x + 1, topo - 10, 6, LanternaLuz);
            t.LinhaH(x, topo - 3, 5, Ouro);
            t.LinhaH(x, topo - 12, 5, Ouro);
            t.P(x + 2, topo - 13, Ouro);
            t.P(x + 2, topo - 14, Lanterna);
        }
    }

    // Toldo listrado de comércio, dos dois lados da porta: pano saindo da
    // parede em direção à rua, com barra recortada e sombra na fachada.
    private static void DesenharToldo(Tela t, int x0, int x1, int y1, int portaX0, int portaX1)
    {
        Color32 listraA = C(196, 52, 42), listraB = C(240, 226, 196), sombra = C(150, 136, 112);
        int topo = y1 - 3, altura = 13;
        foreach (var (a, b) in new[] { (x0 + 3, portaX0 - 3), (portaX1 + 3, x1 - 3) })
        {
            for (int x = a; x <= b; x++)
            {
                bool vermelha = ((x - a) / 5) % 2 == 0;
                for (int i = 0; i < altura; i++)
                {
                    Color32 cor = vermelha ? listraA : listraB;
                    if (i > altura - 4) cor = Escurecer(cor, 0.82f);
                    t.P(x, topo - i, cor);
                }
                // Barra recortada e a sombra que o pano faz na parede.
                if (((x - a) % 5) < 3) t.P(x, topo - altura, vermelha ? Escurecer(listraA, 0.8f) : Escurecer(listraB, 0.8f));
                t.P(x, topo - altura - 2, sombra);
            }
            t.LinhaH(a, topo + 1, b - a + 1, Madeira[1]);   // ripa de madeira presa na parede
        }
    }

    private static void DesenharPlaca(Tela t, Config c, int x0, int y1)
    {
        int largura = c.PlacaGrande ? 46 : 28, altura = c.PlacaGrande ? 13 : 9;
        int px = x0 + c.Frente / 2 - largura / 2;
        int py = y1 - 12;
        t.Ret(px - 1, py - 1, largura + 2, altura + 2, OuroEscuro);
        t.Ret(px, py, largura, altura, C(40, 30, 28));
        t.Moldura(px, py, largura, altura, Ouro);
        if (c.PlacaGrande) return;   // a placa grande recebe o nome em texto, no jogo
        for (int k = 0; k < 3; k++)
        {
            int cx = px + 5 + k * 8;
            t.LinhaH(cx, py + 6, 5, Ouro);
            t.LinhaV(cx + 2, py + 2, 5, Ouro);
            t.LinhaH(cx, py + 2, 5, Ouro);
            t.P(cx, py + 4, Ouro);
            t.P(cx + 4, py + 4, Ouro);
        }
    }

    // ------------------------------------------------------------------
    // Auxiliares
    // ------------------------------------------------------------------

    private static bool DentroTriangulo(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
    {
        float d1 = Lado(p, a, b), d2 = Lado(p, b, c), d3 = Lado(p, c, a);
        bool negativo = d1 < 0 || d2 < 0 || d3 < 0;
        bool positivo = d1 > 0 || d2 > 0 || d3 > 0;
        return !(negativo && positivo);
    }

    private static float Lado(Vector2 p, Vector2 a, Vector2 b) => (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y);

    private static void Linha(Tela t, Vector2 a, Vector2 b, Color32 cor)
    {
        int passos = Mathf.CeilToInt(Vector2.Distance(a, b));
        for (int i = 0; i <= passos; i++)
        {
            Vector2 p = Vector2.Lerp(a, b, i / (float)passos);
            t.P(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y), cor);
        }
    }

    private static void Contornar(Tela t)
    {
        var copia = (Color32[])t.Px.Clone();
        for (int x = 0; x < t.L; x++)
        {
            for (int y = 0; y < t.A; y++)
            {
                if (copia[y * t.L + x].a > 0) continue;
                bool vizinho =
                    (x > 0 && copia[y * t.L + x - 1].a > 128) || (x < t.L - 1 && copia[y * t.L + x + 1].a > 128) ||
                    (y > 0 && copia[(y - 1) * t.L + x].a > 128) || (y < t.A - 1 && copia[(y + 1) * t.L + x].a > 128);
                if (vizinho) t.P(x, y, Contorno);
            }
        }
    }

    private static Color32 Escurecer(Color32 c, float f) => new Color32((byte)(c.r * f), (byte)(c.g * f), (byte)(c.b * f), c.a);

    private static string Salvar(string nome, Tela t)
    {
        string png = $"{PastaArte}/{nome}.png";
        var tex = new Texture2D(t.L, t.A, TextureFormat.RGBA32, false);
        tex.SetPixels32(t.Px);
        tex.Apply();
        File.WriteAllBytes(png, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(png);
        Importar(png);
        return png;
    }

    // Sprite único, 16 px por unidade, Point, sem compressão, pivô no meio da base.
    private static void Importar(string png)
    {
        var importador = (TextureImporter)AssetImporter.GetAtPath(png);
        importador.textureType = TextureImporterType.Sprite;
        importador.spriteImportMode = SpriteImportMode.Single;
        importador.spritePixelsPerUnit = 16;
        importador.filterMode = FilterMode.Point;
        importador.textureCompression = TextureImporterCompression.Uncompressed;
        importador.mipmapEnabled = false;
        var config = new TextureImporterSettings();
        importador.ReadTextureSettings(config);
        config.spriteAlignment = (int)SpriteAlignment.BottomCenter;
        importador.SetTextureSettings(config);
        importador.SaveAndReimport();
    }

    // Prefab com colisão no corpo (frente + lateral), desde logo acima dos
    // degraus; a porta é um gatilho que alcança a jogadora parada ali.
    private static void CriarPrefab(Config c, string png, int x0, int x1, int y0, int y1)
    {
        float meio = c.L / 2f;
        float esquerda = (x0 - 3 - meio) / 16f;
        float direita = (x1 + c.Dx + 2 - meio) / 16f;
        float baixo = (y0 + 3) / 16f;   // logo acima dos degraus: a jogadora para na frente da casa
        float cima = (y1 + c.Dy) / 16f;
        SalvarPrefab(c.Nome, png, esquerda, direita, baixo, cima);
    }

    // Grava o prefab (mesmo caminho = mesmo GUID, então as cenas que usam a casa continuam ligadas a ele).
    private static void SalvarPrefab(string nome, string png, float esquerda, float direita, float baixo, float cima)
    {
        var go = new GameObject(nome);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(png);
        sr.sortingOrder = 5;
        GameObject antiga = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/Houses/House_Hay_1_0.prefab");
        SpriteRenderer srAntigo = antiga != null ? antiga.GetComponent<SpriteRenderer>() : null;
        if (srAntigo != null) sr.sharedMaterial = srAntigo.sharedMaterial;

        var caixa = go.AddComponent<BoxCollider2D>();
        caixa.size = new Vector2(direita - esquerda, cima - baixo);
        caixa.offset = new Vector2((esquerda + direita) / 2f, (baixo + cima) / 2f);

        PrefabUtility.SaveAsPrefabAsset(go, $"{PastaPrefab}/{nome}.prefab");
        Object.DestroyImmediate(go);
    }

    private static Color32 C(byte r, byte g, byte b) => new Color32(r, g, b, 255);

    private class Tela
    {
        public readonly int L, A;
        public readonly Color32[] Px;
        public Tela(int l, int a) { L = l; A = a; Px = new Color32[l * a]; }
        public void P(int x, int y, Color32 c) { if (x >= 0 && y >= 0 && x < L && y < A) Px[y * L + x] = c; }
        public void Ret(int x, int y, int l, int a, Color32 c) { for (int i = x; i < x + l; i++) for (int j = y; j < y + a; j++) P(i, j, c); }
        public void Moldura(int x, int y, int l, int a, Color32 c)
        {
            for (int i = x; i < x + l; i++) { P(i, y, c); P(i, y + a - 1, c); }
            for (int j = y; j < y + a; j++) { P(x, j, c); P(x + l - 1, j, c); }
        }
        public void LinhaH(int x, int y, int l, Color32 c) => Ret(x, y, l, 1, c);
        public void LinhaV(int x, int y, int a, Color32 c) => Ret(x, y, 1, a, c);
    }

    [MenuItem("Ferramentas/Casas Chinesas/Desenhar Casas")]
    public static void MenuDesenhar()
    {
        CriarTodas();
        Debug.Log("[Casas Chinesas] Casas desenhadas em " + PastaArte);
    }

    // Só as 3 casas novas: não redesenha loja e escola nem mexe em cena nenhuma.
    [MenuItem("Ferramentas/Casas Chinesas/Aplicar Casas Novas")]
    public static void MenuAplicarNovas()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Casas novas", "Saia do Play antes (o Unity desfaz as mudanças ao sair).", "Ok");
            return;
        }
        int feitas = AplicarCasasNovas();
        AssetDatabase.SaveAssets();
        Debug.Log($"[Casas Chinesas] {feitas}/{CasasNovas.Length} casas novas aplicadas (fazenda, grande, pequena). As cenas já usam os prefabs novos.");
    }
}
#endif
