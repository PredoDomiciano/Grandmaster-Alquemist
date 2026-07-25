[System.Serializable] // Permite que você veja essa classe no Inspector do Unity
public class InventorySlot
{
    public ItemData item;
    public int amount;

    // Construtor
    public InventorySlot(ItemData item, int amount)
    {
        this.item = item;
        this.amount = amount;
    }

    public void AddAmount(int value)
    {
        amount += value;
    }
}