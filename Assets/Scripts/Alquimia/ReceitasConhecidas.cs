using System.Collections.Generic;

// Receitas de avanço que a jogadora já aprendeu (pelo nome do asset). A
// baixa de cada reino vem do Mestre do lago; as outras, de pergaminhos da
// mina (ItemPergaminho). Vai para o jogo.json pelo EstadoMundo.
public static class ReceitasConhecidas
{
    private static readonly HashSet<string> nomes = new HashSet<string>();

    public static bool Conhece(ReceitaPilula receita) =>
        receita != null && (receita.sempreConhecida || nomes.Contains(receita.name));

    // Devolve true se era nova.
    public static bool Aprender(ReceitaPilula receita)
    {
        if (receita == null || receita.sempreConhecida) return false;
        return nomes.Add(receita.name);
    }

    public static void Carregar(List<string> salvas)
    {
        nomes.Clear();
        if (salvas == null) return;
        foreach (string n in salvas) if (!string.IsNullOrEmpty(n)) nomes.Add(n);
    }

    public static List<string> Exportar() => new List<string>(nomes);
}
