using System.Collections.Generic;
using UnityEngine;

// Bichos da floresta, só para dar vida à mata: a cada entrada no mapa aparecem
// umas poucas lebres e cervos, sorteados entre os lugares livres no meio do mato
// que o GeradorEscola marcou (fora da trilha). São animais comuns e neutros, nada de
// feras da masmorra: só brigam com quem bate neles. Ao morrerem soltam núcleo e
// cristal, com chance baixa (o tomo continua só na masmorra).
public class BichosDaFloresta : MonoBehaviour
{
    private const int Nivel = 1;
    private const int MinimoLebres = 3, MaximoLebres = 5;
    private const int MinimoCervos = 1, MaximoCervos = 2;

    public Vector2[] pontos;
    public Material materialDrops;

    private readonly List<EnemyHealth> vivos = new List<EnemyHealth>();

    private void Start()
    {
        if (pontos == null) return;

        var livres = new List<Vector2>(pontos);
        Soltar("Inimigos/Lebre", Random.Range(MinimoLebres, MaximoLebres + 1), livres);
        Soltar("Inimigos/Cervo", Random.Range(MinimoCervos, MaximoCervos + 1), livres);
    }

    private void Soltar(string prefab, int quantidade, List<Vector2> livres)
    {
        GameObject bicho = Resources.Load<GameObject>(prefab);
        if (bicho == null) return;

        for (int i = 0; i < quantidade && livres.Count > 0; i++)
        {
            int sorteado = Random.Range(0, livres.Count);
            Criar(bicho, livres[sorteado]);
            livres.RemoveAt(sorteado);
        }
    }

    private void Criar(GameObject prefab, Vector2 posicao)
    {
        GameObject bicho = GerenciadorMasmorra.InstanciarInimigo(prefab, posicao, Nivel, transform);
        vivos.Add(bicho.GetComponent<EnemyHealth>());
    }

    private void Update()
    {
        for (int i = vivos.Count - 1; i >= 0; i--)
        {
            EnemyHealth vida = vivos[i];
            if (vida != null && !vida.IsDead) continue;
            if (vida != null) GerenciadorMasmorra.SortearDrops(vida, transform, materialDrops);
            vivos.RemoveAt(i);
        }
    }
}
