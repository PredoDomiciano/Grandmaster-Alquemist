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
        if (Time.time < liberadoEm || DialogoMasmorra.Aberto || SeletorAndar.Aberto || outro.GetComponentInParent<Player>() == null)
        {
            return;
        }

        if (!string.IsNullOrEmpty(CenaDestino))
        {
            // Antes do primeiro checkpoint (andar 5) só pergunta se quer entrar;
            // depois abre o seletor com os andares já conquistados.
            int checkpoint = PersistenciaMasmorra.UltimoCheckpoint;
            if (checkpoint < PersistenciaMasmorra.IntervaloCheckpoint)
            {
                DialogoMasmorra.Mostrar(
                    "Entrar na masmorra?",
                    "O portal leva ao andar 1.\nA cada 5 andares você ganha um checkpoint.",
                    "Entrar", "Ficar",
                    () => GerenciadorMasmorra.EntrarNoAndar(CenaDestino, 1));
            }
            else
            {
                SeletorAndar.Abrir(checkpoint, andar => GerenciadorMasmorra.EntrarNoAndar(CenaDestino, andar));
            }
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
