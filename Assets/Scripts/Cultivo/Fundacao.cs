using System;
using System.Collections.Generic;
using UnityEngine;

// Categoria de um material de rompimento (minério ou planta) e das pílulas
// de avanço feitas com eles.
public enum CategoriaMaterial { Baixo, Medio, Alto, Supremo }

// Um rompimento de reino como ficou gravado: com que categoria de minério,
// de planta e, se foi por pílula, quanto Poder ela deu.
[Serializable]
public class EntradaFundacao
{
    public int reino;             // reino de destino (2 = Sangue ... 5 = Meridianos)
    public int minerio;           // CategoriaMaterial
    public int planta;            // CategoriaMaterial
    public float poderPilula;     // 0 = cru; 0,2 = +20% de dano

    public bool Celestial => minerio == (int)CategoriaMaterial.Supremo && planta == (int)CategoriaMaterial.Supremo;

    public string Descricao
    {
        get
        {
            string texto = $"corpo {Fundacao.NomeCategoria(minerio).ToLower()}, Qi {Fundacao.NomeCategoria(planta).ToLower()}";
            if (poderPilula > 0f) texto += $", +{Mathf.RoundToInt(poderPilula * 100f)}% de dano";
            return texto;
        }
    }
}

// A Fundação: cada rompimento de reino deixa um multiplicador permanente,
// que vale sobre tudo o que vem depois (por isso nunca perde o valor).
//   minério -> vida e estamina máximas; planta -> Qi máximo;
//   pílula de avanço -> também o dano.
// Fator por categoria: baixo x1,05, médio x1,12, alto x1,22, supremo x1,35.
// Dois supremos no mesmo rompimento = Fundação Celestial (+8% em tudo).
// A escolha não se desfaz: só a Pílula da Reforja da Fundação (reino 8,
// ainda não existe) vai deixar refazer um rompimento antigo.
public static class Fundacao
{
    public static readonly float[] FatorCategoria = { 1.05f, 1.12f, 1.22f, 1.35f };
    public static readonly int[] QuantidadePedida = { 20, 10, 3, 1 };
    public static readonly float[] PoderPilulaCategoria = { 0.03f, 0.06f, 0.12f, 0.20f };
    public static readonly float[] MultQualidade = { 0.5f, 1f, 1.25f, 1.5f };   // Inferior, Comum, Superior, Perfeita
    public const float BonusCelestial = 1.08f;

    private static readonly string[] Nomes = { "Baixo", "Médio", "Alto", "Supremo" };
    public static readonly Color[] CoresCategoria =
    {
        new Color32(200, 190, 170, 255),
        new Color32(120, 210, 170, 255),
        new Color32(120, 170, 255, 255),
        new Color32(255, 204, 90, 255),
    };

    private static readonly List<EntradaFundacao> entradas = new List<EntradaFundacao>();

    public static IReadOnlyList<EntradaFundacao> Entradas => entradas;
    public static EntradaFundacao Ultima => entradas.Count > 0 ? entradas[entradas.Count - 1] : null;

    public static string NomeCategoria(int categoria) => Nomes[Mathf.Clamp(categoria, 0, Nomes.Length - 1)];
    public static string NomeCategoria(CategoriaMaterial categoria) => NomeCategoria((int)categoria);

    public static float Fator(int categoria) => FatorCategoria[Mathf.Clamp(categoria, 0, FatorCategoria.Length - 1)];

    // Poder (dano) que uma pílula de avanço dá: categoria x qualidade.
    public static float PoderDaPilula(CategoriaMaterial categoria, QualidadePilula qualidade) =>
        PoderPilulaCategoria[(int)categoria] * MultQualidade[(int)qualidade];

    public static float MultCorpo
    {
        get
        {
            float m = 1f;
            foreach (EntradaFundacao e in entradas) m *= Fator(e.minerio) * (e.Celestial ? BonusCelestial : 1f);
            return m;
        }
    }

    public static float MultQi
    {
        get
        {
            float m = 1f;
            foreach (EntradaFundacao e in entradas) m *= Fator(e.planta) * (e.Celestial ? BonusCelestial : 1f);
            return m;
        }
    }

    public static float MultPoder
    {
        get
        {
            float m = 1f;
            foreach (EntradaFundacao e in entradas) m *= (1f + Mathf.Max(0f, e.poderPilula)) * (e.Celestial ? BonusCelestial : 1f);
            return m;
        }
    }

    public static bool TemCelestial
    {
        get
        {
            foreach (EntradaFundacao e in entradas) if (e.Celestial) return true;
            return false;
        }
    }

    public static void Registrar(int reino, CategoriaMaterial minerio, CategoriaMaterial planta, float poderPilula)
    {
        entradas.RemoveAll(e => e.reino == reino);
        entradas.Add(new EntradaFundacao { reino = reino, minerio = (int)minerio, planta = (int)planta, poderPilula = poderPilula });
        entradas.Sort((a, b) => a.reino.CompareTo(b.reino));
    }

    public static void Resetar() => entradas.Clear();

    public static void Carregar(List<EntradaFundacao> salvas)
    {
        entradas.Clear();
        if (salvas == null) return;
        foreach (EntradaFundacao e in salvas)
        {
            if (e != null) entradas.Add(new EntradaFundacao { reino = e.reino, minerio = e.minerio, planta = e.planta, poderPilula = e.poderPilula });
        }
        entradas.Sort((a, b) => a.reino.CompareTo(b.reino));
    }

    public static List<EntradaFundacao> Exportar()
    {
        var copia = new List<EntradaFundacao>();
        foreach (EntradaFundacao e in entradas)
        {
            copia.Add(new EntradaFundacao { reino = e.reino, minerio = e.minerio, planta = e.planta, poderPilula = e.poderPilula });
        }
        return copia;
    }
}
