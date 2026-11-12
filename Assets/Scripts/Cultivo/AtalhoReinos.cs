using UnityEngine;

// Atalhos de teste do que os reinos liberam (menu de atalhos, F10, página
// "Reinos"). Ver Docs/Plano_Reinos_Houtian.md.
//  - Kit fazenda: Essência de Sangue (adubo, reino 2), sementes espirituais
//    (só crescem com água de Qi, reino 1), canalizador e baterias (reino 5);
//  - Kit ferramentas: machado e picareta dos 5 níveis e os minérios para forjar;
//  - Sala de obsidiana: andar 41 nascendo na frente do bloco selado (reino 3).
public static class AtalhoReinos
{
    private const int AndarObsidiana = 41;

    public static void EntregarKitFazenda()
    {
        InventoryManager mochila = Object.FindAnyObjectByType<InventoryManager>();
        if (mochila == null) return;

        int faltando = 0;
        faltando += Dar(mochila, "Essencia de Sangue", 10);
        faltando += Dar(mochila, "Bateria_Qi", 2);
        faltando += Dar(mochila, "Movel_Canalizador", 1);

        // Sementes espirituais: a baixa e a média do 2º rompimento (o 1º usa
        // ginseng e lingzhi, que são plantas comuns).
        TabelaRompimento tabela = TabelaRompimento.Carregar();
        TabelaRompimento.Conjunto c = tabela != null ? tabela.DoReino(3) : null;
        if (c != null && c.sementes != null)
        {
            for (int i = 0; i < 2 && i < c.sementes.Length; i++)
                if (c.sementes[i] != null) mochila.AddItem(c.sementes[i], 3);
        }
        else faltando++;

        AvisoTela.Mostrar("Kit fazenda", faltando == 0
            ? "Essência de Sangue, sementes espirituais, canalizador e baterias na mochila."
            : "Faltou algum item: rode Ferramentas/Itens/Criar Itens dos Reinos e Atualizar Registro.",
            faltando == 0 ? TemaUI.Jade : TemaUI.VermelhoAviso, 3f);
    }

    public static void EntregarKitFerramentas()
    {
        InventoryManager mochila = Object.FindAnyObjectByType<InventoryManager>();
        if (mochila == null) return;

        int faltando = 0;
        for (int n = 1; n <= 5; n++)
        {
            faltando += Dar(mochila, "Machado_" + n, 1);
            faltando += Dar(mochila, "Picareta_" + n, 1);
        }
        Dar(mochila, "Madeira_Antiga", 10);
        Dar(mochila, "Prata_Lunar", 10);

        AvisoTela.Mostrar("Kit ferramentas", faltando == 0
            ? "Machado e picareta dos 5 níveis na mochila. O nível 3+ pede o reino certo."
            : "Faltou alguma ferramenta: rode Ferramentas/Itens/Criar Itens dos Reinos.",
            faltando == 0 ? TemaUI.Ouro : TemaUI.VermelhoAviso, 3f);
    }

    // Pula para a 1ª camada do reino seguinte, sem rompimento (só para testar o
    // que cada reino libera; a fundação desse reino fica sem bônus).
    public static void SubirReino()
    {
        if (Cultivo.Reino >= Cultivo.ReinoMaximo)
        {
            AvisoTela.Mostrar("Auge do Houtian", "Não há reino acima por enquanto.", TemaUI.Ouro, 2.4f);
            return;
        }
        Cultivo.Carregar(Cultivo.Reino * Cultivo.CamadasPorReino + 1, 0f);
        Cultivo.AplicarNoJogador(Object.FindAnyObjectByType<PlayerHealth>(), true);
        AvisoTela.Mostrar("Teste: subiu de reino", Cultivo.NomesReinos[Cultivo.Reino], Cultivo.CorReino, 2.4f);
    }

    public static void IrSalaObsidiana(string cenaMasmorra)
    {
        GerenciadorMasmorra.NascerNaObsidiana = true;
        GerenciadorMasmorra.EntrarNoAndar(cenaMasmorra, AndarObsidiana);
    }

    // Devolve 1 se o item não existe no registro (para avisar).
    private static int Dar(InventoryManager mochila, string nome, int quantidade)
    {
        ItemData item = RegistroItens.Item(nome);
        if (item == null) return 1;
        mochila.AddItem(item, quantidade);
        return 0;
    }
}
