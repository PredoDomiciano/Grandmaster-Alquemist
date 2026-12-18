using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Quando a MainVillage carrega, cria os moradores (BancoNpcs) sem precisar
// mexer na cena: cada um ganha uma casa (a porta de uma das casas da vila),
// as ruas para andar e o mesmo material da jogadora (luz do dia e da noite).
// Os mestres das escolas nascem dentro dos dojos: Yun Feng na Floresta, Tie Shan
// na Montanha de Ferro e Lan Yue no Lago da Lua Azul (cenas e dojos montados pelo
// Editor/GeradorAreasEscolas e GeradorEscola).
public static class PovoarVila
{
    private const string CenaVila = "MainVillage";
    private const string CenaEscola = "Floresta";
    private const string CenaMontanha = "MontanhaFerro";
    private const string CenaLago = "LagoLuaAzul";
    private const string GrupoCasas = "VilaPrincipal_Gerada/Casas";
    private const float FracaoPortaCasa = 0.44f;   // a fachada fica à esquerda do desenho

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Registrar()
    {
        SceneManager.sceneLoaded += (cena, modo) =>
        {
            if (cena.name == CenaVila) Povoar();
            if (cena.name == CenaEscola) CriarMestre(BancoNpcs.MestreEspada);
            if (cena.name == CenaMontanha) CriarMestre(BancoNpcs.MestreCorpo);
            if (cena.name == CenaLago) CriarMestre(BancoNpcs.MestreElementos);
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
            if (dados.PontoEntrada.HasValue)
            {
                casa = dados.PontoEntrada.Value;   // o lojista mora nos fundos da loja
            }
            else if (dados.Papel == PapelNpc.Mestre || casas.Count == 0)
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
    }

    // O mestre fica sempre no estrado, dentro do dojo da própria cena.
    private static void CriarMestre(DadosNpc dados)
    {
        var go = new GameObject("NPC");
        go.AddComponent<Rigidbody2D>();
        go.AddComponent<NpcVila>().Iniciar(dados, CaminhosVila.DaCena(), dados.PontoTrabalho, MaterialDaJogadora());
    }

    // As portas das casas da vila, pelo desenho de cada uma; o morador para um
    // pouco à frente da porta, na rua.
    private static List<Vector2> PortasDasCasas()
    {
        var portas = new List<Vector2>();
        GameObject grupo = GameObject.Find(GrupoCasas);
        if (grupo == null) return portas;

        foreach (Transform casa in grupo.transform)
        {
            SpriteRenderer sr = casa.GetComponentInChildren<SpriteRenderer>();
            if (sr == null) continue;
            Bounds b = sr.bounds;
            portas.Add(new Vector2(b.min.x + b.size.x * FracaoPortaCasa, b.min.y - 0.4f));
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
}
