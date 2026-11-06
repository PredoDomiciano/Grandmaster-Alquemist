#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using static ArteInteriorChines;

// Mobília da loja do Wang Fu (16 px por unidade, vista 3/4, mesmos pincéis e
// paletas do ArteInteriorChines): balcão com ábaco e balança, armário de
// gavetas de ervas, prateleiras de poções e de minérios, expositor de armas,
// mesa de mercadorias, baú de Pedras Espirituais, cesto de ervas, vaso de
// porcelana, passadeira vermelha e placa de parede.
// PNGs em Assets/Tiles/Art/Interior Chines (prefixo Loja_).
public static class ArteLoja
{
    private static readonly Color32[] Porcelana = { C(40, 62, 120), C(70, 100, 168), C(170, 188, 216), C(226, 232, 238), C(250, 252, 252) };
    private static readonly Color32[] Ametista = { C(62, 34, 100), C(98, 58, 150), C(140, 96, 196), C(182, 146, 226), C(226, 204, 248) };
    private static readonly Color32[] Rubi = { C(96, 16, 30), C(150, 28, 44), C(204, 52, 64), C(236, 104, 104), C(255, 176, 168) };
    private static readonly Color32[] Erva = { C(34, 70, 36), C(52, 104, 48), C(82, 140, 62), C(120, 172, 80), C(170, 206, 110) };

    public static void CriarTudo()
    {
        Directory.CreateDirectory(Pasta);
        Salvar("Loja_Balcao", Balcao());
        Salvar("Loja_Armario_Ervas", ArmarioErvas());
        Salvar("Loja_Prateleira_Pocoes", PrateleiraPocoes());
        Salvar("Loja_Prateleira_Minerios", PrateleiraMinerios());
        Salvar("Loja_Expositor_Armas", ExpositorArmas());
        Salvar("Loja_Mesa_Mercadorias", MesaMercadorias());
        Salvar("Loja_Bau_Pedras", BauPedras());
        Salvar("Loja_Cesto_Ervas", CestoErvas());
        Salvar("Loja_Vaso_Porcelana", VasoPorcelana());
        Salvar("Loja_Passadeira", Passadeira());
        Salvar("Loja_Placa_Parede", PlacaParede());
        AssetDatabase.SaveAssets();
    }

    // Balcão comprido de madeira com painéis de laca; em cima, ábaco, Pedras
    // Espirituais empilhadas, livro de contas e balança de bronze.
    private static Tela Balcao()
    {
        const int L = 128, A = 52;
        var t = new Tela(L, A);
        SombraChao(t, 2, 0, 122, 2);
        Bloco(t, 2, 2, 116, 22, 6, 10, Madeira, 2);

        // Painéis da frente.
        for (int i = 0; i < 6; i++)
        {
            int px = 7 + i * 19;
            t.Ret(px, 5, 15, 15, Laca[1]);
            t.Ret(px + 1, 6, 13, 13, Laca[2]);
            t.LinhaH(px + 1, 18, 13, Laca[3]);
            t.Moldura(px, 5, 15, 15, OuroEscuro);
            t.P(px + 7, 12, Ouro); t.P(px + 6, 11, Ouro); t.P(px + 8, 11, Ouro); t.P(px + 7, 10, Ouro);
        }
        t.LinhaH(2, 23, 116, Madeira[4]);

        // Ábaco.
        Bloco(t, 14, 26, 24, 13, 1, 1, Madeira, 1);
        t.Ret(16, 28, 20, 9, Madeira[0]);
        for (int linha = 0; linha < 3; linha++)
        {
            t.LinhaH(16, 29 + linha * 3, 20, Bronze[3]);
            for (int b = 0; b < 6; b++)
            {
                int bx = 17 + b * 3 + (linha % 2);
                t.P(bx, 29 + linha * 3, b % 2 == 0 ? Laca[3] : Jade[3]);
                t.P(bx + 1, 29 + linha * 3, b % 2 == 0 ? Laca[2] : Jade[2]);
            }
        }

        // Pedras Espirituais em pilha.
        foreach (var (x, y) in new[] { (54, 28), (61, 28), (68, 28), (58, 32), (65, 32), (61, 36) })
        {
            Esfera(t, x, y, 4, 3, Jade);
            t.P(x - 1, y + 1, C(235, 255, 244));
        }

        // Livro de contas aberto.
        Bloco(t, 80, 27, 14, 3, 2, 3, PapelV, 3);
        t.LinhaV(87, 28, 5, PapelV[1]);
        for (int i = 0; i < 3; i++) { t.LinhaH(82, 31 + i, 4, Tinta); t.LinhaH(89, 31 + i, 4, Tinta); }

        // Balança de bronze.
        t.Ret(107, 26, 7, 2, Bronze[1]);
        t.LinhaV(110, 27, 18, Bronze[2]);
        t.LinhaV(111, 27, 18, Bronze[1]);
        t.LinhaH(100, 44, 22, Bronze[3]);
        t.P(110, 46, Ouro); t.P(111, 46, Ouro);
        foreach (int x in new[] { 101, 120 })
        {
            t.LinhaV(x, 37, 7, Bronze[0]);
            t.Ret(x - 4, 36, 9, 2, Bronze[3]);
            t.LinhaH(x - 3, 35, 7, Bronze[1]);
        }
        ContornarCor(t);
        return t;
    }

