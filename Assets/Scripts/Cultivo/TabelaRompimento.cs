using UnityEngine;

// O que cada rompimento de reino aceita: os 4 minérios e as 4 plantas da
// faixa (baixo, médio, alto, supremo), as sementes dessas plantas, as
// receitas das pílulas de avanço e os pergaminhos que ensinam cada receita.
// O asset fica em Resources/TabelaRompimento e é montado pelo menu
// Ferramentas/Cultivo/Criar Rompimentos (Editor/ArteRompimento.cs).
public class TabelaRompimento : ScriptableObject
{
    public const int AndaresPorReino = 20;

    [System.Serializable]
    public class Conjunto
    {
        public int reinoDestino;                                // 2 = Sangue ... 5 = Meridianos
        public ItemData[] minerios = new ItemData[4];
        public ItemData[] plantas = new ItemData[4];
        public ItemData[] sementes = new ItemData[4];
        public ReceitaPilula[] receitas = new ReceitaPilula[4];
        public ItemPergaminho[] pergaminhos = new ItemPergaminho[4];

        // Último andar da faixa (o guardião que libera este rompimento).
        public int UltimoAndar => (reinoDestino - 1) * AndaresPorReino;
        public int PrimeiroAndar => UltimoAndar - AndaresPorReino + 1;
    }

    public Conjunto[] conjuntos;

    private static TabelaRompimento carregada;

    public static TabelaRompimento Carregar()
    {
        if (carregada == null) carregada = Resources.Load<TabelaRompimento>("TabelaRompimento");
        return carregada;
    }

    public Conjunto DoReino(int reinoDestino)
    {
        if (conjuntos == null) return null;
        foreach (Conjunto c in conjuntos) if (c != null && c.reinoDestino == reinoDestino) return c;
        return null;
    }

    // Conjunto da faixa do andar (andares 1-20 -> rompimento para o reino 2).
    public Conjunto DoAndar(int andar) => DoReino((Mathf.Max(1, andar) - 1) / AndaresPorReino + 2);

    public static int Categoria(ItemData[] lista, ItemData item)
    {
        if (lista == null || item == null) return -1;
        for (int i = 0; i < lista.Length; i++) if (lista[i] == item) return i;
        return -1;
    }
}
