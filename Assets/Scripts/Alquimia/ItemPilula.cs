using System.Collections.Generic;
using UnityEngine;

public enum QualidadePilula { Inferior, Comum, Superior, Perfeita }

// Pílula refinada no caldeirão. Com ela na mão, o clique esquerdo consome uma:
// aplica o efeito e soma a toxina de pílula, que limita o abuso. Cada qualidade
// é um item próprio, com efeito mais forte e menos toxina (ArteCaldeirao).
public class ItemPilula : ItemData
{
    public QualidadePilula qualidade;
    public int cura;
    public int vigor;
    public int qi;
    public float purifica;
    public float toxina;

    public void Usar(InventoryManager inventario)
    {
        PlayerHealth corpo = FindAnyObjectByType<PlayerHealth>();
        if (corpo == null) return;

        bool serve = (cura > 0 && corpo.CurrentHealth < corpo.MaxHealth) ||
                     (vigor > 0 && corpo.CurrentStamina < corpo.MaxStamina) ||
                     (qi > 0 && corpo.CurrentQi < corpo.MaxQi) ||
                     (purifica > 0f && corpo.Toxicity > 0f);
        if (!serve)
        {
            AvisoTela.Mostrar(itemName, "Agora ela não faria efeito.", TemaUI.CremeApagado, 2f);
            return;
        }

        inventario.ConsumirSelecionado(1);
        corpo.Heal(cura);
        corpo.RestoreStamina(vigor);
        corpo.RestoreQi(qi);
        corpo.ReduceToxicity(purifica);
        corpo.AddToxicity(toxina);
        AvisoTela.Mostrar(itemName, Efeito(), TemaUI.Jade, 1.6f);
    }

    private string Efeito()
    {
        var partes = new List<string>();
        if (cura > 0) partes.Add($"+{cura} de vida");
        if (vigor > 0) partes.Add($"+{vigor} de estamina");
        if (qi > 0) partes.Add($"+{qi} de Qi");
        if (purifica > 0f) partes.Add($"-{purifica:0} de toxicidade");
        return string.Join("  ·  ", partes);
    }
}
