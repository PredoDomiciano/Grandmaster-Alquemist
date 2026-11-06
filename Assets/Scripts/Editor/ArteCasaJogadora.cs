#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using static ArteInteriorChines;

// Móveis da casa da jogadora (16 px por unidade, vista 3/4): cama de madeira
// simples, criado-mudo e baú de roupas. A cama é vista pelos pés, com a
// cabeceira encostada na parede do fundo, e tem duas partes: a estrutura fica
// atrás da jogadora e a colcha com o pé da cama, na frente (ela entra na cama).
public static class ArteCasaJogadora
{
    private const int CamaL = 56, CamaA = 76;

    private static readonly Color32[] Lencol = { C(176, 166, 150), C(206, 198, 182), C(230, 224, 208), C(244, 240, 228), C(255, 252, 244) };
    private static readonly Color32[] Colcha = { C(36, 62, 110), C(52, 88, 150), C(72, 116, 180), C(108, 150, 206), C(160, 196, 232) };

    public static void CriarTudo()
    {
        Salvar("Cama_Madeira", CamaEstrutura());
        Salvar("Cama_Madeira_Frente", CamaFrente());
        Salvar("Criado_Mudo", CriadoMudo());
        Salvar("Bau_Madeira", Bau());
        AssetDatabase.SaveAssets();
    }

    private static Tela CamaEstrutura()
    {
        var t = new Tela(CamaL, CamaA);
        SombraChao(t, 2, 0, 54, 3);

        // Cabeceira: dois postes com pomo, painel rebaixado e nuvem entalhada.
        Bloco(t, 8, 50, 40, 20, 0, 0, Madeira, 2);
        t.Ret(12, 53, 32, 13, Madeira[1]);
        t.Moldura(12, 53, 32, 13, Madeira[0]);
        t.LinhaH(13, 65, 30, Madeira[3]);
        for (int i = 0; i < 3; i++)
        {
            int x = 18 + i * 8;
            Elipse(t, x, 59, 3, 2, Madeira[3]);
            Elipse(t, x, 58, 3, 2, Madeira[2]);
        }
        t.LinhaH(16, 56, 24, Madeira[3]);
        Bloco(t, 6, 69, 44, 3, 0, 2, Madeira, 3);
        foreach (int x in new[] { 3, 47 })
        {
            Bloco(t, x, 44, 6, 28, 0, 0, Madeira, 2);
            t.LinhaV(x + 1, 45, 26, Madeira[4]);
            t.LinhaV(x + 5, 45, 26, Madeira[1]);
            Esfera(t, x + 3, 73, 2, 2, Madeira);
        }

        // Laterais: tábuas vistas de cima, com a face de dentro na sombra.
        foreach (int x in new[] { 4, 47 })
        {
            t.Ret(x, 10, 5, 36, Madeira[3]);
            t.LinhaV(x, 10, 36, Madeira[4]);
            t.LinhaV(x + 4, 10, 36, Madeira[1]);
        }

        // Colchão: lençol com volume, mais escuro junto à madeira.
        t.Ret(9, 10, 38, 38, Lencol[3]);
        t.LinhaV(9, 10, 38, Lencol[1]);
        t.LinhaV(46, 10, 38, Lencol[1]);
        t.LinhaV(45, 10, 38, Lencol[2]);
        t.LinhaH(9, 47, 38, Lencol[1]);
        for (int y = 40; y < 47; y += 3) t.P(12 + y % 5, y, Lencol[2]);

        // Travesseiro: fofo no meio, com vinco e a sombra que faz no lençol.
        t.Ret(14, 37, 28, 1, Lencol[1]);
        Esfera(t, 22, 42, 9, 5, Lencol);
        Esfera(t, 34, 42, 9, 5, Lencol);
        t.Ret(20, 38, 16, 9, Lencol[4]);
        t.LinhaH(20, 46, 16, Lencol[3]);
        t.LinhaH(20, 38, 16, Lencol[2]);
        t.LinhaV(28, 40, 5, Lencol[2]);

        ContornarCor(t);
        return t;
    }

