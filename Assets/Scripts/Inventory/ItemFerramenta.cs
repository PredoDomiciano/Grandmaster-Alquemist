using UnityEngine;

public enum TipoFerramenta
{
    Machado,
    Enxada,
    Picareta,
    Regador,
    Espada,
}

// Ferramenta que fica na hotbar como qualquer item. Com ela selecionada, o
// clique esquerdo usa a ferramenta (UsarItemDaMao), sem precisar das teclas.
[CreateAssetMenu(fileName = "Nova Ferramenta", menuName = "Inventory/Ferramenta")]
public class ItemFerramenta : ItemData
{
    public TipoFerramenta tipo;
}
