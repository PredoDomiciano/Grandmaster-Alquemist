using UnityEngine;

// Lê o nível da ferramenta que a jogadora está segurando (ItemFerramenta.nivel).
// Usado pelo machado e pela picareta (dano = 1 + nível) e por quem exige uma
// ferramenta mínima (obsidiana selada, tronco antigo).
public static class FerramentaNaMao
{
    // Nível da ferramenta do tipo pedido que está na mão (0 se for outra coisa).
    // Se o reino não aguenta a ferramenta, ela funciona como a inicial.
    public static int Nivel(Component jogadora, TipoFerramenta tipo)
    {
        if (jogadora == null) return 0;
        InventoryManager mochila = jogadora.GetComponentInParent<InventoryManager>();
        ItemFerramenta ferramenta = mochila != null ? mochila.SelectedItem as ItemFerramenta : null;
        if (ferramenta == null || ferramenta.tipo != tipo) return 0;
        if (ferramenta.reinoExigido > 0 && Cultivo.Reino < ferramenta.reinoExigido)
        {
            NumeroDano.DicaJogadora($"Falta Qi para empunhar ({Cultivo.NomesReinos[Mathf.Clamp(ferramenta.reinoExigido, 0, Cultivo.NomesReinos.Length - 1)]})", TemaUI.VermelhoAviso);
            return 0;
        }
        return ferramenta.nivel;
    }

    public static int Dano(Component jogadora, TipoFerramenta tipo) => 1 + Nivel(jogadora, tipo);

    // Nível da ferramenta da jogadora (procura pela tag), para objetos do mundo.
    public static int NivelDaJogadora(TipoFerramenta tipo)
    {
        GameObject jogadora = GameObject.FindGameObjectWithTag("Player");
        return jogadora != null ? Nivel(jogadora.transform, tipo) : 0;
    }
}
