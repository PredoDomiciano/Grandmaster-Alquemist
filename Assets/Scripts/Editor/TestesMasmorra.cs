#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

// Rotina de testes automatizados do gerador de masmorras (metodologia do TG):
// 1) Comparação: cada técnica gera 1.000 andares com seeds distintas.
// 2) Validação final: a técnica adotada gera 1.000 novos andares variando a
//    profundidade de 1 a 100 (10 seeds por andar).
// Os resultados vão para a pasta TestesMasmorra/ na raiz do projeto, em CSV
// com ";" e vírgula decimal (abre direto no Excel em português).
public static class TestesMasmorra
{
    private const int Geracoes = 1000;
    private const int AndarDaComparacao = 50; // profundidade fixa para comparar as técnicas
    private static readonly CultureInfo Br = new CultureInfo("pt-BR");

    [MenuItem("Ferramentas/Masmorra/1 - Comparar Técnicas (1000 seeds cada)")]
    public static void CompararTecnicas()
    {
        string pasta = CriarPastaResultados();
        var resumo = new StringBuilder();
        resumo.AppendLine(CabecalhoResumo());

        try
        {
            IGeradorMasmorra[] tecnicas = GeradoresMasmorra.Todos();
            for (int t = 0; t < tecnicas.Length; t++)
            {
                var linhas = new List<LinhaTeste>();
                long memoriaAntes = GC.GetTotalMemory(true);

                for (int i = 0; i < Geracoes; i++)
                {
                    if (i % 25 == 0 && EditorUtility.DisplayCancelableProgressBar(
                            "Comparando técnicas", $"{tecnicas[t].Nome}: {i}/{Geracoes}",
                            (t + i / (float)Geracoes) / tecnicas.Length))
                    {
                        return;
                    }

                    int seed = SeedDoTeste(i, 0);
                    ResultadoGeracao r = ConstrutorAndar.Gerar(tecnicas[t], seed, AndarDaComparacao);
                    linhas.Add(new LinhaTeste(tecnicas[t].Nome, seed, AndarDaComparacao, r));
                }

                long memoriaDepois = GC.GetTotalMemory(true);
                SalvarCsv(Path.Combine(pasta, $"comparacao_{tecnicas[t].Nome}.csv"), linhas);
                resumo.AppendLine(LinhaResumo(tecnicas[t].Nome, linhas, memoriaDepois - memoriaAntes));
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }

        File.WriteAllText(Path.Combine(pasta, "resumo_comparacao.csv"), resumo.ToString(), Encoding.UTF8);
        File.WriteAllText(Path.Combine(pasta, "equipamento.txt"), Equipamento(), Encoding.UTF8);
        ExportarImagens(pasta);

        Debug.Log($"[Masmorra] Comparação concluída. Resultados em: {pasta}");
        EditorUtility.RevealInFinder(Path.Combine(pasta, "resumo_comparacao.csv"));
    }

    [MenuItem("Ferramentas/Masmorra/2 - Validação Final (1000 andares, profundidade 1-100)")]
    public static void ValidacaoFinal()
    {
        string pasta = CriarPastaResultados();
        IGeradorMasmorra gerador = GeradoresMasmorra.Padrao();
        var linhas = new List<LinhaTeste>();
        long memoriaAntes = GC.GetTotalMemory(true);

        try
        {
            for (int i = 0; i < Geracoes; i++)
            {
                if (i % 25 == 0 && EditorUtility.DisplayCancelableProgressBar(
                        "Validação final", $"{gerador.Nome}: {i}/{Geracoes}", i / (float)Geracoes))
                {
                    return;
                }

                int andar = 1 + i % ParametrosAndar.AndarMaximo;
                int seed = SeedDoTeste(i, 1); // seeds diferentes das usadas na comparação
                ResultadoGeracao r = ConstrutorAndar.Gerar(gerador, seed, andar);
                linhas.Add(new LinhaTeste(gerador.Nome, seed, andar, r));
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }

        long memoriaDepois = GC.GetTotalMemory(true);
        SalvarCsv(Path.Combine(pasta, "validacao_final.csv"), linhas);

        var resumo = new StringBuilder();
        resumo.AppendLine(CabecalhoResumo());
        resumo.AppendLine(LinhaResumo(gerador.Nome, linhas, memoriaDepois - memoriaAntes));
        File.WriteAllText(Path.Combine(pasta, "resumo_validacao.csv"), resumo.ToString(), Encoding.UTF8);
        File.WriteAllText(Path.Combine(pasta, "equipamento.txt"), Equipamento(), Encoding.UTF8);

        int invalidos = linhas.FindAll(l => !l.Resultado.Valido).Count;
        Debug.Log($"[Masmorra] Validação final concluída: {Geracoes - invalidos}/{Geracoes} válidos. Resultados em: {pasta}");
        EditorUtility.RevealInFinder(Path.Combine(pasta, "resumo_validacao.csv"));
    }

    [MenuItem("Ferramentas/Masmorra/3 - Exportar Imagens dos Mapas (figuras)")]
    public static void MenuExportarImagens()
    {
        string pasta = CriarPastaResultados();
        ExportarImagens(pasta);
        EditorUtility.RevealInFinder(pasta);
    }

    // ------------------------------------------------------------------

    private class LinhaTeste
    {
        public readonly string Tecnica;
        public readonly int Seed;
        public readonly int Andar;
        public readonly ResultadoGeracao Resultado;

        public LinhaTeste(string tecnica, int seed, int andar, ResultadoGeracao resultado)
        {
            Tecnica = tecnica;
            Seed = seed;
            Andar = andar;
            Resultado = resultado;
        }
    }

    private static int SeedDoTeste(int indice, int lote)
    {
        return ConstrutorAndar.SeedDoAndar(20261101 + lote * 7777, indice);
    }

    private static void SalvarCsv(string caminho, List<LinhaTeste> linhas)
    {
        var sb = new StringBuilder();
        sb.AppendLine("tecnica;seed;andar;largura;altura;valido_primeira;tentativas;valido_final;motivo_invalido;" +
                      "tempo_ms;area;area_pct;regioes;maior_regiao_pct;distancia_entrada_saida;becos;" +
                      "gargalos_caminho;maior_espaco_aberto;conforme;minerios;inimigos;baus;luzes");

        foreach (LinhaTeste l in linhas)
        {
            ResultadoGeracao r = l.Resultado;
            MetricasMapa m = r.Metricas;
            MapaMasmorra mapa = r.Mapa;

            sb.Append(l.Tecnica).Append(';')
              .Append(l.Seed).Append(';')
              .Append(l.Andar).Append(';')
              .Append(mapa.Largura).Append(';')
              .Append(mapa.Altura).Append(';')
              .Append(r.ValidoNaPrimeira ? 1 : 0).Append(';')
              .Append(r.Tentativas).Append(';')
              .Append(r.Valido ? 1 : 0).Append(';')
              .Append(m.MotivoInvalido).Append(';')
              .Append(r.TempoMs.ToString("0.000", Br)).Append(';')
              .Append(m.Area).Append(';')
              .Append(m.AreaPct.ToString("0.0000", Br)).Append(';')
              .Append(m.Regioes).Append(';')
              .Append(m.MaiorRegiaoPct.ToString("0.0000", Br)).Append(';')
              .Append(m.Distancia).Append(';')
              .Append(m.Becos).Append(';')
              .Append(m.GargalosNoCaminho).Append(';')
              .Append(m.MaiorEspacoAberto).Append(';')
              .Append(m.Conforme ? 1 : 0).Append(';')
              .Append(mapa.Minerios.Count).Append(';')
              .Append(mapa.Inimigos.Count).Append(';')
              .Append(mapa.Baus.Count).Append(';')
              .Append(mapa.Luzes.Count).AppendLine();
        }

        File.WriteAllText(caminho, sb.ToString(), Encoding.UTF8);
    }

    private static string CabecalhoResumo()
    {
        return "tecnica;geracoes;validos_primeira_pct;validos_final_pct;tentativas_media;tentativas_max;" +
               "tempo_medio_ms;tempo_max_ms;tempo_desvio_ms;" +
               "area_media;area_desvio;area_cv_pct;" +
               "distancia_media;distancia_desvio;distancia_cv_pct;" +
               "becos_media;becos_desvio;becos_cv_pct;" +
               "conformes_pct;com_area_combate_pct;com_bifurcacao_pct;sem_largura_unica_pct;" +
               "minerios_media;inimigos_media;baus_media;memoria_delta_kb;seeds_invalidas";
    }

    private static string LinhaResumo(string tecnica, List<LinhaTeste> linhas, long deltaMemoria)
    {
        int n = linhas.Count;
        var tempos = new List<double>();
        var areas = new List<double>();
        var distancias = new List<double>();
        var becos = new List<double>();
        var minerios = new List<double>();
        var inimigos = new List<double>();
        var baus = new List<double>();
        int validosPrimeira = 0, validosFinal = 0, tentativasMax = 0, conformes = 0;
        int combate = 0, bifurcacao = 0, semLarguraUnica = 0;
        double somaTentativas = 0;
        var invalidas = new List<string>();

        foreach (LinhaTeste l in linhas)
        {
            ResultadoGeracao r = l.Resultado;
            MetricasMapa m = r.Metricas;

            tempos.Add(r.TempoMs);
            somaTentativas += r.Tentativas;
            tentativasMax = Math.Max(tentativasMax, r.Tentativas);
            if (r.ValidoNaPrimeira) validosPrimeira++;

            if (!r.Valido)
            {
                invalidas.Add(l.Seed.ToString());
                continue;
            }

            // Métricas estruturais só dos mapas válidos (os que vão para o jogo).
            validosFinal++;
            areas.Add(m.Area);
            distancias.Add(m.Distancia);
            becos.Add(m.Becos);
            minerios.Add(r.Mapa.Minerios.Count);
            inimigos.Add(r.Mapa.Inimigos.Count);
            baus.Add(r.Mapa.Baus.Count);
            if (m.Conforme) conformes++;
            if (m.TemAreaDeCombate) combate++;
            if (m.TemBifurcacao) bifurcacao++;
            if (m.SemLarguraUnicaNoCaminho) semLarguraUnica++;
        }

        string Pct(int valor, int total) => (total == 0 ? 0 : 100.0 * valor / total).ToString("0.0", Br);
        string F(double v) => v.ToString("0.000", Br);

        return string.Join(";",
            tecnica, n,
            Pct(validosPrimeira, n), Pct(validosFinal, n),
            F(somaTentativas / n), tentativasMax,
            F(Media(tempos)), F(Max(tempos)), F(Desvio(tempos)),
            F(Media(areas)), F(Desvio(areas)), F(Cv(areas)),
            F(Media(distancias)), F(Desvio(distancias)), F(Cv(distancias)),
            F(Media(becos)), F(Desvio(becos)), F(Cv(becos)),
            Pct(conformes, validosFinal), Pct(combate, validosFinal), Pct(bifurcacao, validosFinal), Pct(semLarguraUnica, validosFinal),
            F(Media(minerios)), F(Media(inimigos)), F(Media(baus)),
            (deltaMemoria / 1024).ToString(Br),
            invalidas.Count == 0 ? "nenhuma" : string.Join(" ", invalidas));
    }

    private static double Media(List<double> v)
    {
        if (v.Count == 0) return 0;
        double s = 0;
        foreach (double x in v) s += x;
        return s / v.Count;
    }

    private static double Max(List<double> v)
    {
        double m = 0;
        foreach (double x in v) m = Math.Max(m, x);
        return m;
    }

    // Desvio padrão populacional.
    private static double Desvio(List<double> v)
    {
        if (v.Count == 0) return 0;
        double media = Media(v);
        double s = 0;
        foreach (double x in v) s += (x - media) * (x - media);
        return Math.Sqrt(s / v.Count);
    }

    // Coeficiente de variação (%): quanto maior, mais diferentes os mapas entre si.
    private static double Cv(List<double> v)
    {
        double media = Media(v);
        return media == 0 ? 0 : 100.0 * Desvio(v) / media;
    }

    private static string Equipamento()
    {
        return $"Data: {DateTime.Now:dd/MM/yyyy HH:mm}\n" +
               $"Unity: {Application.unityVersion}\n" +
               $"Processador: {SystemInfo.processorType} ({SystemInfo.processorCount} núcleos)\n" +
               $"Memória RAM: {SystemInfo.systemMemorySize} MB\n" +
               $"Placa de vídeo: {SystemInfo.graphicsDeviceName}\n" +
               $"Sistema: {SystemInfo.operatingSystem}\n" +
               "Obs.: testes executados no Editor da Unity, em uma única thread.\n";
    }

    private static string CriarPastaResultados()
    {
        string raizProjeto = Directory.GetParent(Application.dataPath).FullName;
        string pasta = Path.Combine(raizProjeto, "TestesMasmorra", DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss"));
        Directory.CreateDirectory(pasta);
        return pasta;
    }

    // ------------------------------------------------------------------
    // Imagens dos mapas para as figuras do documento: mesma seed em cada
    // técnica, e a técnica adotada em três profundidades.
    // ------------------------------------------------------------------

    private static void ExportarImagens(string pasta)
    {
        int seed = SeedDoTeste(7, 0);
        foreach (IGeradorMasmorra g in GeradoresMasmorra.Todos())
        {
            ResultadoGeracao r = ConstrutorAndar.Gerar(g, seed, AndarDaComparacao);
            SalvarPng(r.Mapa, Path.Combine(pasta, $"mapa_{g.Nome}.png"));
        }

        foreach (int andar in new[] { 1, 50, 100 })
        {
            ResultadoGeracao r = ConstrutorAndar.Gerar(GeradoresMasmorra.Padrao(), seed, andar);
            SalvarPng(r.Mapa, Path.Combine(pasta, $"mapa_hibrido_andar{andar:000}.png"));
        }
    }

    private static void SalvarPng(MapaMasmorra mapa, string caminho)
    {
        const int escala = 6;
        var tex = new Texture2D(mapa.Largura * escala, mapa.Altura * escala, TextureFormat.RGB24, false);
        var parede = new Color32(45, 40, 52, 255);
        var chao = new Color32(196, 170, 128, 255);

        for (int x = 0; x < mapa.Largura; x++)
        {
            for (int y = 0; y < mapa.Altura; y++)
            {
                Pintar(tex, x, y, escala, mapa.Chao[x, y] ? chao : parede);
            }
        }

        foreach (Vector2Int c in mapa.Minerios) Pintar(tex, c.x, c.y, escala, new Color32(70, 200, 140, 255));
        foreach (Vector2Int c in mapa.Luzes) Pintar(tex, c.x, c.y, escala, new Color32(255, 230, 120, 255));
        foreach (Vector2Int c in mapa.Inimigos) Pintar(tex, c.x, c.y, escala, new Color32(200, 60, 200, 255));
        foreach (Vector2Int c in mapa.Baus) Pintar(tex, c.x, c.y, escala, new Color32(240, 140, 30, 255));
        if (mapa.EhChao(mapa.Entrada)) PintarGrande(tex, mapa.Entrada, escala, new Color32(40, 120, 255, 255));
        if (mapa.EhChao(mapa.Saida)) PintarGrande(tex, mapa.Saida, escala, new Color32(230, 40, 40, 255));

        tex.Apply();
        File.WriteAllBytes(caminho, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
    }

    private static void Pintar(Texture2D tex, int x, int y, int escala, Color32 cor)
    {
        for (int i = 0; i < escala; i++)
        {
            for (int j = 0; j < escala; j++)
            {
                tex.SetPixel(x * escala + i, y * escala + j, cor);
            }
        }
    }

    private static void PintarGrande(Texture2D tex, Vector2Int c, int escala, Color32 cor)
    {
        for (int dx = -1; dx <= 1; dx++)
        {
            for (int dy = -1; dy <= 1; dy++)
            {
                int x = c.x + dx, y = c.y + dy;
                if (x >= 0 && y >= 0 && x * escala < tex.width && y * escala < tex.height)
                {
                    Pintar(tex, x, y, escala, cor);
                }
            }
        }
    }
}
#endif
