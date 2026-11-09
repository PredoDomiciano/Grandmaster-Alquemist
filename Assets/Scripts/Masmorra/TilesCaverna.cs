using UnityEngine;
using UnityEngine.Tilemaps;

// Peças da caverna (paredes 3/4 e chão) salvas como asset, para o editor
// mostrar o mesmo que o jogo. Gerado pelo menu
// Ferramentas/Pedreira/Gerar Pecas da Caverna e Repintar (o atlas, os sprites
// e os tiles ficam todos dentro deste asset). Usado pelo ArteCaverna.
public class TilesCaverna : ScriptableObject
{
    public Tile[] topos;
    public Tile[] facesBaixo;
    public Tile[] facesAlto;
    public Tile[] chaos;

    public bool Completo(int nTopos, int nFacesBaixo, int nFacesAlto, int nChaos) =>
        topos != null && topos.Length == nTopos && facesBaixo != null && facesBaixo.Length == nFacesBaixo &&
        facesAlto != null && facesAlto.Length == nFacesAlto && chaos != null && chaos.Length == nChaos;
}
