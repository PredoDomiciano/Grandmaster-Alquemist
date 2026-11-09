using UnityEngine;

// Atalhos de teste do rompimento de reino (menu de atalhos, F10):
//  - "Kit de rompimento": os minérios e plantas de todas as categorias do
//    próximo reino (na quantidade pedida) e os 4 pergaminhos de receita;
//  - "Ir à barreira": pula para a 9ª camada do reino atual com a barra cheia.
// O guardião continua sendo exigido (TP "Próximo guardião" no mesmo menu).
public static class AtalhoRompimento
{
    // Reino que o kit prepara: o da barreira, ou o seguinte ao atual.
    private static int ReinoDoKit =>
        Mathf.Clamp(Cultivo.ProximoEhRompimento ? Cultivo.ReinoDestino : Cultivo.Reino + 1, 2, Cultivo.ReinoMaximo);

    public static void EntregarKit()
    {
        InventoryManager mochila = Object.FindAnyObjectByType<InventoryManager>();
        TabelaRompimento tabela = TabelaRompimento.Carregar();
        TabelaRompimento.Conjunto c = tabela != null ? tabela.DoReino(ReinoDoKit) : null;
        if (mochila == null || c == null)
        {
            AvisoTela.Mostrar("Kit de rompimento", "Tabela não encontrada: rode Ferramentas/Cultivo/Criar Rompimentos.", TemaUI.VermelhoAviso, 3f);
            return;
        }

        for (int i = 0; i < 4; i++)
        {
            int quantidade = Fundacao.QuantidadePedida[i];
            if (c.minerios[i] != null) mochila.AddItem(c.minerios[i], quantidade);
            if (c.plantas[i] != null) mochila.AddItem(c.plantas[i], quantidade);
            if (c.pergaminhos[i] != null && !ReceitasConhecidas.Conhece(c.pergaminhos[i].receita)) mochila.AddItem(c.pergaminhos[i], 1);
        }
        AvisoTela.Mostrar("Kit de rompimento", $"Materiais e pergaminhos da {Cultivo.NomesReinos[c.reinoDestino]} na mochila.", TemaUI.Ouro, 2.6f);
    }

    public static void IrABarreira()
    {
        if (!Cultivo.Cultivador) Cultivo.AprenderCultivo();
        if (Cultivo.NoMaximo)
        {
            AvisoTela.Mostrar("Auge do Houtian", "Não há mais barreira a alcançar por enquanto.", TemaUI.Ouro, 2.4f);
            return;
        }

        int nivel = Cultivo.Reino * Cultivo.CamadasPorReino;   // 9ª camada do reino atual
        Cultivo.Carregar(nivel, 0f);
        Cultivo.Carregar(nivel, Cultivo.QiNecessario);
        Cultivo.AplicarNoJogador(Object.FindAnyObjectByType<PlayerHealth>(), true);
        AvisoTela.Mostrar("Na barreira", Cultivo.RequisitoCumprido ? "Pronta para romper!" : Cultivo.DescricaoRequisito, Cultivo.CorReino, 3f);
    }
}
