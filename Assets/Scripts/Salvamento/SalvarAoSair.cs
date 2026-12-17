using UnityEngine;
using UnityEngine.SceneManagement;

// Salva o jogo quando a jogadora sai, além de ao dormir:
//  - ao fechar o jogo (X da janela, Alt+F4, botão Sair);
//  - ao voltar para a tela inicial pelo menu de pausa (MenuController.VoltarParaTelaInicial).
// O "Continuar" do menu volta com o dia, a hora, a mochila, o dinheiro e a fazenda
// do momento em que ela saiu; ela acorda dentro de casa, ao lado da cama (AcordarEmCasa).
//
// No Editor, parar o Play NÃO salva: os testes ao vivo (Editor/Teste*AoVivo) mexem
// na vida, no Qi e nos itens e estragariam o save. Para testar no Editor, use o
// menu de pausa → Tela Inicial, que salva nos dois.
public static class SalvarAoSair
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Iniciar()
    {
        Application.quitting -= AoFecharOJogo;
        Application.quitting += AoFecharOJogo;
    }

    private static void AoFecharOJogo()
    {
        if (Application.isEditor) return;
        Salvar("fechou o jogo");
    }

    // Salva se a jogadora estiver jogando de verdade (fora do menu principal,
    // com a personagem na cena e viva). Devolve true se gravou.
    public static bool Salvar(string motivo)
    {
        if (!PodeSalvar()) return false;
        EstadoMundo.SalvarNoDisco();
        Debug.Log("[Save] Salvo porque " + motivo + ".");
        return true;
    }

    private static bool PodeSalvar()
    {
        if (SceneManager.GetActiveScene().name == "MainMenu") return false;
        if (GameObject.FindGameObjectWithTag("Player") == null) return false;

        // Caída (morreu ou desmaiou): o PlayerHealth já cuida de passar o dia
        // e levar para casa; salvar aqui gravaria a vida zerada.
        PlayerHealth vida = Object.FindAnyObjectByType<PlayerHealth>();
        if (vida != null && vida.IsDead) return false;
        return true;
    }
}
