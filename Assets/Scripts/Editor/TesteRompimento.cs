#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;

// Teste automático do rompimento de reino (sem abrir o jogo): confere os assets
// que o Criar Rompimentos montou e roda a lógica do Cultivo, da Fundação, do
// save e dos prêmios da mina. Não mexe no save de verdade: a masmorra usa
// dados falsos só na memória e tudo volta ao normal no fim.
// Menu: Ferramentas/Cultivo/Testar Rompimentos (resultado no Console e em
// Prints/teste_rompimento.txt). Também roda em lote:
//   Unity.exe -batchmode -projectPath . -executeMethod TesteRompimento.RodarEmLote
public static class TesteRompimento
{
    private static readonly StringBuilder relatorio = new StringBuilder();
    private static int falhas, acertos;

    // Gera tudo, testa e fecha o Unity (só para o modo em lote).
    public static void RodarEmLote()
    {
        int codigo = 1;
        try
        {
            ArteInimigos.CriarRompimentos();
            codigo = Rodar() ? 0 : 2;
        }
        catch (System.Exception e)
        {
            Debug.LogError("[Teste Rompimento] Exceção: " + e);
            File.WriteAllText("Prints/teste_rompimento.txt", "EXCEÇÃO\n" + e);
        }
        EditorApplication.Exit(codigo);
    }

    [MenuItem("Ferramentas/Cultivo/Testar Rompimentos")]
    public static void Menu() => Rodar();

    public static bool Rodar()
    {
        relatorio.Clear();
        falhas = acertos = 0;

        TestarAssets();
        TestarMinasEPremios();
        TestarCultivo();

        relatorio.Insert(0, $"Teste do rompimento: {acertos} ok, {falhas} falha(s)\n\n");
        Directory.CreateDirectory("Prints");
        File.WriteAllText("Prints/teste_rompimento.txt", relatorio.ToString());
        if (falhas == 0) Debug.Log(relatorio.ToString());
        else Debug.LogError(relatorio.ToString());
        return falhas == 0;
    }

    private static void Ok(bool condicao, string descricao)
    {
        if (condicao) acertos++; else falhas++;
        relatorio.AppendLine((condicao ? "  ok    " : "  FALHA ") + descricao);
    }

    private static void Secao(string nome) => relatorio.AppendLine("\n== " + nome);

    // ------------------------------------------------------------------

    private static void TestarAssets()
    {
        Secao("Assets da TabelaRompimento");
        TabelaRompimento tabela = Resources.Load<TabelaRompimento>("TabelaRompimento");
        Ok(tabela != null, "Resources/TabelaRompimento existe");
        if (tabela == null) return;
        Ok(tabela.conjuntos != null && tabela.conjuntos.Length == 5, "5 conjuntos (reinos 2 a 6; o 6 fica guardado para o Xiantian)");

        RegistroItens registro = Resources.Load<RegistroItens>("RegistroItens");
        var noRegistro = new HashSet<ItemData>(registro != null ? registro.itens : new ItemData[0]);
        var sementesComCultura = new HashSet<ItemData>();
        if (registro != null)
        {
            foreach (CropData cultura in registro.plantas)
            {
                if (cultura == null) continue;
                var so = new SerializedObject(cultura);
                if (so.FindProperty("seedItem").objectReferenceValue is ItemData semente) sementesComCultura.Add(semente);
            }
        }

        for (int reino = 2; reino <= 6; reino++)
        {
            TabelaRompimento.Conjunto c = tabela.DoReino(reino);
            Ok(c != null, $"Reino {reino}: conjunto existe");
            if (c == null) continue;
            Ok(c.UltimoAndar == (reino - 1) * 20, $"Reino {reino}: guardião no andar {c.UltimoAndar}");
            for (int cat = 0; cat < 4; cat++)
            {
                string onde = $"Reino {reino} {Fundacao.NomeCategoria(cat)}";
                ItemData m = c.minerios[cat], p = c.plantas[cat], s = c.sementes[cat];
                ReceitaPilula r = c.receitas[cat];
                ItemPergaminho g = c.pergaminhos[cat];
                bool tudo = m != null && p != null && s != null && r != null && g != null;
                Ok(tudo, $"{onde}: minério {Nome(m)}, planta {Nome(p)}, semente {Nome(s)}, receita {(r != null ? r.nome : "-")}");
                if (!tudo) continue;

                Ok(noRegistro.Contains(m) && noRegistro.Contains(p) && noRegistro.Contains(s) && noRegistro.Contains(g),
                    $"{onde}: minério, planta, semente e pergaminho no RegistroItens (save)");
                Ok(sementesComCultura.Contains(s), $"{onde}: a semente tem cultura registrada (dá para plantar)");

                Dictionary<ItemData, int> custos = r.Custos();
                int pedido = Fundacao.QuantidadePedida[cat];
                custos.TryGetValue(m, out int qm);
                custos.TryGetValue(p, out int qp);
                Ok(qm == pedido && qp == pedido && custos.Count == 2, $"{onde}: receita gasta {qm} minério + {qp} planta (pedido {pedido})");
                Ok(!r.sempreConhecida && r.reinoDestino == reino && (int)r.categoria == cat, $"{onde}: receita precisa ser aprendida e aponta para o reino certo");
                Ok(r.semExplosao == (cat == 3), $"{onde}: {(cat == 3 ? "não explode" : "pode explodir")}");
                Ok(g.receita == r, $"{onde}: pergaminho ensina a receita certa");

                bool pilulasOk = r.pilulas != null && r.pilulas.Length == 4;
                if (pilulasOk)
                {
                    for (int q = 0; q < 4; q++)
                    {
                        var pil = r.pilulas[q] as ItemPilulaAvanco;
                        pilulasOk &= pil != null && pil.reinoDestino == reino && (int)pil.categoria == cat &&
                                     (int)pil.qualidade == q && pil.icon != null && noRegistro.Contains(pil);
                    }
                }
                Ok(pilulasOk, $"{onde}: 4 pílulas de avanço (qualidades, ícones, registro)");
            }
        }
    }