    // Armário de boticário: dezenas de gavetinhas com etiqueta e puxador, com
    // cornija de laca. É o que mais lembra uma loja chinesa de ervas.
    private static Tela ArmarioErvas()
    {
        const int L = 100, A = 66;
        var t = new Tela(L, A);
        SombraChao(t, 2, 0, 96, 2);
        Bloco(t, 2, 2, 90, 50, 5, 5, Madeira, 1);

        for (int c = 0; c < 8; c++)
        {
            for (int l = 0; l < 4; l++)
            {
                int x = 5 + c * 11, y = 5 + l * 11 + 2;
                t.Ret(x, y, 10, 10, Madeira[(c + l) % 3 == 0 ? 3 : 2]);
                t.LinhaH(x, y + 9, 10, Madeira[4]);
                t.LinhaV(x + 9, y, 10, Madeira[0]);
                t.LinhaH(x, y, 10, Madeira[0]);
                t.Ret(x + 2, y + 5, 6, 3, PapelV[3]);                 // etiqueta
                t.LinhaH(x + 3, y + 6, 4, Tinta);
                t.P(x + 4, y + 3, Bronze[4]); t.P(x + 5, y + 3, Bronze[3]);   // puxador
                t.P(x + 4, y + 2, Bronze[1]); t.P(x + 5, y + 2, Bronze[1]);
            }
        }

        // Cornija de laca com friso dourado.
        Bloco(t, 0, 52, 94, 4, 6, 4, Laca, 2);
        t.LinhaH(0, 52, 94, Ouro);
        ContornarCor(t);
        return t;
    }

    // Prateleira aberta: dois montantes, três tábuas e o que estiver nelas.
    private static void Estante(Tela t, int l, int a)
    {
        SombraChao(t, 2, 0, l - 2, 2);
        Bloco(t, 2, 2, l - 8, a - 8, 4, 4, Madeira, 0);       // fundo escuro
        t.Ret(2, 2, 3, a - 6, Madeira[3]);
        t.LinhaV(2, 2, a - 6, Madeira[4]);
        t.Ret(l - 9, 2, 3, a - 6, Madeira[2]);
        foreach (int y in new[] { 3, 3 + (a - 8) / 3, 3 + 2 * (a - 8) / 3, a - 6 })
        {
            t.Ret(2, y, l - 6, 2, Madeira[3]);
            t.LinhaH(2, y + 1, l - 6, Madeira[4]);
        }
    }

    private static void Frasco(Tela t, int x, int y, Color32[] cor)
    {
        Esfera(t, x, y + 4, 4, 4, cor);
        t.Ret(x - 1, y + 7, 3, 3, cor[3]);
        t.Ret(x - 1, y + 10, 3, 1, Barro[3]);
        t.P(x - 2, y + 5, C(255, 255, 255));
    }

    // Cabaça de remédio: duas bolas e uma fita vermelha.
    private static void Cabaca(Tela t, int x, int y)
    {
        Esfera(t, x, y + 3, 4, 3, Bronze);
        Esfera(t, x, y + 8, 3, 2, Bronze);
        t.LinhaH(x - 2, y + 6, 5, Laca[3]);
        t.P(x, y + 11, Madeira[1]);
    }

    private static Tela PrateleiraPocoes()
    {
        const int L = 64, A = 60;
        var t = new Tela(L, A);
        Estante(t, L, A);
        int s1 = 5, s2 = 5 + (A - 8) / 3, s3 = 5 + 2 * (A - 8) / 3;
        Frasco(t, 12, s1, Rubi); Frasco(t, 23, s1, Jade); Cabaca(t, 34, s1); Frasco(t, 45, s1, Seda);
        Cabaca(t, 12, s2); Frasco(t, 23, s2, Ametista); Frasco(t, 34, s2, Rubi); Frasco(t, 45, s2, Bronze);
        Frasco(t, 12, s3, Seda); Frasco(t, 23, s3, Rubi); Frasco(t, 34, s3, Jade); Cabaca(t, 45, s3);
        ContornarCor(t);
        return t;
    }

