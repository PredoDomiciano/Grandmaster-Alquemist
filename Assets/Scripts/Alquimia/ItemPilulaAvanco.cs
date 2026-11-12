using UnityEngine;

// Pílula de avanço: refinada com um minério e uma planta da mesma categoria.
// Só serve na barreira do reino dela (barra cheia e guardião vencido); usar
// abre a JanelaRompimento já com ela escolhida. Dá o bônus dos dois
// ingredientes e ainda Poder (dano), pela categoria e pela qualidade.
public class ItemPilulaAvanco : ItemPilula
{
    public int reinoDestino;
    public CategoriaMaterial categoria;

    public float PoderExtra => Fundacao.PoderDaPilula(categoria, qualidade);

    public new void Usar(InventoryManager inventario)
    {
        if (Cultivo.ProntoParaRomper && Cultivo.ReinoDestino == reinoDestino)
        {
            JanelaRompimento.Abrir(this);
            return;
        }

        if (reinoDestino > Cultivo.ReinoMaximo)
        {
            // Conjunto 5 (andares 81-100): guardada para o rompimento ao Xiantian.
            AvisoTela.Mostrar(itemName, "Guardada para o Xiantian: a tribulação ainda não chegou.", TemaUI.CremeApagado, 2.8f);
            return;
        }

        string reino = reinoDestino > 0 && reinoDestino < Cultivo.NomesReinos.Length ? Cultivo.NomesReinos[reinoDestino] : "?";
        string falta = Cultivo.ReinoDestino == reinoDestino && !Cultivo.RequisitoCumprido
            ? $" Antes, vença o guardião do andar {Cultivo.AndarDoRompimento(reinoDestino)}."
            : Cultivo.ReinoDestino == reinoDestino ? " Encha a barra de cultivo primeiro." : "";
        AvisoTela.Mostrar(itemName, $"Só serve para romper para a {reino}.{falta}", TemaUI.CremeApagado, 2.8f);
    }
}
