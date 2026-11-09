using UnityEngine;

// O que a mina dá para o rompimento de reino (ver TabelaRompimento):
//  - caixas de suprimento: sementes baixas e médias da faixa e, raramente,
//    o pergaminho da receita média ou alta;
//  - baú da arena do andar 10 da faixa (10, 30...): sementes altas;
//  - baú da arena que fecha a faixa (20, 40, 60, 80): minério supremo
//    garantido, sementes altas e 35% de semente suprema;
//  - último estágio antes do guardião (andares 16-19, 36-39...): 10% por
//    andar de uma caixa brilhante com o pergaminho da receita suprema,
//    garantida depois de 12 andares sem ela (umas 3 passagens).
public static class PremiosRompimento
{
    private const float ChanceSementeBaixa = 0.35f;
    private const float ChanceSementeMedia = 0.18f;
    private const float ChancePergaminhoMedio = 0.05f;
    private const float ChancePergaminhoAlto = 0.025f;
    private const float ChanceSementeSuprema = 0.35f;
    private const float ChanceReceitaSuprema = 0.10f;
    private const int GarantiaReceitaSuprema = 12;

    private static TabelaRompimento.Conjunto Conjunto(int andar)
    {
        TabelaRompimento tabela = TabelaRompimento.Carregar();
        return tabela != null ? tabela.DoAndar(andar) : null;
    }

    private static void Por(BauMasmorra bau, ItemData item, int quantidade)
    {
        if (bau != null && item != null && quantidade > 0) bau.Garantidos.Add((item, quantidade));
    }

    // Pergaminho só se ela ainda não conhece a receita nem carrega o pergaminho.
    private static bool PergaminhoUtil(ItemPergaminho pergaminho)
    {
        if (pergaminho == null || pergaminho.receita == null) return false;
        if (ReceitasConhecidas.Conhece(pergaminho.receita)) return false;
        InventoryManager inventario = Object.FindAnyObjectByType<InventoryManager>();
        return inventario == null || !inventario.Possui(pergaminho);
    }

    public static void CaixaDeSuprimento(BauMasmorra bau, int andar)
    {
        TabelaRompimento.Conjunto c = Conjunto(andar);
        if (c == null) return;
        if (Random.value < ChanceSementeBaixa) Por(bau, c.sementes[0], Random.Range(2, 4));
        if (Random.value < ChanceSementeMedia) Por(bau, c.sementes[1], Random.Range(1, 3));
        if (Random.value < ChancePergaminhoMedio && PergaminhoUtil(c.pergaminhos[1])) Por(bau, c.pergaminhos[1], 1);
        else if (Random.value < ChancePergaminhoAlto && PergaminhoUtil(c.pergaminhos[2])) Por(bau, c.pergaminhos[2], 1);
    }

    public static void BauDaArena(BauMasmorra bau, int andar)
    {
        TabelaRompimento.Conjunto c = Conjunto(andar);
        if (c == null) return;
        Por(bau, c.sementes[2], 2);
        if (andar == c.UltimoAndar)
        {
            Por(bau, c.minerios[3], 1);
            if (Random.value < ChanceSementeSuprema) Por(bau, c.sementes[3], 1);
        }
    }

    // Andares 16-19 de cada faixa. Devolve o pergaminho a pôr numa caixa
    // brilhante (ou null) e conta as tentativas no masmorra.json.
    public static ItemPergaminho SortearReceitaSuprema(int andar)
    {
        TabelaRompimento.Conjunto c = Conjunto(andar);
        if (c == null) return null;
        int noFaixa = andar - c.PrimeiroAndar + 1;   // 1..20
        if (noFaixa < 16 || noFaixa > 19) return null;

        ItemPergaminho pergaminho = c.pergaminhos[3];
        if (!PergaminhoUtil(pergaminho)) return null;

        int tentativas = PersistenciaMasmorra.TentativasReceitaSuprema(c.reinoDestino);
        if (tentativas + 1 >= GarantiaReceitaSuprema || Random.value < ChanceReceitaSuprema)
        {
            PersistenciaMasmorra.DefinirTentativasReceitaSuprema(c.reinoDestino, 0);
            return pergaminho;
        }
        PersistenciaMasmorra.DefinirTentativasReceitaSuprema(c.reinoDestino, tentativas + 1);
        return null;
    }
}
