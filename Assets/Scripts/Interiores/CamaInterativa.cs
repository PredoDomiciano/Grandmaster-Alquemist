using UnityEngine;

// Cama no estilo Stardew Valley: a jogadora entra na cama (gatilho sobre o
// colchão) e aparece a pergunta se quer dormir. Dormir recupera vida,
// estamina e qi e passa para as 06:00 do dia seguinte
// (PlayerHealth.SleepAndStartNewDay), o que faz as plantas regadas crescerem.
// Respondendo "Ainda não", basta sair e entrar de novo na cama.
[RequireComponent(typeof(Collider2D))]
public class CamaInterativa : MonoBehaviour
{
    private PlayerHealth vida;

    private void Start()
    {
        vida = FindAnyObjectByType<PlayerHealth>();
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D outro)
    {
        if (vida == null || DialogoMasmorra.Aberto || TransicaoTela.EmAndamento ||
            outro.GetComponentInParent<Player>() == null)
        {
            return;
        }

        DialogoMasmorra.Mostrar(
            "Dormir?",
            "A noite passa e começa um novo dia.\nAs plantas regadas crescem.",
            "Dormir", "Ainda não",
            () => TransicaoTela.Fazer(() =>
            {
                vida.SleepAndStartNewDay();
                EstadoMundo.SalvarNoDisco();   // dormir = salvar o jogo (o "Continuar" do menu volta daqui)
            }, 0.8f));
    }
}
