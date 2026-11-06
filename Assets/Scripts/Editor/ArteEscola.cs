#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using static ArteInteriorChines;

// Objetos de exterior da escola de artes marciais (16 px por unidade, vista
// 3/4): pórtico de entrada, muro do jardim, bonecos de treino de madeira,
// tambor, incensário grande (com fumaça animada) e lago de carpas (animado).
// PNGs em Assets/Tiles/Art/Interior Chines (prefixo Escola_).
public static class ArteEscola
{
    private static readonly Color32[] Telha = { C(18, 26, 52), C(30, 44, 84), C(48, 68, 118), C(78, 102, 152), C(128, 152, 196) };
    private static readonly Color32[] Reboco = { C(150, 138, 120), C(178, 166, 146), C(206, 196, 174), C(232, 224, 204), C(246, 240, 226) };
    private static readonly Color32[] Pedra = { C(70, 68, 68), C(100, 98, 96), C(130, 126, 122), C(160, 156, 150), C(192, 188, 180) };
    private static readonly Color32[] Agua = { C(30, 72, 96), C(44, 100, 124), C(66, 134, 152), C(110, 176, 186), C(186, 226, 226) };

    public const int QuadrosLago = 8, QuadrosIncenso = 4;

    public static string Arquivo(string nome) => $"{Pasta}/Escola_{nome}.png";

    public static void CriarTudo()
    {
        Directory.CreateDirectory(Pasta);
        Salvar("Escola_Portico", Portico());
        Salvar("Escola_Muro", Muro());
        Salvar("Escola_Muro_Lateral", MuroLateral());
        Salvar("Escola_Boneco_Treino", BonecoTreino());
        Salvar("Escola_Tambor", Tambor());
        for (int f = 0; f < QuadrosIncenso; f++) Salvar($"Escola_Incensario_{f}", Incensario(f));
        for (int f = 0; f < QuadrosLago; f++) Salvar($"Escola_Lago_{f}", Lago(f));
        AssetDatabase.SaveAssets();
    }

    // Pórtico (paifang): dois pilares de laca, duas vigas, tabuleta no meio e
    // telhado azul com as pontas levantadas. A passagem fica entre os pilares.
    private static Tela Portico()
    {
        const int L = 136, A = 112;
        var t = new Tela(L, A);
        SombraChao(t, 8, 0, 128, 2);

        foreach (int x in new[] { 16, 108 })
        {
            Bloco(t, x - 4, 2, 18, 6, 2, 2, Pedra, 2);        // base de pedra
            Bloco(t, x, 7, 10, 66, 2, 1, Laca, 2);
            t.LinhaV(x + 1, 7, 66, Laca[4]);
            t.LinhaV(x + 8, 7, 66, Laca[1]);
            t.LinhaH(x, 12, 10, Ouro);
            t.LinhaH(x, 66, 10, Ouro);
        }

        Bloco(t, 8, 60, 120, 7, 2, 2, Laca, 2);
        t.LinhaH(8, 62, 120, Ouro);
        Bloco(t, 6, 74, 124, 9, 2, 2, Laca, 3);
        t.LinhaH(6, 78, 124, Ouro);

        // Tabuleta entre as vigas.
        t.Ret(46, 63, 44, 16, OuroEscuro);
        t.Ret(47, 64, 42, 14, C(40, 30, 28));
        t.Moldura(47, 64, 42, 14, Ouro);
        for (int k = 0; k < 3; k++)
        {
            int x = 53 + k * 11;
            t.LinhaH(x, 74, 8, Ouro);
            t.LinhaV(x + 4, 67, 8, Ouro);
            t.LinhaH(x + 1, 70, 6, Ouro);
        }

        // Telhado: faixas de telha, com o beiral subindo nas pontas.
        for (int x = 0; x < L; x++)
        {
            float u = Mathf.Abs(x - L / 2f) / (L / 2f);
            int beiral = 84 + Mathf.RoundToInt(u * u * u * 11f);
            int cume = 104 - Mathf.RoundToInt(u * 8f);
            for (int y = beiral; y <= cume; y++)
            {
                int tom = y - beiral < 2 ? 4 : (x / 5) % 2 == 0 ? 2 : 1;
                if (y > cume - 3) tom = 3;
                t.P(x, y, Telha[tom]);
            }
        }
        for (int x = 28; x < L - 28; x++) { t.P(x, 106, Telha[4]); t.P(x, 105, Telha[3]); }
        Esfera(t, L / 2, 108, 3, 3, Bronze);
        ContornarCor(t);
        return t;
    }

