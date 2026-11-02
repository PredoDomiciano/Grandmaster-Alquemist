using UnityEngine;

// Configuração de um andar em função da profundidade (1 a 100). Andares mais
// fundos são maiores e têm mais minérios e inimigos.
public struct ParametrosAndar
{
    public const int AndarMaximo = 100;

    public int Andar;
    public int Largura;
    public int Altura;

    // Validade do mapa.
    public float AreaMinimaPct;        // fração mínima da grade que precisa ser chão
    public float MaiorRegiaoMinimaPct; // fração do chão que precisa estar conectada
    public int DistanciaMinima;        // passos mínimos entre entrada e saída

    // Conteúdo.
    public int Minerios;
    public int Inimigos;
    public int Baus;
    public int Luzes;
    public int Decoracoes;

    public static ParametrosAndar ParaAndar(int andar)
    {
        andar = Mathf.Clamp(andar, 1, AndarMaximo);
        float t = (andar - 1) / (float)(AndarMaximo - 1);

        var p = new ParametrosAndar
        {
            Andar = andar,
            Largura = Mathf.RoundToInt(Mathf.Lerp(48f, 88f, t)),
            Altura = Mathf.RoundToInt(Mathf.Lerp(36f, 60f, t)),
            AreaMinimaPct = 0.25f,
            MaiorRegiaoMinimaPct = 0.95f,
            Minerios = 10 + andar / 4,
            Inimigos = Mathf.Min(3 + andar / 6, 18),
            Baus = 1 + andar / 25,
        };

        p.DistanciaMinima = Mathf.RoundToInt(Mathf.Max(p.Largura, p.Altura) * 0.6f);
        p.Luzes = (p.Largura * p.Altura) / 180;
        p.Decoracoes = (p.Largura * p.Altura) / 90;
        return p;
    }
}
