#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using static ArteInteriorChines;

// Objetos do salão da escola de artes marciais (16 px por unidade, vista 3/4):
// tatame de treino, estrado do mestre, pintura da espada, suporte com a espada
// do mestre e colunas de laca. Sem letras: a arte é só desenho.
public static class ArteSalaoEscola
{
    private static readonly Color32[] Palha = { C(120, 112, 66), C(150, 142, 86), C(176, 168, 108), C(198, 190, 130), C(216, 210, 156) };
    private static readonly Color32[] PedraBase = { C(70, 68, 68), C(100, 98, 96), C(130, 126, 122), C(160, 156, 150), C(192, 188, 180) };

    public static void CriarTudo()
    {
        Salvar("Escola_Tatame", Tatame());
        Salvar("Escola_Estrado", Estrado());
        Salvar("Escola_Painel_Espada", PainelEspada());
        Salvar("Escola_Suporte_Espada", SuporteEspada());
        Salvar("Escola_Coluna", ColunaSalao());
        AssetDatabase.SaveAssets();
    }

    // Área de treino: esteiras trançadas, barra de laca e, no meio, duas
    // espadas cruzadas num círculo.
    private static Tela Tatame()
    {
        const int L = 160, A = 112;
        var t = new Tela(L, A);
        for (int x = 0; x < L; x++)
        {
            for (int y = 0; y < A; y++)
            {
                int tom = y % 2 == 0 ? 2 : 3;
                if ((x / 3 + y) % 7 == 0) tom = 1;
                t.P(x, y, Palha[tom]);
            }
        }
        for (int x = 40; x < L; x += 40) { t.LinhaV(x, 0, A, Palha[0]); t.LinhaV(x + 1, 0, A, Palha[4]); }
        t.LinhaH(0, 56, L, Palha[0]);
        t.LinhaH(0, 57, L, Palha[4]);

        for (int i = 0; i < 6; i++) t.Moldura(i, i, L - i * 2, A - i * 2, Laca[i < 2 ? 1 : 2]);
        t.Moldura(6, 6, L - 12, A - 12, Ouro);
        foreach (int x in new[] { 3, L - 9 })
            foreach (int y in new[] { 3, A - 9 })
                t.Ret(x, y, 6, 6, Ouro);

        // Emblema.
        int cx = L / 2, cy = A / 2;
        for (float a = 0f; a < Mathf.PI * 2f; a += 0.02f)
        {
            t.P(cx + Mathf.RoundToInt(Mathf.Cos(a) * 26f), cy + Mathf.RoundToInt(Mathf.Sin(a) * 20f), Laca[2]);
            t.P(cx + Mathf.RoundToInt(Mathf.Cos(a) * 25f), cy + Mathf.RoundToInt(Mathf.Sin(a) * 19f), Laca[1]);
        }
        foreach (int lado in new[] { -1, 1 })
        {
            for (int s = -16; s <= 16; s++)
            {
                int x = cx + lado * s, y = cy + s * 3 / 4;
                t.P(x, y, Laca[1]); t.P(x, y + 1, Laca[2]);
                if (s == -9) t.Ret(x - 2, y - 1, 5, 2, Laca[0]);
            }
        }
        return t;
    }

    // Estrado baixo do mestre, de tábuas, com um tapete vermelho em cima.
    private static Tela Estrado()
    {
        var t = new Tela(104, 44);
        SombraChao(t, 2, 0, 103, 3);
        Bloco(t, 2, 2, 94, 7, 6, 30, Madeira, 2);
        for (int y = 12; y < 38; y += 5)
        {
            int dx = (y - 9) * 6 / 30;
            t.LinhaH(2 + dx, y, 94, Madeira[2]);
        }
        for (int x = 6; x < 92; x += 14) t.Ret(x, 4, 2, 3, Madeira[0]);

        // Tapete.
        for (int y = 11; y < 37; y++)
        {
            int dx = (y - 9) * 6 / 30;
            t.Ret(26 + dx, y, 46, 1, y == 11 || y == 36 ? Ouro : Laca[y % 4 == 0 ? 3 : 2]);
            t.P(26 + dx, y, Ouro); t.P(71 + dx, y, Ouro);
        }
        ContornarCor(t);
        return t;
    }