    private static Tela CamaFrente()
    {
        var t = new Tela(CamaL, CamaA);

        // Pé da cama: baixo, com três painéis e pés torneados.
        foreach (int x in new[] { 4, 47 }) { t.Ret(x, 0, 5, 3, Madeira[0]); t.LinhaV(x, 0, 3, Madeira[1]); }
        Bloco(t, 3, 2, 50, 9, 0, 2, Madeira, 2);
        for (int i = 0; i < 3; i++)
        {
            int x = 8 + i * 14;
            t.Ret(x, 4, 12, 5, Madeira[1]);
            t.Moldura(x, 4, 12, 5, Madeira[0]);
            t.LinhaH(x + 1, 7, 10, Madeira[3]);
        }

        // Colcha: de um tom só, cobrindo as laterais, com poucas dobras finas e
        // uma faixa clara bordada perto do pé.
        for (int x = 6; x <= 49; x++)
        {
            for (int y = 12; y <= 34; y++)
            {
                int tom = x <= 7 ? 3 : x >= 48 ? 1 : 2;
                t.P(x, y, Colcha[tom]);
            }
        }
        foreach (int x in new[] { 15, 28, 40 })
        {
            for (int k = 0; k < 7; k++)
            {
                t.P(x + k / 2, 22 + k, Colcha[1]);
                t.P(x + 1 + k / 2, 22 + k, Colcha[3]);
            }
        }
        t.LinhaH(6, 12, 44, Colcha[0]);
        t.LinhaH(8, 18, 40, Colcha[4]);
        t.LinhaH(8, 16, 40, Colcha[4]);
        for (int x = 10; x < 47; x += 4) t.P(x, 17, Ouro);

        ContornarCor(t);

        // Lençol dobrado por cima da colcha, depois do contorno: assim a colcha
        // não fica com uma linha escura em volta, como se fosse uma caixa.
        t.Ret(5, 35, 46, 4, Lencol[4]);
        t.LinhaH(5, 38, 46, Lencol[3]);
        t.LinhaH(5, 35, 46, Lencol[2]);
        return t;
    }

    // Criado-mudo com gaveta e, em cima, um livro e uma vela acesa.
    private static Tela CriadoMudo()
    {
        var t = new Tela(24, 36);
        SombraChao(t, 1, 0, 23, 2);
        foreach (int x in new[] { 2, 16 }) t.Ret(x, 0, 3, 4, Madeira[0]);
        Bloco(t, 1, 3, 19, 15, 2, 5, Madeira, 2);
        t.Ret(4, 6, 13, 9, Madeira[1]);
        t.Moldura(4, 6, 13, 9, Madeira[0]);
        t.LinhaH(5, 13, 11, Madeira[3]);
        t.Ret(9, 9, 3, 2, Bronze[3]);
        t.P(9, 10, Bronze[4]);

        // Livro de capa azul.
        Bloco(t, 3, 19, 8, 2, 1, 2, Colcha, 2);
        t.LinhaH(3, 19, 8, Lencol[3]);

        // Vela no castiçal de bronze.
        t.Ret(13, 19, 6, 1, Bronze[2]);
        t.Ret(15, 20, 2, 1, Bronze[3]);
        t.Ret(15, 21, 2, 6, Lencol[3]);
        t.LinhaV(16, 21, 6, Lencol[1]);
        ContornarCor(t);
        t.P(15, 27, Madeira[0]);
        t.P(15, 28, Fogo); t.P(16, 28, Fogo);
        t.P(15, 29, FogoAmarelo); t.P(16, 29, Fogo); t.P(15, 30, FogoAmarelo);
        return t;
    }

    // Baú de roupas para o pé da cama, com cintas e fecho de bronze.
    private static Tela Bau()
    {
        var t = new Tela(44, 30);
        SombraChao(t, 1, 0, 43, 2);
        Bloco(t, 2, 2, 36, 14, 3, 0, Madeira, 2);
        for (int x = 3; x < 38; x += 5) t.LinhaV(x, 3, 12, Madeira[1]);
        Bloco(t, 1, 14, 38, 6, 3, 7, Madeira, 3);
        t.LinhaH(1, 14, 38, Madeira[0]);
        foreach (int x in new[] { 8, 30 })
        {
            t.Ret(x, 2, 3, 18, Bronze[1]);
            t.LinhaV(x, 2, 18, Bronze[3]);
            t.Ret(x + 1, 20, 3, 7, Bronze[2]);
        }
        t.Ret(18, 11, 5, 6, Bronze[2]);
        t.Moldura(18, 11, 5, 6, Bronze[0]);
        t.P(20, 13, Bronze[4]);
        ContornarCor(t);
        return t;
    }
}
#endif
