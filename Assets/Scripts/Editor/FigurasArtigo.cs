#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

// Tira, sozinho e no Play, os prints das figuras do artigo do TG em Full HD (Prints/fig_*.png).
// Disparo: Temp/figuras.txt com um comando (ou vários, um por linha):
//   criacao  = (com a cena MainMenu no Play) abre a tela de criação com a Cultivadora escolhida
//   vila     = interface com as barras de Qi e cultivo e a conversa com um morador
//   escola   = salão da Escola da Espada com a mestra e o pátio da escola
//   pesca    = boia na água e o minijogo de puxar o peixe, na fazenda
//   guardiao = combate contra o guardião do andar 60
//   biomas   = um andar de cada bioma (5, 25, 45, 65 e 85)
// Mexe no estado do jogo (cultivo, escola, andar da mina): faça cópia dos saves antes.
// Resultado de cada passo em Prints/figuras.txt.
[InitializeOnLoad]
public static class FigurasArtigo
{
    private static readonly string Gatilho = Path.Combine(Directory.GetCurrentDirectory(), "Temp", "figuras.txt");
    private static readonly string Saida = Path.Combine(Directory.GetCurrentDirectory(), "Prints", "figuras.txt");
    private static bool rodando;

    static FigurasArtigo() { EditorApplication.update += Vigiar; }

    private static void Vigiar()
    {
        if (rodando || !Application.isPlaying || !File.Exists(Gatilho)) return;
        string[] comandos = File.ReadAllLines(Gatilho).Select(l => l.Trim().ToLowerInvariant()).Where(l => l.Length > 0).ToArray();
        File.Delete(Gatilho);
        Rodar(comandos);
    }

    private static async void Rodar(string[] comandos)
    {
        rodando = true;
        try
        {
            foreach (string c in comandos)
            {
                Log($"== {c} ({DateTime.Now:HH:mm:ss}) ==");
                try
                {
                    switch (c)
                    {
                        case "criacao": await Criacao(); break;
                        case "vila": await Vila(); break;
                        case "escola": await Escola(); break;
                        case "pesca": await Pesca(); break;
                        case "guardiao": await Guardiao(60); break;
                        case "biomas": foreach (int a in new[] { 5, 25, 45, 65, 85 }) await Bioma(a); break;
                        default: Log("comando desconhecido"); break;
                    }
                }
                catch (Exception e) { Log("FALHA " + e); }
            }
        }
        finally { rodando = false; Log("== fim =="); }
    }

    // ---------- passos ----------
    private static async Awaitable Criacao()
    {
        TelaCriarPersonagem.Abrir("MainFarm");
        await Esperar(1f);
        var tela = UnityEngine.Object.FindAnyObjectByType<TelaCriarPersonagem>();
        typeof(TelaCriarPersonagem).GetMethod("EscolherSkin", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(tela, new object[] { 1 });
        await Esperar(1.2f);
        await Print("fig_criacao");
    }

    private static async Awaitable Vila()
    {
        await Carregar("MainVillage");
        Fortalecer();
        Escolas.Entrar(EscolaMarcial.Espada, true);
        Escolas.AprenderTodas();
        Fortalecer();   // a escola muda a vida máxima: cura de novo
        // um morador na rua (fora dos interiores), de preferência perto da praça
        NpcVila npc = UnityEngine.Object.FindObjectsByType<NpcVila>(FindObjectsSortMode.None)
            .Where(n => n.transform.position.y < 150f && n.Dados != null && n.Dados.Papel == PapelNpc.Morador)
            .OrderBy(n => n.Dados.Id == "zhao_xiu" ? 0 : n.Dados.Id == "chen_bo" ? 1 : n.Dados.Id == "mei_lin" ? 2 : 3).FirstOrDefault();
        if (npc == null) { Log("FALHA nenhum morador na rua"); return; }
        npc.enabled = false;   // fica parado no lugar durante os prints (senão segue a rotina e entra em casa)
        Perto(npc.transform.position);
        await Esperar(1.2f);
        Perto(npc.transform.position);
        await Esperar(0.4f);
        await Print("fig_interface");
        DialogoNpc.Abrir(npc.Dados.Nome, npc.Dados.Titulo, new List<string> { npc.Dados.Falas[Mathf.Min(1, npc.Dados.Falas.Length - 1)] }, null);
        await Esperar(1.2f);
        await Print("fig_morador");
        Log("morador: " + npc.Dados.Nome);
    }

    private static async Awaitable Escola()
    {
        await Carregar("Floresta");
        Fortalecer();
        NpcVila mestra = UnityEngine.Object.FindObjectsByType<NpcVila>(FindObjectsSortMode.None).FirstOrDefault(n => n.Dados != null && n.Dados.Id == "yun_feng");
        if (mestra != null) { Perto(mestra.transform.position); await Esperar(1.5f); Perto(mestra.transform.position); await Esperar(0.4f); await Print("fig_escola_salao"); }
        else Log("FALHA mestra não encontrada");
        // o pátio: o meio dos muros e colunas da escola (as peças fora dos interiores)
        Vector3[] pecas = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)
            .Where(t => (t.name.StartsWith("Escola_Muro") || t.name.StartsWith("Escola_Coluna")) && t.position.y < 150f).Select(t => t.position).ToArray();
        if (pecas.Length > 0)
        {
            Vector3 meio = new Vector3(pecas.Average(p => p.x), pecas.Average(p => p.y), 0f);
            Player p = Jogadora();
            p.transform.position = new Vector3(meio.x, meio.y - 2f, p.transform.position.z);
            p.Olhar(Vector2.up);
            await Esperar(1.5f);
            await Print("fig_escola_patio");
            Log($"pátio em {meio}");
        }
        else Log("FALHA peças da escola não encontradas");
    }

