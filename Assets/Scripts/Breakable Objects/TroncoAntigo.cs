using UnityEngine;

// Tronco antigo (reino 3, Transformação de Tendões): árvore velha de cerne
// duro na fazenda e na floresta. Só cai com machado espiritual (nível 3 ou
// mais, ver ItemFerramenta) e leva 10 golpes; solta 3 a 5 Madeira Antiga,
// usada nas ferramentas de nível 4/5 e no canalizador de Qi.
// Cortado, fica fora por 7 dias (EstadoMundo.troncosCortados, no save).
// Colocados pelo menu Ferramentas/Fazenda/Colocar Troncos Antigos.
public class TroncoAntigo : TreeObject
{
    public const int NivelMinimo = 3;
    public const int Golpes = 10;
    public const int DiasParaVoltar = 7;

    private string Id => $"{gameObject.scene.name}/{name}";

    private void Awake()
    {
        durability = Golpes;
        minimoDrops = 3;
        maximoDrops = 5;
    }

    private void Start()
    {
        if (EstadoMundo.TroncoCortado(Id, DiasParaVoltar)) Destroy(gameObject);
    }

    public override void TakeHit(int damage)
    {
        if (caindo) return;
        int nivel = FerramentaNaMao.NivelDaJogadora(TipoFerramenta.Machado);
        if (nivel < NivelMinimo)
        {
            NumeroDano.MostrarTexto(transform.position + new Vector3(0f, 1.6f, 0f), "0", TemaUI.CremeApagado, 0.8f);
            NumeroDano.DicaJogadora("Cerne duro demais: precisa de um machado espiritual", TemaUI.VermelhoAviso);
            return;
        }

        // Cada golpe tira 1, seja qual for o machado: são sempre 10 golpes.
        base.TakeHit(1);
        if (caindo) EstadoMundo.MarcarTroncoCortado(Id);
    }
}
