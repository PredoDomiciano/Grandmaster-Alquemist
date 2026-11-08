// Atalho de teste (botão "Kit de alquimia" do menu de atalhos, F10): entrega
// o caldeirão, o baú e 6 de cada ingrediente, para não esperar as plantas
// crescerem.
public static class AtalhoAlquimia
{
    private const int Quantidade = 6;

    private static readonly string[] Ingredientes =
    {
        "Item_Ginseng", "Item_ArrozJade", "Item_LingzhiPurpura", "Item_LotusCarmesim", "Item_ErvaLua",
    };

    public static void EntregarKit()
    {
        InventoryManager mochila = UnityEngine.Object.FindAnyObjectByType<InventoryManager>();
        if (mochila == null) return;

        mochila.AddItem(RegistroItens.Item(CaldeiraoCasa.NomeItem), 1);
        mochila.AddItem(RegistroItens.Item(BauCasa.NomeItem), 1);
        foreach (string nome in Ingredientes) mochila.AddItem(RegistroItens.Item(nome), Quantidade);
        AvisoTela.Mostrar("Kit de alquimia", "Caldeirão, baú e ingredientes na mochila.", TemaUI.Ouro, 2f);
    }
}
