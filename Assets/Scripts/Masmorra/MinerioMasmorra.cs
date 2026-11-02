using UnityEngine;

// Marca um minério gerado. Quando a pedra é quebrada (Destroy pelo Stone),
// avisa o gerenciador para o andar lembrar disso ao ser regerado.
public class MinerioMasmorra : MonoBehaviour
{
    public int Id;

    private void OnDestroy()
    {
        if (GerenciadorMasmorra.Instancia != null && !GerenciadorMasmorra.TrocandoDeCena)
        {
            GerenciadorMasmorra.Instancia.RegistrarMinerioRemovido(Id);
        }
    }
}