    private static string Nome(ItemData i) => i != null ? i.itemName : "(faltando)";

    // ------------------------------------------------------------------

    private static void TestarMinasEPremios()
    {
        Secao("Minérios supremos na mina");
        TabelaRompimento tabela = Resources.Load<TabelaRompimento>("TabelaRompimento");
        TabelaMinerios minas = Resources.Load<TabelaMinerios>("TabelaMinerios");
        Ok(minas != null, "Resources/TabelaMinerios existe");
        if (minas == null || tabela == null) return;

        Random.InitState(1234);
        for (int reino = 2; reino <= 6; reino++)
        {
            TabelaRompimento.Conjunto c = tabela.DoReino(reino);
            if (c == null) continue;
            ItemData supremo = c.minerios[3];
            TabelaMinerios.Minerio entrada = null;
            foreach (TabelaMinerios.Minerio mm in minas.FaixaDoAndar(c.UltimoAndar).minerios)
            {
                CollectibleItem coletavel = mm != null && mm.drop != null ? mm.drop.GetComponentInChildren<CollectibleItem>() : null;
                if (coletavel == null) continue;
                var so = new SerializedObject(coletavel);
                if (so.FindProperty("itemData").objectReferenceValue == supremo) entrada = mm;
            }
            Ok(entrada != null, $"Faixa {c.PrimeiroAndar}-{c.UltimoAndar}: rocha de {Nome(supremo)} na TabelaMinerios");
            if (entrada == null) continue;
            Ok(entrada.aPartirDoAndar == c.UltimoAndar - 2, $"  só a partir do andar {entrada.aPartirDoAndar}");

            int antes = 0, depois = 0;
            for (int i = 0; i < 2000; i++)
            {
                if (minas.Sortear(c.UltimoAndar - 5) == entrada) antes++;
                if (minas.Sortear(c.UltimoAndar - 1) == entrada) depois++;
            }
            Ok(antes == 0 && depois > 0, $"  sorteio: andar {c.UltimoAndar - 5} = {antes}/2000, andar {c.UltimoAndar - 1} = {depois}/2000");
        }

        Secao("Prêmios dos baús");
        for (int reino = 2; reino <= 6; reino++)
        {
            TabelaRompimento.Conjunto c = tabela.DoReino(reino);
            if (c == null) continue;
            var go = new GameObject("BauTeste");
            go.AddComponent<SpriteRenderer>();
            BauMasmorra bau = go.AddComponent<BauMasmorra>();

            PremiosRompimento.BauDaArena(bau, c.UltimoAndar);
            bool temSupremo = bau.Garantidos.Exists(x => x.item == c.minerios[3]);
            bool temAltas = bau.Garantidos.Exists(x => x.item == c.sementes[2]);
            Ok(temSupremo && temAltas, $"Arena do andar {c.UltimoAndar}: minério supremo garantido + sementes altas");

            bau.Garantidos.Clear();
            PremiosRompimento.BauDaArena(bau, c.UltimoAndar - 10);
            Ok(!bau.Garantidos.Exists(x => x.item == c.minerios[3]) && bau.Garantidos.Exists(x => x.item == c.sementes[2]),
                $"Arena do andar {c.UltimoAndar - 10}: só sementes altas");

            int baixas = 0, medias = 0, pergaminhos = 0;
            for (int i = 0; i < 1000; i++)
            {
                bau.Garantidos.Clear();
                PremiosRompimento.CaixaDeSuprimento(bau, c.PrimeiroAndar + 3);
                foreach (var (item, _) in bau.Garantidos)
                {
                    if (item == c.sementes[0]) baixas++;
                    else if (item == c.sementes[1]) medias++;
                    else if (item is ItemPergaminho) pergaminhos++;
                }
            }
            Ok(baixas > 250 && baixas < 450 && medias > 100 && medias < 260 && pergaminhos > 20 && pergaminhos < 120,
                $"Caixas da faixa {c.PrimeiroAndar}-{c.UltimoAndar} (1000): {baixas} c/ sementes baixas, {medias} médias, {pergaminhos} pergaminhos");
            Object.DestroyImmediate(go);
        }
    }

