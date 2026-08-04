using System.Collections.Generic;

// Guarda o estado do inventário entre trocas de cena.
// Um campo static sobrevive à destruição do Player/cena, mas é zerado
// se o jogo for encerrado (não é um save em disco).
public static class InventoryPersistente
{
    public static List<InventorySlot> slotsSalvos;

    public static bool TemDadosSalvos => slotsSalvos != null;
}
