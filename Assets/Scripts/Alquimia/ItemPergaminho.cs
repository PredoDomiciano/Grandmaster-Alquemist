using UnityEngine;

// Pergaminho de receita achado na mina: com ele na mão, o clique esquerdo
// lê, a receita entra no caldeirão e o pergaminho some.
public class ItemPergaminho : ItemData
{
    public ReceitaPilula receita;

    public void Usar(InventoryManager inventario)
    {
        if (receita == null) return;
        if (ReceitasConhecidas.Conhece(receita))
        {
            AvisoTela.Mostrar(itemName, "Você já conhece esta receita. Venda o pergaminho ou guarde-o.", TemaUI.CremeApagado, 2.4f);
            return;
        }

        inventario.ConsumirSelecionado(1);
        ReceitasConhecidas.Aprender(receita);
        AvisoTela.Mostrar("Receita aprendida!", $"{receita.nome}: já aparece no caldeirão.", Fundacao.CoresCategoria[(int)receita.categoria], 3f);
    }
}
