using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

// Ruas da vila como um grafo de células (Tilemap "Road"): os moradores andam
// de célula em célula pelo caminho mais curto (busca em largura), então não
// atravessam casas nem árvores. Montado uma vez por cena.
public class CaminhosVila
{
    private readonly Tilemap ruas;
    private readonly HashSet<Vector3Int> celulas = new HashSet<Vector3Int>();
    private readonly List<Vector3Int> lista = new List<Vector3Int>();

    private static readonly Vector3Int[] Vizinhos =
    {
        Vector3Int.up, Vector3Int.down, Vector3Int.left, Vector3Int.right,
    };

    public bool Valido => celulas.Count > 0;

    public CaminhosVila(Tilemap tilemapRuas)
    {
        ruas = tilemapRuas;
        if (ruas == null) return;
        BoundsInt limites = ruas.cellBounds;
        foreach (Vector3Int c in limites.allPositionsWithin)
        {
            if (ruas.HasTile(c))
            {
                celulas.Add(c);
                lista.Add(c);
            }
        }
    }

    public static CaminhosVila DaCena()
    {
        foreach (Tilemap t in Object.FindObjectsByType<Tilemap>())
        {
            if (t.name == "Road") return new CaminhosVila(t);
        }
        return new CaminhosVila(null);
    }

    public Vector2 Centro(Vector3Int c) => ruas.GetCellCenterWorld(c);

    public Vector2 PontoAleatorio() => Valido ? Centro(lista[Random.Range(0, lista.Count)]) : Vector2.zero;

    // Célula de rua mais próxima de um ponto do mundo.
    public Vector3Int MaisProxima(Vector2 ponto)
    {
        Vector3Int alvo = ruas.WorldToCell(ponto);
        if (celulas.Contains(alvo)) return alvo;
        Vector3Int melhor = alvo;
        int menor = int.MaxValue;
        foreach (Vector3Int c in lista)
        {
            int d = Mathf.Abs(c.x - alvo.x) + Mathf.Abs(c.y - alvo.y);
            if (d < menor) { menor = d; melhor = c; }
        }
        return melhor;
    }

    // Pontos (centros de célula) de "de" até "para" pelas ruas, terminando no
    // próprio destino. Sem ruas ou sem ligação: vai em linha reta.
    public List<Vector2> Caminho(Vector2 de, Vector2 para)
    {
        var pontos = new List<Vector2>();
        if (!Valido)
        {
            pontos.Add(para);
            return pontos;
        }

        Vector3Int inicio = MaisProxima(de), fim = MaisProxima(para);
        var anterior = new Dictionary<Vector3Int, Vector3Int> { [inicio] = inicio };
        var fila = new Queue<Vector3Int>();
        fila.Enqueue(inicio);
        while (fila.Count > 0)
        {
            Vector3Int atual = fila.Dequeue();
            if (atual == fim) break;
            foreach (Vector3Int v in Vizinhos)
            {
                Vector3Int prox = atual + v;
                if (celulas.Contains(prox) && !anterior.ContainsKey(prox))
                {
                    anterior[prox] = atual;
                    fila.Enqueue(prox);
                }
            }
        }

        if (anterior.ContainsKey(fim))
        {
            var celulasCaminho = new List<Vector3Int>();
            for (Vector3Int c = fim; c != inicio; c = anterior[c]) celulasCaminho.Add(c);
            celulasCaminho.Add(inicio);
            celulasCaminho.Reverse();
            // Pula células em linha reta para o andar não ficar "travado".
            for (int i = 0; i < celulasCaminho.Count; i++)
            {
                bool ponta = i == 0 || i == celulasCaminho.Count - 1;
                if (ponta || (celulasCaminho[i + 1] - celulasCaminho[i]) != (celulasCaminho[i] - celulasCaminho[i - 1]))
                {
                    pontos.Add(Centro(celulasCaminho[i]));
                }
            }
        }
        pontos.Add(para);
        return pontos;
    }
}
