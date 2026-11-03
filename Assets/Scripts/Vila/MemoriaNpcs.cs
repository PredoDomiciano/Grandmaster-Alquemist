using System.Collections.Generic;

// O que cada morador lembra do jogador: em quantos dias diferentes vocês
// conversaram. Conversar em dias diferentes libera, aos poucos, as falas
// secretas de cada um (a história oculta da vila). Salvo no jogo.json.
public static class MemoriaNpcs
{
    private static readonly Dictionary<string, NpcSalvo> dados = new Dictionary<string, NpcSalvo>();

    public static int DiasConversados(string id) => dados.TryGetValue(id, out NpcSalvo n) ? n.diasConversados : 0;

    // Chamado a cada conversa; só conta uma vez por dia do jogo. Devolve true
    // se esta foi a primeira conversa de hoje com esse morador.
    public static bool RegistrarConversa(string id)
    {
        int hoje = TimeManager.Instance != null ? TimeManager.Instance.day : 1;
        if (!dados.TryGetValue(id, out NpcSalvo n))
        {
            n = new NpcSalvo { id = id, ultimoDia = -1 };
            dados[id] = n;
        }
        if (n.ultimoDia == hoje) return false;
        n.ultimoDia = hoje;
        n.diasConversados++;
        return true;
    }

    public static List<NpcSalvo> Exportar() => new List<NpcSalvo>(dados.Values);

    public static void Importar(List<NpcSalvo> lista)
    {
        dados.Clear();
        if (lista == null) return;
        foreach (NpcSalvo n in lista)
        {
            if (n != null && !string.IsNullOrEmpty(n.id)) dados[n.id] = n;
        }
    }
}
