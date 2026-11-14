using UnityEngine;

// Armas das escolas, criadas em tempo de execução (não há asset): as Faixas de
// Punho (Corpo) e o Cajado dos Cinco Elementos. A Escola da Espada usa a espada
// de sempre. O mestre entrega a arma quando a jogadora entra na escola; o save
// acha a arma pelo nome (RegistroItens.Item cai aqui quando não acha o asset).
// Com a arma na mão, o clique é o ataque básico da escola (TecnicasJogador).
public static class ArmasEscola
{
    public const string NomePunhos = "Faixas_de_Punho";
    public const string NomeCajado = "Cajado_dos_Cinco_Elementos";

    private static ItemFerramenta punhos, cajado;

    public static ItemFerramenta Punhos => punhos != null ? punhos : (punhos = Criar(NomePunhos, "Faixas de Punho", TipoFerramenta.Punhos, ArteTecnicas.IconePunhos));
    public static ItemFerramenta Cajado => cajado != null ? cajado : (cajado = Criar(NomeCajado, "Cajado dos Cinco Elementos", TipoFerramenta.Cajado, ArteTecnicas.IconeCajado));

    public static ItemData PorNome(string nome)
    {
        if (nome == NomePunhos) return Punhos;
        if (nome == NomeCajado) return Cajado;
        return null;
    }

    // A arma de cada escola (null = a espada de sempre).
    public static ItemFerramenta DaEscola(EscolaMarcial e) => e switch
    {
        EscolaMarcial.Corpo => Punhos,
        EscolaMarcial.Elementos => Cajado,
        _ => null,
    };

    private static ItemFerramenta Criar(string nome, string titulo, TipoFerramenta tipo, Sprite icone)
    {
        var f = ScriptableObject.CreateInstance<ItemFerramenta>();
        f.name = nome;
        f.id = nome;
        f.itemName = titulo;
        f.icon = icone;
        f.tipo = tipo;
        f.isStackable = false;
        f.maxStack = 1;
        f.hideFlags = HideFlags.DontUnloadUnusedAsset;   // não some ao trocar de cena
        return f;
    }

    // Entrega a arma da escola se ela ainda não tiver (barra ou mochila).
    public static void Entregar(EscolaMarcial e)
    {
        ItemFerramenta arma = DaEscola(e);
        InventoryManager inv = Object.FindAnyObjectByType<InventoryManager>();
        if (arma == null || inv == null || inv.Contar(arma) > 0) return;
        inv.AddItem(arma, 1);
    }
}