    private static async Awaitable Pesca()
    {
        await Carregar("MainFarm");
        Fortalecer();
        Player p = Jogadora();
        p.transform.position = new Vector3(19.4f, 4f, p.transform.position.z);
        p.Olhar(Vector2.right);
        await Esperar(0.6f);
        var vara = Resources.Load<ItemFerramenta>("Ferramentas/VaraPesca");
        Pescaria pescaria = p.GetComponent<Pescaria>() ?? p.gameObject.AddComponent<Pescaria>();
        pescaria.Usar(vara);
        await Esperar(2.2f);
        await Print("fig_pesca_boia");
        ItemPeixe peixe = ItemPeixe.Todos.FirstOrDefault(x => x.name.Contains("Dourada")) ?? ItemPeixe.Todos.FirstOrDefault();
        MinigamePesca.Abrir(peixe, _ => { });
        await Esperar(1.6f);
        await Print("fig_pesca_minijogo");
        var mg = UnityEngine.Object.FindAnyObjectByType<MinigamePesca>();
        if (mg != null) UnityEngine.Object.Destroy(mg.gameObject);
        Time.timeScale = 1f;
    }

    private static async Awaitable Guardiao(int andar)
    {
        await IrAoAndar(andar);
        Fortalecer();
        await Esperar(1f);
        EnemyHealth chefe = UnityEngine.Object.FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None).OrderByDescending(e => e.MaxHealth).FirstOrDefault();
        if (chefe == null) { Log("FALHA guardião não encontrado"); return; }
        Jogadora().transform.position = chefe.transform.position + new Vector3(0f, -3.2f, 0f);
        Jogadora().Olhar(Vector2.up);
        await Esperar(2.5f);
        await Print($"fig_guardiao_{andar}_a");
        await Esperar(2.5f);
        await Print($"fig_guardiao_{andar}_b");
        Log($"guardião: {chefe.name} ({chefe.MaxHealth} de vida)");
    }

    private static async Awaitable Bioma(int andar)
    {
        await IrAoAndar(andar);
        Fortalecer();
        await Esperar(1.5f);
        await Print($"fig_bioma_{andar}");
    }

    // ---------- ajudas ----------
    private static Player Jogadora() => UnityEngine.Object.FindAnyObjectByType<Player>();

    // Cultivo no 4º reino e vida cheia: as barras de Qi e cultivo aparecem e ela aguenta o guardião.
    private static void Fortalecer()
    {
        if (Cultivo.Nivel < 30) Cultivo.Carregar(30, Cultivo.QiNecessario * 0.6f);
        var vida = UnityEngine.Object.FindAnyObjectByType<PlayerHealth>();
        if (vida != null) vida.Heal(vida.MaxHealth);
    }

    // Põe a jogadora logo abaixo do alvo, olhando para ele.
    private static void Perto(Vector3 alvo)
    {
        Player p = Jogadora();
        p.transform.position = new Vector3(alvo.x, alvo.y - 1.3f, p.transform.position.z);
        p.Olhar(Vector2.up);
    }

    private static async Awaitable Carregar(string cena)
    {
        SceneManager.LoadScene(cena);
        float fim = Time.realtimeSinceStartup + 15f;
        await Awaitable.NextFrameAsync();
        while (Time.realtimeSinceStartup < fim && (SceneManager.GetActiveScene().name != cena || Jogadora() == null)) await Awaitable.NextFrameAsync();
        await Esperar(2.5f);
    }

    private static async Awaitable IrAoAndar(int andar)
    {
        PersistenciaMasmorra.Dados.andarAtual = andar;
        await Carregar("Masmorra");
        await Esperar(1f);
    }

    private static async Awaitable Esperar(float segundos)
    {
        float fim = Time.realtimeSinceStartup + segundos;
        while (Time.realtimeSinceStartup < fim) await Awaitable.NextFrameAsync();
    }

    private static async Awaitable Print(string nome)
    {
        Directory.CreateDirectory("Prints");
        string arq = Path.Combine("Prints", nome + ".png");
        ScreenCapture.CaptureScreenshot(arq);
        await Esperar(0.6f);
        Log("OK    " + arq);
    }

    private static void Log(string texto)
    {
        Debug.Log("[Figuras] " + texto);
        Directory.CreateDirectory("Prints");
        File.AppendAllText(Saida, texto + Environment.NewLine);
    }
}
#endif