    // Trecho de muro de jardim (4 unidades): base de pedra, reboco branco e
    // cobertura de telhas; os trechos se encaixam lado a lado.
    private static Tela Muro()
    {
        const int L = 64, A = 52;
        var t = new Tela(L, A);
        t.Ret(0, 0, L, 8, Pedra[2]);
        for (int x = 0; x < L; x += 8) t.LinhaV(x, 0, 8, Pedra[0]);
        t.LinhaH(0, 4, L, Pedra[1]);
        t.LinhaH(0, 7, L, Pedra[3]);

        t.Ret(0, 8, L, 30, Reboco[3]);
        t.LinhaH(0, 8, L, Reboco[1]);
        t.LinhaH(0, 9, L, Reboco[2]);

        // Janela de treliça redonda.
        int cx = L / 2, cy = 23;
        Elipse(t, cx, cy, 10, 10, Madeira[1]);
        Elipse(t, cx, cy, 8, 8, Madeira[0]);
        for (int d = -8; d <= 8; d += 4)
        {
            for (int i = -7; i <= 7; i++)
            {
                if (i * i + d * d >= 64) continue;
                t.P(cx + i, cy + d, Madeira[3]);
                t.P(cx + d, cy + i, Madeira[3]);
            }
        }

        // Cobertura: beiral escuro e telhas vistas de cima.
        t.Ret(0, 36, L, 3, Telha[0]);
        for (int y = 39; y < 50; y++)
            for (int x = 0; x < L; x++)
                t.P(x, y, Telha[y >= 47 ? 4 : (x / 4) % 2 == 0 ? 2 : 1]);
        t.LinhaH(0, 50, L, Telha[0]);
        return t;
    }

    // Muro visto de lado (corre para cima na tela): só a cobertura de telhas
    // e a face em sombra. Os trechos se encaixam um em cima do outro.
    private static Tela MuroLateral()
    {
        const int L = 24, A = 64;
        var t = new Tela(L, A);
        for (int y = 0; y < A; y++)
        {
            for (int x = 3; x < 19; x++) t.P(x, y, Telha[x < 6 ? 4 : x > 15 ? 1 : (y / 4) % 2 == 0 ? 3 : 2]);
            t.P(2, y, Telha[0]);
            t.P(19, y, Telha[0]);
            for (int x = 20; x < 24; x++) t.P(x, y, Reboco[1]);
        }
        return t;
    }

    // Boneco de treino de madeira (mook jong): tronco, três braços e base.
    private static Tela BonecoTreino()
    {
        const int L = 36, A = 52;
        var t = new Tela(L, A);
        SombraChao(t, 5, 0, 31, 2);
        Bloco(t, 8, 2, 20, 4, 2, 2, Madeira, 1);
        foreach (int y in new[] { 34, 26 })
        {
            t.Ret(3, y, 30, 3, Madeira[3]);
            t.LinhaH(3, y + 2, 30, Madeira[4]);
        }
        Esfera(t, 18, 26, 7, 22, Madeira);
        t.Ret(16, 18, 4, 3, Madeira[0]);
        t.Ret(12, 16, 12, 2, Madeira[3]);
        foreach (int y in new[] { 14, 30, 40 }) t.LinhaH(12, y, 12, Madeira[1]);
        t.Ret(15, 44, 6, 3, Laca[3]);                 // faixa vermelha amarrada
        t.LinhaV(21, 38, 6, Laca[2]);
        ContornarCor(t);
        return t;
    }

    private static Tela Tambor()
    {
        const int L = 44, A = 52;
        var t = new Tela(L, A);
        SombraChao(t, 4, 0, 40, 2);
        foreach (int x in new[] { 8, 32 })
        {
            t.Ret(x, 2, 4, 30, Madeira[2]);
            t.LinhaV(x, 2, 30, Madeira[4]);
        }
        t.Ret(6, 10, 32, 3, Madeira[3]);
        Esfera(t, 22, 32, 17, 16, Laca);
        Elipse(t, 22, 32, 13, 13, PapelV[1]);
        Esfera(t, 22, 32, 12, 12, PapelV);
        foreach (int d in new[] { -15, 15 }) for (int y = 22; y <= 42; y += 4) t.P(22 + d, y, Ouro);
        ContornarCor(t);
        return t;
    }

