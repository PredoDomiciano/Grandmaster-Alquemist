using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// Quando a MainVillage carrega, cria os moradores (BancoNpcs) sem precisar
// mexer na cena: cada um ganha uma casa (a porta de uma das casas da vila),
// as ruas para andar e o mesmo material da jogadora (luz do dia e da noite).
// Também põe a placa da loja na barraca do Wang Fu.
public static class PovoarVila
{
    private const string CenaVila = "MainVillage";
    private static readonly Vector2 PosicaoPlacaLoja = new Vector2(10.4f, 21.4f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Registrar()
    {
        SceneManager.sceneLoaded += (cena, modo) =>
        {
            if (cena.name == CenaVila) Povoar();
        };
    }

    private static void Povoar()
    {
        CaminhosVila ruas = CaminhosVila.DaCena();
        List<Vector2> casas = PortasDasCasas();
        Material material = MaterialDaJogadora();

        var raiz = new GameObject("Moradores").transform;
        int proximaCasa = 0;
        foreach (DadosNpc dados in BancoNpcs.Todos)
        {
            Vector2 casa;
            if (dados.Papel == PapelNpc.Mestre || casas.Count == 0)
            {
                casa = dados.PontoTrabalho;   // o Mestre não tem casa: some onde está
            }
            else
            {
                casa = casas[proximaCasa % casas.Count];
                proximaCasa++;
            }

            var go = new GameObject("NPC");
            go.transform.SetParent(raiz, false);
            go.AddComponent<Rigidbody2D>();
            go.AddComponent<NpcVila>().Iniciar(dados, ruas, casa, material);
        }

        CriarPlacaLoja();
    }

    // As portas das casas (PortaInterior na área da vila); o morador para um
    // pouco à frente da porta, na rua.
    private static List<Vector2> PortasDasCasas()
    {
        var portas = new List<Vector2>();
        foreach (PortaInterior p in Object.FindObjectsByType<PortaInterior>())
        {
            Vector2 pos = p.transform.position;
            if (Mathf.Abs(pos.x) < 70f && pos.y > -30f && pos.y < 45f) portas.Add(pos + new Vector2(0f, -0.7f));
        }
        portas.Sort((a, b) => a.x.CompareTo(b.x));
        return portas;
    }

    private static Material MaterialDaJogadora()
    {
        GameObject jogadora = GameObject.FindGameObjectWithTag("Player");
        SpriteRenderer sr = jogadora != null ? jogadora.GetComponentInChildren<SpriteRenderer>() : null;
        return sr != null ? sr.sharedMaterial : null;
    }

    private static void CriarPlacaLoja()
    {
        var go = new GameObject("Placa da Loja");
        go.transform.position = PosicaoPlacaLoja;
        var t = go.AddComponent<TextMeshPro>();
        t.font = TemaUI.Fonte;
        t.text = "Loja do Wang Fu";
        t.fontSize = 3.6f;
        t.fontStyle = FontStyles.Bold;
        t.alignment = TextAlignmentOptions.Center;
        t.color = TemaUI.Ouro;
        t.outlineWidth = 0.3f;
        t.outlineColor = new Color32(40, 14, 10, 255);
        t.rectTransform.sizeDelta = new Vector2(6f, 1f);
        t.sortingOrder = 30;
    }
}
