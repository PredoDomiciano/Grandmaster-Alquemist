using UnityEngine;

// Quais minérios aparecem em cada faixa de andares da mina. Cada faixa de 20
// andares tem os próprios 3 minérios (comum, médio e a gema espiritual rara),
// e nenhum se repete em outra faixa: descer é ver materiais novos.
// O asset fica em Resources/TabelaMinerios e é montado pelo menu
// Ferramentas/Masmorra/Criar Minérios das Faixas (ArteMineriosFaixas.cs).
public class TabelaMinerios : ScriptableObject
{
    [System.Serializable]
    public class Minerio
    {
        public string nome;
        public Sprite[] sprites;        // variações do bloco de rocha
        public GameObject drop;         // o que cai ao quebrar (prefab com CollectibleItem)
        public int peso = 1;            // chance relativa dentro da faixa
        public bool brilha;             // ganha uma luz em volta
        public Color luz = Color.white;
        public int aPartirDoAndar;      // 0 = a faixa toda; o supremo só nos últimos andares
    }

    [System.Serializable]
    public class Faixa
    {
        public int ateAndar;            // último andar da faixa (20, 40, ...)
        public Minerio[] minerios;
    }

    public Faixa[] faixas;

    private static TabelaMinerios carregada;

    public static TabelaMinerios Carregar()
    {
        if (carregada == null) carregada = Resources.Load<TabelaMinerios>("TabelaMinerios");
        return carregada;
    }

    private static int Peso(Minerio m, int andar) => andar >= m.aPartirDoAndar ? Mathf.Max(0, m.peso) : 0;

    public Faixa FaixaDoAndar(int andar)
    {
        if (faixas == null || faixas.Length == 0) return null;
        foreach (Faixa f in faixas)
        {
            if (andar <= f.ateAndar) return f;
        }
        return faixas[faixas.Length - 1];
    }

    // Sorteia um minério da faixa pelo peso (usa o Random da masmorra, que
    // já vem com a semente do andar).
    public Minerio Sortear(int andar)
    {
        Faixa f = FaixaDoAndar(andar);
        if (f == null || f.minerios == null || f.minerios.Length == 0) return null;
        int total = 0;
        foreach (Minerio m in f.minerios) total += Peso(m, andar);
        int sorteio = Random.Range(0, Mathf.Max(1, total));
        foreach (Minerio m in f.minerios)
        {
            sorteio -= Peso(m, andar);
            if (sorteio < 0) return m;
        }
        return f.minerios[0];
    }
}
