using UnityEngine;

// Configuração de um andar em função da profundidade (1 a 100). Andares mais
// fundos são maiores e têm mais minérios e inimigos. Os andares de desafio
// (10, 20, 30...) usam ParaArena: tamanho fixo, sem minérios nem inimigos
// comuns (só o guardião, criado pelo GerenciadorMasmorra).
public struct ParametrosAndar
{
    public const int AndarMaximo = 100;

    public int Andar;
    public int Largura;
    public int Altura;
    public bool Arena;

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
            Largura = Mathf.RoundToInt(Mathf.Lerp(72f, 120f, t)),
            Altura = Mathf.RoundToInt(Mathf.Lerp(54f, 84f, t)),
            AreaMinimaPct = 0.25f,
            MaiorRegiaoMinimaPct = 0.95f,
            Minerios = 12 + andar / 4,
            Inimigos = Mathf.Min(5 + andar / 5, 20),
            Baus = 1 + andar / 25,
        };

        p.DistanciaMinima = Mathf.RoundToInt(Mathf.Max(p.Largura, p.Altura) * 0.6f);
        p.Luzes = (p.Largura * p.Altura) / 220;
        p.Decoracoes = (p.Largura * p.Altura) / 170;
        return p;
    }

    public static ParametrosAndar ParaArena(int andar)
    {
        var p = new ParametrosAndar
        {
            Andar = andar,
            Arena = true,
            Largura = GeradorArena.Largura,
            Altura = GeradorArena.Altura,
            AreaMinimaPct = 0.2f,
            MaiorRegiaoMinimaPct = 0.95f,
            Minerios = 0,
            Inimigos = 0,
            Baus = 0,
            Luzes = 12,
            Decoracoes = 6,
        };
        p.DistanciaMinima = 30;
        return p;
    }
}