    private static void Cristal(Tela t, int x, int y, int altura, Color32[] cor)
    {
        for (int i = 0; i < altura; i++)
        {
            int meia = i < altura - 3 ? 2 : altura - i - 1;
            for (int d = -meia; d <= meia; d++) t.P(x + d, y + i, cor[d < 0 ? 4 : d == 0 ? 3 : 1]);
        }
    }

    private static Tela PrateleiraMinerios()
    {
        const int L = 64, A = 60;
        var t = new Tela(L, A);
        Estante(t, L, A);
        int s1 = 5, s2 = 5 + (A - 8) / 3, s3 = 5 + 2 * (A - 8) / 3;

        // Embaixo, pedras e carvão; no meio, jade; em cima, cristais.
        Esfera(t, 14, s1 + 4, 7, 4, Ferro); Esfera(t, 28, s1 + 4, 6, 4, Barro); Esfera(t, 43, s1 + 4, 7, 4, Ferro);
        Esfera(t, 13, s2 + 4, 6, 4, Jade); Esfera(t, 27, s2 + 5, 7, 5, Jade); Esfera(t, 43, s2 + 4, 6, 4, Seda);
        Cristal(t, 13, s3, 13, Ametista); Cristal(t, 20, s3, 9, Ametista);
        Cristal(t, 33, s3, 12, Rubi); Cristal(t, 44, s3, 13, Seda); Cristal(t, 38, s3, 8, Seda);
        ContornarCor(t);
        return t;
    }

    // Suporte de armas: duas traves com lança, alabarda e espadas com borla vermelha.
    private static Tela ExpositorArmas()
    {
        const int L = 64, A = 64;
        var t = new Tela(L, A);
        SombraChao(t, 4, 0, 58, 2);
        Bloco(t, 4, 2, 52, 4, 3, 3, Madeira, 2);          // base
        foreach (int x in new[] { 7, 50 }) Coluna(t, x, 5, 44, Madeira, -1);
        t.Ret(5, 44, 50, 3, Madeira[3]);
        t.LinhaH(5, 46, 50, Madeira[4]);
        t.Ret(5, 22, 50, 2, Madeira[2]);

        // Lança.
        t.LinhaV(16, 7, 48, Madeira[3]);
        t.LinhaV(17, 7, 48, Madeira[1]);
        for (int i = 0; i < 7; i++) { int m = i < 4 ? 2 : 6 - i; t.Ret(17 - m, 55 + i, m * 2 + 1, 1, Ferro[i < 3 ? 3 : 4]); }
        t.Ret(14, 50, 6, 4, Laca[3]);

        // Duas espadas chinesas (jian).
        foreach (int x in new[] { 28, 39 })
        {
            t.Ret(x, 16, 3, 40, Ferro[3]);
            t.LinhaV(x, 16, 40, Ferro[4]);
            t.LinhaV(x + 2, 16, 40, Ferro[1]);
            t.Ret(x + 1, 55, 1, 2, Ferro[4]);
            t.Ret(x - 3, 13, 9, 3, Bronze[3]);               // guarda
            t.Ret(x, 7, 3, 6, Madeira[1]);                   // cabo
            t.Ret(x - 1, 5, 5, 2, Bronze[2]);
            t.LinhaV(x + 1, 3, 3, Laca[3]);                  // borla
        }
        ContornarCor(t);
        return t;
    }

    // Mesa com pano vermelho, pergaminhos e estatuetas de jade.
    private static Tela MesaMercadorias()
    {
        const int L = 64, A = 44;
        var t = new Tela(L, A);
        SombraChao(t, 3, 0, 60, 2);
        Bloco(t, 4, 2, 52, 16, 4, 8, Laca, 2);
        for (int x = 6; x < 56; x += 6) t.LinhaV(x, 3, 13, Laca[1]);          // dobras do pano
        t.LinhaH(4, 7, 52, Ouro);
        t.LinhaH(4, 17, 52, Laca[4]);

        // Pergaminhos enrolados.
        foreach (int y in new[] { 20, 23 })
        {
            t.Ret(10, y, 16, 3, PapelV[3]);
            t.LinhaH(10, y + 2, 16, PapelV[4]);
            t.Ret(16, y, 3, 3, Laca[3]);
        }
        // Estatueta de jade e vasinho.
        Esfera(t, 38, 24, 4, 3, Jade);
        Esfera(t, 38, 29, 3, 3, Jade);
        t.P(37, 30, Jade[4]);
        Esfera(t, 50, 24, 4, 4, Porcelana);
        t.LinhaH(47, 24, 7, Porcelana[1]);
        ContornarCor(t);
        return t;
    }

