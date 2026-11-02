using UnityEngine;

// Selo de descida (saída) e de saída da masmorra (entrada do andar). Ao pisar,
// abre a janela de confirmação. Na cena Mines, com "Cena Destino" preenchida,
// pergunta se a jogadora quer entrar na masmorra.
public class PassagemMasmorra : MonoBehaviour
{
    public bool Desce = true;

    [Tooltip("Só para a entrada que fica fora da masmorra (ex.: na cena Mines).")]
    public string CenaDestino = "";

    // Evita abrir a janela no mesmo instante em que a jogadora nasce em cima.
    private float liberadoEm;

    private void Start()
    {
        liberadoEm = Time.time + 1f;
    }

    private void OnTriggerEnter2D(Collider2D outro)
    {
        if (Time.time < liberadoEm || DialogoMasmorra.Aberto || outro.GetComponentInParent<Player>() == null)
        {
            return;
        }

        if (!string.IsNullOrEmpty(CenaDestino))
        {
            DialogoMasmorra.Mostrar(
                "Entrar na masmorra?",
                "Você começará no andar 1.",
                "Entrar", "Ficar",
                () => GerenciadorMasmorra.EntrarPeloTopo(CenaDestino));
            return;
        }

        GerenciadorMasmorra gerenciador = GerenciadorMasmorra.Instancia;
        if (gerenciador == null)
        {
            return;
        }

        if (Desce)
        {
            gerenciador.PerguntarDescer();
        }
        else
        {
            gerenciador.PerguntarSair();
        }
    }
}
