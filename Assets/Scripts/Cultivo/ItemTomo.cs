using UnityEngine;

// Tomo de cultivo: com ele na mão, o clique esquerdo estuda o tomo e o
// personagem aprende a cultivar (Cultivo.AprenderCultivo). Cai dos inimigos
// da masmorra (GerenciadorMasmorra) enquanto o jogador não for cultivador.
[CreateAssetMenu(fileName = "Novo Tomo", menuName = "Inventory/Tomo de Cultivo")]
public class ItemTomo : ItemData
{
    public const string CaminhoResources = "Itens/Tomo de Cultivo Simples";

    private static ItemTomo simples;

    public static ItemTomo Simples => simples != null ? simples : (simples = Resources.Load<ItemTomo>(CaminhoResources));

    public void AoColetar()
    {
        AvisoTela.Mostrar(itemName, Cultivo.Cultivador
            ? "Você já conhece estas técnicas."
            : "Selecione o tomo na hotbar e clique para estudá-lo.", TemaUI.Ouro, 3f);
    }

    // Estudar o tomo abre o minigame da Circulação do Qi; ele é quem gasta o
    // tomo e ensina o cultivo, se o jogador acertar.
    public void Usar(InventoryManager inventario)
    {
        if (Cultivo.Cultivador)
        {
            AvisoTela.Mostrar(itemName, "Você já conhece estas técnicas.", TemaUI.CremeApagado, 2f);
            return;
        }
        // 1ª vez: o tutorial explica o minigame e só depois ele abre.
        if (Tutorial.Antes("tomo", () => MinigameCultivo.Abrir(inventario))) return;
        MinigameCultivo.Abrir(inventario);
    }
}
