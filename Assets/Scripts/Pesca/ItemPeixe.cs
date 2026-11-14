using System.Collections.Generic;
using UnityEngine;

// Um peixe: item comum na mochila (vende na loja) com os dados do sorteio da
// pesca e da dificuldade do minijogo. Os assets ficam em Resources/Peixes,
// gerados por Ferramentas/Itens/Criar Vara e Peixes (Editor/ArtePesca.cs).
public class ItemPeixe : ItemData
{
    [Header("Onde e quando aparece")]
    [Tooltip("Cenas onde dá para pescar este peixe (vazio = qualquer água).")]
    public string[] cenas;
    [Tooltip("Hora em que começa a aparecer (0-23). Igual a horaFim = o dia todo.")]
    public int horaInicio;
    [Tooltip("Hora em que para de aparecer (0-23; pode virar a meia-noite).")]
    public int horaFim;
    [Tooltip("Chance relativa no sorteio (comum 80, raro 10, lendário 1).")]
    public int peso = 10;

    [Header("Minijogo")]
    [Tooltip("0 = parado e fácil, 1 = foge muito e rápido.")]
    [Range(0f, 1f)] public float dificuldade = 0.3f;

    [TextArea] public string descricao;

    public bool PodeAparecer(string cena, int hora)
    {
        if (cenas != null && cenas.Length > 0 && System.Array.IndexOf(cenas, cena) < 0) return false;
        if (horaInicio == horaFim) return true;
        return horaInicio < horaFim ? hora >= horaInicio && hora < horaFim : hora >= horaInicio || hora < horaFim;
    }

    private static ItemPeixe[] todos;

    public static ItemPeixe[] Todos => todos ??= Resources.LoadAll<ItemPeixe>("Peixes");

    // Sorteia um peixe que aparece nesta cena e nesta hora, pelo peso.
    public static ItemPeixe Sortear(string cena, int hora)
    {
        var possiveis = new List<ItemPeixe>();
        int total = 0;
        foreach (ItemPeixe p in Todos)
        {
            if (!p.PodeAparecer(cena, hora)) continue;
            possiveis.Add(p);
            total += Mathf.Max(0, p.peso);
        }
        if (total <= 0) return null;
        int sorteio = Random.Range(0, total);
        foreach (ItemPeixe p in possiveis)
        {
            sorteio -= Mathf.Max(0, p.peso);
            if (sorteio < 0) return p;
        }
        return possiveis[0];
    }
}
