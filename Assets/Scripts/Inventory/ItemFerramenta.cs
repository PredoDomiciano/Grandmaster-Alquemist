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
// Machado e picareta têm níveis (0 = a inicial; 1 Cobre Azul ... 5 Meteorito),
// criados na aba Criar: cada golpe tira 1 + nível. Do nível 3 (espiritual) em
// diante a ferramenta exige um reino de cultivo para ser empunhada.
[CreateAssetMenu(fileName = "Nova Ferramenta", menuName = "Inventory/Ferramenta")]
public class ItemFerramenta : ItemData
{
    public TipoFerramenta tipo;
    [Min(0)] public int nivel;
    [Min(0)] public int reinoExigido;
}