    // Rolo pendurado na parede: montanhas em tinta e uma espada de pé.
    private static Tela PainelEspada()
    {
        var t = new Tela(40, 46);
        Bloco(t, 3, 3, 34, 41, 0, 0, Seda, 1);
        t.Ret(6, 6, 28, 35, PapelV[3]);
        t.Moldura(6, 6, 28, 35, PapelV[0]);

        // Montanhas ao fundo.
        for (int x = 7; x < 33; x++)
        {
            int alt = 6 + Mathf.Abs((x * 7) % 20 - 10) / 2 + (x > 20 ? 3 : 0);
            for (int y = 7; y < 7 + alt; y++) t.P(x, y, y > 7 + alt - 3 ? PapelV[0] : PapelV[1]);
        }

        // Espada reta (jian) de ponta para baixo.
        for (int y = 12; y <= 34; y++)
        {
            t.P(19, y, Tinta); t.P(20, y, C(90, 90, 100));
        }
        t.P(19, 11, Tinta);
        t.Ret(15, 33, 10, 2, Tinta);
        t.Ret(19, 35, 2, 4, Laca[1]);
        t.Ret(18, 39, 4, 1, Tinta);

        // Sinete vermelho no canto.
        t.Ret(27, 9, 4, 4, Laca[2]);
        t.P(28, 10, PapelV[3]);

        // Rolos de cima e de baixo, e o cordão.
        foreach (int y in new[] { 1, 42 })
        {
            t.Ret(1, y, 38, 3, Madeira[2]);
            t.LinhaH(1, y + 2, 38, Madeira[4]);
            t.LinhaH(1, y, 38, Madeira[0]);
            t.Ret(0, y, 2, 3, Ouro); t.Ret(38, y, 2, 3, Ouro);
        }
        ContornarCor(t);
        return t;
    }

    // Suporte de laca com a espada do mestre deitada na bainha.
    private static Tela SuporteEspada()
    {
        var t = new Tela(52, 34);
        SombraChao(t, 2, 0, 51, 2);
        Bloco(t, 2, 2, 44, 5, 3, 6, Laca, 2);
        foreach (int x in new[] { 10, 36 })
        {
            Bloco(t, x, 9, 4, 14, 1, 1, Laca, 2);
            t.Ret(x - 1, 22, 6, 2, Ouro);
        }
        t.LinhaH(5, 4, 38, Ouro);

        // Bainha, guarda e empunhadura.
        t.Ret(4, 24, 30, 3, Madeira[1]);
        t.LinhaH(4, 26, 30, Madeira[3]);
        t.Ret(4, 24, 3, 3, Ouro);
        t.Ret(20, 24, 2, 3, Ouro);
        t.Ret(34, 22, 2, 7, Bronze[3]);
        t.Ret(36, 24, 11, 3, Laca[1]);
        for (int x = 37; x < 47; x += 2) t.P(x, 25, Ouro);
        t.Ret(47, 23, 3, 5, Bronze[3]);
        t.P(50, 25, Jade[3]);
        ContornarCor(t);
        return t;
    }

    // Coluna redonda de laca sobre base de pedra.
    private static Tela ColunaSalao()
    {
        var t = new Tela(20, 80);
        SombraChao(t, 1, 0, 19, 2);
        Bloco(t, 2, 1, 14, 4, 2, 3, PedraBase, 2);
        for (int y = 7; y < 74; y++)
        {
            for (int x = 4; x <= 15; x++)
            {
                float k = (x - 4) / 11f;
                int tom = k < 0.15f ? 2 : k < 0.45f ? 4 : k < 0.75f ? 2 : 1;
                t.P(x, y, Laca[tom]);
            }
        }
        foreach (int y in new[] { 7, 8, 72, 73 }) t.LinhaH(4, y, 12, Ouro);
        t.Ret(2, 74, 16, 3, Madeira[2]);
        t.LinhaH(2, 76, 16, Madeira[4]);
        ContornarCor(t);
        return t;
    }
}
#endif
