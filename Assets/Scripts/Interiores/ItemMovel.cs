using UnityEngine;

// Móvel da casa como item: guardado na mochila e colocado de volta onde a
// jogadora preferir (DecoracaoCasa). Quadros e janelas ficam presos na parede.
public class ItemMovel : ItemData
{
    public GameObject prefab;
    public bool naParede;
    public float alturaParede;   // y do mundo em que o objeto de parede fica
    public bool foraDeCasa;      // também pode ser colocado na fazenda (baú, caldeirão)
}