    // Baú aberto cheio de Pedras Espirituais.
    private static Tela BauPedras()
    {
        const int L = 44, A = 44;
        var t = new Tela(L, A);
        SombraChao(t, 2, 0, 42, 2);

        // Tampa levantada, atrás das pedras.
        Bloco(t, 6, 22, 30, 16, 3, 2, Madeira, 2);
        t.Moldura(6, 22, 30, 16, Bronze[3]);
        t.LinhaH(9, 30, 24, Bronze[2]);

        Bloco(t, 4, 2, 34, 14, 3, 6, Laca, 2);
        t.Ret(4, 15, 34, 1, Bronze[4]);
        foreach (int x in new[] { 4, 37 }) t.LinhaV(x, 2, 14, Bronze[3]);
        t.Ret(19, 8, 5, 5, Bronze[3]);
        t.P(21, 10, Tinta);

        foreach (var (x, y) in new[] { (10, 18), (17, 19), (24, 18), (31, 19), (13, 22), (21, 23), (28, 22) })
        {
            Esfera(t, x, y, 4, 3, Jade);
            t.P(x - 1, y + 1, C(235, 255, 244));
        }
        ContornarCor(t);
        return t;
    }

    private static Tela CestoErvas()
    {
        const int L = 32, A = 32;
        var t = new Tela(L, A);
        SombraChao(t, 3, 0, 28, 2);
        foreach (var (x, y, r) in new[] { (11, 18, 6), (20, 19, 6), (15, 22, 6) }) Esfera(t, x, y, r, r - 1, Erva);
        Esfera(t, 15, 12, 12, 8, Barro);
        t.Ret(3, 15, 25, 6, new Color32(0, 0, 0, 0));
        for (int y = 3; y < 15; y++)
            for (int x = 4; x < 27; x++)
                if (t.Pegar(x, y).a > 128 && (x + y) % 4 == 0) t.P(x, y, Barro[1]);     // trançado
        t.LinhaH(4, 14, 23, Barro[4]);
        foreach (var (x, y, r) in new[] { (10, 17, 5), (21, 17, 5), (15, 19, 5) }) Esfera(t, x, y, r, r - 1, Erva);
        ContornarCor(t);
        return t;
    }

    private static Tela VasoPorcelana()
    {
        const int L = 24, A = 40;
        var t = new Tela(L, A);
        SombraChao(t, 3, 0, 20, 2);
        Esfera(t, 12, 17, 9, 14, Porcelana);
        t.Ret(8, 29, 8, 6, Porcelana[3]);
        t.LinhaH(7, 34, 10, Porcelana[4]);
        t.LinhaV(8, 29, 6, Porcelana[4]);
        // Pintura azul de nuvens.
        for (int i = 0; i < 16; i++)
        {
            t.P(5 + i, 20 + (int)(Mathf.Sin(i * 0.9f) * 2f), Porcelana[1]);
            t.P(5 + i, 12 + (int)(Mathf.Cos(i * 0.8f) * 2f), Porcelana[0]);
        }
        ContornarCor(t);
        return t;
    }

    // Passadeira vermelha da porta até o balcão (no chão, sem volume).
    private static Tela Passadeira()
    {
        const int L = 56, A = 88;
        var t = new Tela(L, A);
        t.Ret(0, 0, L, A, Laca[1]);
        t.Ret(3, 3, L - 6, A - 6, Laca[2]);
        t.Moldura(4, 4, L - 8, A - 8, Ouro);
        t.Moldura(6, 6, L - 12, A - 12, OuroEscuro);
        for (int y = 14; y < A - 12; y += 16)
        {
            int cx = L / 2;
            for (int i = 0; i < 5; i++)
            {
                t.P(cx - i, y + i, Ouro); t.P(cx + i, y + i, Ouro);
                t.P(cx - i, y + 9 - i, Ouro); t.P(cx + i, y + 9 - i, Ouro);
            }
        }
        return t;
    }

    // Tabuleta de laca para a parede (o nome em caracteres fica só no desenho).
    private static Tela PlacaParede()
    {
        const int L = 56, A = 20;
        var t = new Tela(L, A);
        t.Ret(1, 1, L - 2, A - 2, Laca[1]);
        t.Ret(3, 3, L - 6, A - 6, Laca[2]);
        t.Moldura(2, 2, L - 4, A - 4, Ouro);
        for (int k = 0; k < 3; k++)
        {
            int x = 11 + k * 13;
            t.LinhaH(x, 14, 8, Ouro);
            t.LinhaV(x + 4, 5, 10, Ouro);
            t.LinhaH(x + 1, 9, 6, Ouro);
            t.LinhaH(x, 5, 8, Ouro);
        }
        ContornarCor(t);
        return t;
    }
}
#endif