    // ------------------------------------------------------------------

    private static void TestarCultivo()
    {
        Secao("Cultivo, Fundação e save");
        FieldInfo campoDados = typeof(PersistenciaMasmorra).GetField("dados", BindingFlags.NonPublic | BindingFlags.Static);
        object dadosReais = campoDados.GetValue(null);
        int nivelReal = Cultivo.Nivel;
        float qiReal = Cultivo.Qi;
        List<EntradaFundacao> fundacaoReal = Fundacao.Exportar();
        List<string> receitasReais = ReceitasConhecidas.Exportar();

        try
        {
            var falsa = new DadosMasmorra();
            campoDados.SetValue(null, falsa);
            Fundacao.Resetar();
            ReceitasConhecidas.Carregar(null);

            // Barreira sem o guardião: não rompe.
            IrABarreira(9);
            Ok(Cultivo.NaBarreira && !Cultivo.ProntoParaRomper, "Condensação de Qi 9 sem o guardião 20: barreira, não rompe");
            Ok(!Cultivo.Romper(CategoriaMaterial.Supremo, CategoriaMaterial.Supremo, 0f), "  Romper é recusado");

            foreach (int andar in new[] { 20, 40, 60, 80 }) falsa.andares.Add(new DadosAndar { andar = andar, desafioVencido = true });

            // 1 -> 2 com dois supremos crus: Fundação Celestial.
            IrABarreira(9);
            Ok(Cultivo.ProntoParaRomper && Cultivo.ReinoDestino == 2, "Com o guardião 20 vencido: pronta para romper para o reino 2");
            float poderAntes = Cultivo.Poder;
            Ok(Cultivo.Romper(CategoriaMaterial.Supremo, CategoriaMaterial.Supremo, 0f) && Cultivo.Nivel == 10, "Rompe para Condensação de Sangue 1 (nível 10)");
            Ok(Fundacao.TemCelestial && Fundacao.Ultima.Celestial, "Dois supremos = Fundação Celestial");
            Ok(Perto(Fundacao.MultCorpo, 1.35f * 1.08f) && Perto(Fundacao.MultQi, 1.35f * 1.08f) && Perto(Fundacao.MultPoder, 1.08f),
                $"  multiplicadores: corpo {Fundacao.MultCorpo:0.###}, Qi {Fundacao.MultQi:0.###}, poder {Fundacao.MultPoder:0.###}");
            Ok(Cultivo.Poder > poderAntes * 1.4f, $"  poder do reino subiu ({poderAntes:0.##} -> {Cultivo.Poder:0.##})");

            // 2 -> 3 com cru misturado (minério baixo, planta alta).
            IrABarreira(18);
            Ok(Cultivo.ReinoDestino == 3 && Cultivo.Romper(CategoriaMaterial.Baixo, CategoriaMaterial.Alto, 0f), "Rompe para Transformação de Tendões com cru misturado");
            Ok(Perto(Fundacao.MultCorpo, 1.35f * 1.08f * 1.05f) && Perto(Fundacao.MultQi, 1.35f * 1.08f * 1.22f),
                $"  minério baixo pesa no corpo ({Fundacao.MultCorpo:0.###}), planta alta no Qi ({Fundacao.MultQi:0.###})");

            // 3 -> 4 com pílula média perfeita.
            float poderPilula = Fundacao.PoderDaPilula(CategoriaMaterial.Medio, QualidadePilula.Perfeita);
            IrABarreira(27);
            Ok(Perto(poderPilula, 0.09f) && Cultivo.Romper(CategoriaMaterial.Medio, CategoriaMaterial.Medio, poderPilula),
                $"Rompe para Forjamento de Ossos com pílula média perfeita (+{poderPilula * 100f:0}% de poder)");
            Ok(Perto(Fundacao.MultPoder, 1.08f * 1.09f), $"  poder da Fundação = {Fundacao.MultPoder:0.###}");

            // 4 -> 5 e o auge.
            IrABarreira(36);
            Ok(Cultivo.Romper(CategoriaMaterial.Alto, CategoriaMaterial.Alto, 0f) && Cultivo.Reino == 5, "Rompe para Abertura de Meridianos");
            Cultivo.Carregar(Cultivo.NivelMaximo, 0f);
            Ok(Cultivo.NoMaximo && !Cultivo.ProximoEhRompimento && Cultivo.NomeReino == "Abertura de Meridianos", $"Nível {Cultivo.NivelMaximo} = auge do Houtian, sem rompimento seguinte");
            Ok(Fundacao.Entradas.Count == 4, "4 entradas na Fundação");

            // Save: ida e volta pelo JSON do jogo.json.
            TabelaRompimento tabela = Resources.Load<TabelaRompimento>("TabelaRompimento");
            ReceitaPilula receita = tabela != null ? tabela.DoReino(3).receitas[3] : null;
            Ok(receita != null && !receita.Conhecida && ReceitasConhecidas.Aprender(receita) && receita.Conhecida, "Aprender receita suprema pelo pergaminho");

            float corpo = Fundacao.MultCorpo, qi = Fundacao.MultQi, poder = Fundacao.MultPoder;
            var dados = new DadosJogo { fundacao = Fundacao.Exportar(), receitasConhecidas = ReceitasConhecidas.Exportar() };
            string json = JsonUtility.ToJson(dados);
            Fundacao.Resetar();
            ReceitasConhecidas.Carregar(null);
            var lido = JsonUtility.FromJson<DadosJogo>(json);
            Fundacao.Carregar(lido.fundacao);
            ReceitasConhecidas.Carregar(lido.receitasConhecidas);
            Ok(Perto(Fundacao.MultCorpo, corpo) && Perto(Fundacao.MultQi, qi) && Perto(Fundacao.MultPoder, poder) && Fundacao.TemCelestial,
                "Save: a Fundação volta igual depois de salvar e carregar");
            Ok(receita != null && receita.Conhecida, "Save: a receita aprendida continua conhecida");

            var antigo = JsonUtility.FromJson<DadosJogo>("{\"nivelCultivo\":12,\"qiCultivo\":5}");
            Fundacao.Carregar(antigo.fundacao);
            Ok(Fundacao.Entradas.Count == 0 && Perto(Fundacao.MultCorpo, 1f), "Save antigo (sem Fundação) carrega com fundação vazia (x1)");
        }
        finally
        {
            campoDados.SetValue(null, dadosReais);
            Fundacao.Carregar(fundacaoReal);
            ReceitasConhecidas.Carregar(receitasReais);
            Cultivo.Carregar(nivelReal, qiReal);
        }
    }

    private static void IrABarreira(int nivel)
    {
        Cultivo.Carregar(nivel, 0f);
        Cultivo.Carregar(nivel, Cultivo.QiNecessario);
    }

    private static bool Perto(float a, float b) => Mathf.Abs(a - b) < 0.002f;
}
#endif