    // Incensário de bronze em três pés; a fumaça sobe num fio que ondula.
    private static Tela Incensario(int quadro)
    {
        const int L = 40, A = 68;
        var t = new Tela(L, A);
        SombraChao(t, 5, 0, 35, 2);
        foreach (int x in new[] { 10, 27 }) t.Ret(x, 2, 4, 10, Bronze[1]);
        Esfera(t, 20, 18, 15, 11, Bronze);
        t.Ret(5, 26, 30, 3, Bronze[3]);
        t.LinhaH(5, 28, 30, Bronze[4]);
        foreach (int x in new[] { 2, 36 }) { t.Ret(x, 19, 3, 7, Bronze[2]); }
        t.LinhaH(9, 16, 22, OuroEscuro);
        t.Ret(13, 29, 14, 3, Barro[1]);
        foreach (int x in new[] { 16, 20, 24 }) t.LinhaV(x, 31, 6, Laca[2]);
        ContornarCor(t);

        // Fumaça (sem contorno), translúcida.
        for (int y = 38; y < A - 1; y++)
        {
            float k = (y - 38) / (float)(A - 39);
            int x = 20 + Mathf.RoundToInt(Mathf.Sin(y * 0.28f - quadro * Mathf.PI / 2f) * (1f + k * 4f));
            byte alfa = (byte)(150 * (1f - k));
            t.P(x, y, new Color32(226, 226, 232, alfa));
            if (k > 0.3f) t.P(x + 1, y, new Color32(226, 226, 232, (byte)(alfa / 2)));
        }
        return t;
    }

    // Lago de carpas: margem de pedras, água com reflexos, vitórias-régias e
    // três carpas nadando em círculo (o laço fecha no quadro 8).
    private static Tela Lago(int quadro)
    {
        const int L = 128, A = 80;
        var t = new Tela(L, A);
        const int cx = L / 2, cy = A / 2;
        float fase = quadro * Mathf.PI * 2f / QuadrosLago;

        for (int x = 0; x < L; x++)
            for (int y = 0; y < A; y++)
            {
                float dx = (x - cx) / 58f, dy = (y - cy) / 34f;
                float d = dx * dx + dy * dy;
                if (d > 1f) continue;
                // Mais escuro no fundo; reflexos andando em ondas.
                int tom = d > 0.8f ? 2 : d > 0.4f ? 1 : 0;
                float onda = Mathf.Sin(x * 0.22f + y * 0.5f + fase);
                if (onda > 0.93f) tom = 3;
                t.P(x, y, Agua[tom]);
            }

        // Carpas.
        Color32 laranja = C(240, 130, 50), branca = C(246, 240, 230);
        for (int k = 0; k < 3; k++)
        {
            float a = fase + k * 2.09f;
            float raio = 0.45f + k * 0.14f;
            int px = cx + Mathf.RoundToInt(Mathf.Cos(a) * 58f * raio), py = cy + Mathf.RoundToInt(Mathf.Sin(a) * 34f * raio);
            int sx = Mathf.RoundToInt(-Mathf.Sin(a) * 2f), sy = Mathf.RoundToInt(Mathf.Cos(a) * 2f);
            for (int i = -2; i <= 2; i++)
            {
                Color32 c = i == 2 ? branca : (k == 1 ? branca : laranja);
                t.P(px + sx * i / 2, py + sy * i / 2, c);
                t.P(px + sx * i / 2 + 1, py + sy * i / 2, i % 2 == 0 ? laranja : c);
            }
        }

        // Vitórias-régias.
        foreach (var (x, y) in new[] { (34, 50), (90, 28), (98, 46), (44, 26) })
        {
            Elipse(t, x, y, 5, 3, Jade[2]);
            t.LinhaH(x - 3, y + 1, 5, Jade[3]);
            t.P(x, y, C(250, 190, 210));
        }

        // Margem de pedras em volta.
        var rnd = new System.Random(4);
        for (int i = 0; i < 46; i++)
        {
            float a = i * Mathf.PI * 2f / 46f;
            int x = cx + Mathf.RoundToInt(Mathf.Cos(a) * 60f), y = cy + Mathf.RoundToInt(Mathf.Sin(a) * 36f);
            Esfera(t, x, y, 4 + rnd.Next(3), 3 + rnd.Next(2), Pedra);
        }
        ContornarCor(t);
        return t;
    }
}
#endif
