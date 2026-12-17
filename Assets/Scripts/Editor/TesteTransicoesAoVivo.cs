using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using System.Reflection;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Teste das trocas de cena e das portas de interior, rodando dentro do Play.
// Para cada passagem, põe a jogadora em cima da saída de verdade e mede, quadro a
// quadro: quanto tempo a tela fica preta, onde ela aparece, se a câmera ainda
// desliza depois que a tela clareia, se nasce dentro de algo sólido, se a porta de
// volta dispara sozinha e se sobra cortina, objeto duplicado ou jogo pausado.
// Disparo pelo arquivo Temp/teste_transicoes.txt (rota | portas | masmorra | tudo |
// dormir | morrer | tps | menu | resto | novojogo | habilidades | tutorial | dialogos | chuva)
// ou pelo menu Ferramentas/Testes. Resultado em Prints/teste_transicoes.txt;
// cada "PRINT:" é a deixa para o PowerShell tirar um print.
[InitializeOnLoad]
public static class TesteTransicoesAoVivo
{
    private static readonly string Gatilho = Path.Combine(Directory.GetCurrentDirectory(), "Temp", "teste_transicoes.txt");
    private static readonly string Saida = Path.Combine(Directory.GetCurrentDirectory(), "Prints", "teste_transicoes.txt");
    private static bool rodando;
    private static int ok, falhas;

    // Câmera que anda mais que isto depois de a tela clarear (com a jogadora parada) = deslizou.
    private const float DeslizeAceito = 0.25f;

    static TesteTransicoesAoVivo()
    {
        EditorApplication.update += Vigiar;
    }

    private static void Vigiar()
    {
        if (rodando || !File.Exists(Gatilho)) return;
        string teste = File.ReadAllText(Gatilho).Trim().ToLowerInvariant();
        File.Delete(Gatilho);
        Rodar(teste);
    }

    [MenuItem("Ferramentas/Testes/Transicoes - Rota entre cenas")] private static void MRota() => Rodar("rota");
    [MenuItem("Ferramentas/Testes/Transicoes - Portas de interior")] private static void MPortas() => Rodar("portas");
    [MenuItem("Ferramentas/Testes/Transicoes - Masmorra")] private static void MMasmorra() => Rodar("masmorra");

    private static async void Rodar(string teste)
    {
        if (!Application.isPlaying) { Log($"[{teste}] precisa estar no Play"); return; }
        rodando = true;
        ok = falhas = 0;
        // As caixas de tutorial pausam o jogo: desligadas nos testes de transição.
        bool tutorialAntes = Tutorial.Ligado;
        if (teste != "tutorial" && teste != "novojogo")
        {
            Tutorial.Ligado = false;
            for (int i = 0; i < 40 && Tutorial.IdAberto != null; i++) { Tutorial.AvancarTeste(); await Awaitable.NextFrameAsync(); }
        }
        Log($"== {teste} ({DateTime.Now:HH:mm:ss}) ==");
        try
        {
            switch (teste)
            {
                case "rota": await Rota(); break;
                case "portas": await Portas(); break;
                case "masmorra": await Masmorra(); break;
                case "tudo": await Rota(); await Portas(); await Masmorra(); break;
                case "camera": Cameras(); break;
                case "dormir": await Dormir(); break;
                case "morrer": await Morrer(); break;
                case "tps": await Tps(); break;
                case "menu": await Menu(); break;
                case "resto": await Dormir(); await Morrer(); await Tps(); await Menu(); break;
                case "novojogo": await NovoJogo(); break;
                case "habilidades": await Habilidades(); break;
                case "tutorial": await TesteTutorial(); break;
                case "dialogos": await Dialogos(); break;
                case "chuva": await Chuva(); break;
                case "ligartutorial": break;   // só deixa os tutoriais ligados de novo
                default: Log("teste desconhecido: " + teste); break;
            }
        }
        catch (Exception e) { Falha("exceção: " + e); }
        Tutorial.Ligado = tutorialAntes || teste == "tutorial" || teste == "ligartutorial";
        Log($"== fim de {teste}: {ok} ok, {falhas} falhas ==");
        rodando = false;
    }

    // ------------------------------------------------------------------
    // Rota: fazenda -> vila -> pedreira -> vila -> floresta -> vila -> fazenda
    // ------------------------------------------------------------------

    private static async Awaitable Rota()
    {
        if (Cena() == "MainMenu") { Falha("começar já dentro do jogo (Continuar)"); return; }
        string[] caminho = { "MainVillage", "Mines", "MainVillage", "Floresta", "MainVillage", "MainFarm" };
        if (Cena() != "MainFarm")
        {
            // Começa na fazenda para a rota ficar sempre igual.
            await PassarPorSaida("MainFarm", false);
        }
        foreach (string destino in caminho)
        {
            await PassarPorSaida(destino, true);
            if (Cena() != destino) return;   // perdida: não adianta seguir
        }
    }

    private static async Awaitable PassarPorSaida(string destino, bool medir)
    {
        string de = Cena();
        SceneTransition saida = null;
        foreach (SceneTransition s in UnityEngine.Object.FindObjectsByType<SceneTransition>())
            if (s.sceneToLoad == destino) { saida = s; break; }
        if (saida == null)
        {
            Falha($"{de}: nenhuma saída para {destino}");
            return;
        }

        string nome = $"{de} -> {destino}";
        Collider2D gatilho = saida.GetComponent<Collider2D>();
        Vector3 alvo = gatilho != null ? gatilho.bounds.center : saida.transform.position;
        await Medir(nome, () => PorJogadora(alvo + new Vector3(0f, 0.8f, 0f)), destino, medir, de);
    }

    // ------------------------------------------------------------------
    // Portas de interior (mesma cena): entra e sai de cada uma
    // ------------------------------------------------------------------

    private static async Awaitable Portas()
    {
        foreach (string cena in new[] { "MainFarm", "MainVillage", "Floresta" })
        {
            if (Cena() != cena)
            {
                if (cena == "MainFarm" && Cena() == "MainVillage" || cena == "Floresta" && Cena() == "MainVillage")
                    await PassarPorSaida(cena, false);
                else if (Cena() != "MainVillage")
                {
                    await PassarPorSaida("MainVillage", false);
                    if (cena != "MainVillage") await PassarPorSaida(cena, false);
                }
                else await PassarPorSaida(cena, false);
            }
            if (Cena() != cena) { Falha("não chegou em " + cena); return; }

            var vistas = new HashSet<PortaInterior>();
            foreach (PortaInterior porta in UnityEngine.Object.FindObjectsByType<PortaInterior>())
            {
                if (vistas.Contains(porta) || porta.Destino == null) continue;
                vistas.Add(porta);
                Collider2D gat = porta.GetComponent<Collider2D>();
                Vector3 centro = gat != null ? gat.bounds.center : porta.transform.position;
                string nome = $"{cena}: porta {Caminho(porta.transform)}";
                // Entra pela porta e anota onde chegou; a porta de volta é a mais perto dali.
                await Medir(nome, () => PorJogadora(centro + new Vector3(0f, 0.8f, 0f)), cena, true, cena);
                PortaInterior volta = MaisPerto(Jogadora().transform.position, porta);
                if (volta != null && !vistas.Contains(volta))
                {
                    vistas.Add(volta);
                    Collider2D gv = volta.GetComponent<Collider2D>();
                    Vector3 cv = gv != null ? gv.bounds.center : volta.transform.position;
                    await Medir($"{cena}: volta {Caminho(volta.transform)}", () => PorJogadora(cv + new Vector3(0f, 0.8f, 0f)), cena, true, cena);
                }
            }
        }
    }

    private static PortaInterior MaisPerto(Vector3 p, PortaInterior fora)
    {
        PortaInterior melhor = null;
        float menor = 8f * 8f;
        foreach (PortaInterior porta in UnityEngine.Object.FindObjectsByType<PortaInterior>())
        {
            if (porta == fora) continue;
            float d = (porta.transform.position - p).sqrMagnitude;
            if (d < menor) { menor = d; melhor = porta; }
        }
        return melhor;
    }

    // ------------------------------------------------------------------
    // Masmorra: pedreira -> andar 1 -> próximo andar -> sair para a pedreira
    // ------------------------------------------------------------------

    private static async Awaitable Masmorra()
    {
        if (Cena() != "Mines")
        {
            if (Cena() != "MainVillage") await PassarPorSaida("MainVillage", false);
            await PassarPorSaida("Mines", false);
        }
        if (Cena() != "Mines") { Falha("não chegou na pedreira"); return; }

        PassagemMasmorra portal = null;
        foreach (PassagemMasmorra p in UnityEngine.Object.FindObjectsByType<PassagemMasmorra>())
            if (!string.IsNullOrEmpty(p.CenaDestino)) portal = p;
        Conferir(portal != null, "portal da masmorra na pedreira");
        if (portal == null) return;

        await Medir("Mines -> Masmorra (andar 1)", () => GerenciadorMasmorra.EntrarNoAndar(portal.CenaDestino, 1), portal.CenaDestino, true, "Mines");
        if (Cena() != portal.CenaDestino) return;
        await Medir("Masmorra: andar 1 -> 2", () => GerenciadorMasmorra.Instancia.Descer(), portal.CenaDestino, true, portal.CenaDestino);
        await Medir("Masmorra -> Mines (sair)", () => GerenciadorMasmorra.Instancia.Sair(), "Mines", true, portal.CenaDestino);
        if (Cena() == "Mines")
        {
            float d = 99f;
            portal = null;
            foreach (PassagemMasmorra p in UnityEngine.Object.FindObjectsByType<PassagemMasmorra>())
                if (!string.IsNullOrEmpty(p.CenaDestino)) portal = p;
            if (portal != null) d = Vector2.Distance(Jogadora().transform.position, portal.transform.position);
            Conferir(d < 4f, $"saindo da masmorra, aparece na frente do portal ({d:0.0} de distância)");
        }
    }

    // ------------------------------------------------------------------
    // Dormir na cama da casa (fazenda)
    // ------------------------------------------------------------------

    private static async Awaitable Dormir()
    {
        await IrPara("MainFarm");
        CamaInterativa cama = UnityEngine.Object.FindAnyObjectByType<CamaInterativa>();
        Conferir(cama != null, "cama na casa da fazenda");
        if (cama == null || TimeManager.Instance == null) return;

        int dia = TimeManager.Instance.day;
        DateTime saveAntes = File.Exists(EstadoMundo.Caminho) ? File.GetLastWriteTime(EstadoMundo.Caminho) : DateTime.MinValue;
        Collider2D c = cama.GetComponent<Collider2D>();
        // Fica embaixo da cama e entra andando (o gatilho só dispara ao entrar).
        Vector3 dentro = c.bounds.center + new Vector3(0f, 0.8f, 0f);
        // Entra em casa pela porta (é ela que troca o limite da câmera para o interior).
        foreach (PortaInterior porta in UnityEngine.Object.FindObjectsByType<PortaInterior>())
            if (porta.name.Contains("entrar") && Vector2.Distance(Jogadora().transform.position, c.bounds.center) > 30f)
                typeof(PortaInterior).GetMethod("Teleportar", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(porta, new object[] { Jogadora().GetComponentInParent<Player>() });
        await Esperar(0.5f);
        PorJogadora(dentro + new Vector3(0f, -3f, 0f));
        await Esperar(0.3f);
        Player andando = Jogadora().GetComponentInParent<Player>();
        andando.Arrastar(new Vector2(0f, 4f), 0.75f);   // anda 3 unidades para cima, como se segurasse W
        float ate = Time.realtimeSinceStartup + 1.5f;
        while (!DialogoMasmorra.Aberto && Time.realtimeSinceStartup < ate) await Awaitable.NextFrameAsync();
        float fim = Time.realtimeSinceStartup + 3f;
        while (!DialogoMasmorra.Aberto && Time.realtimeSinceStartup < fim) await Awaitable.NextFrameAsync();
        Conferir(DialogoMasmorra.Aberto, "deitar na cama pergunta se quer dormir");
        if (!DialogoMasmorra.Aberto)
        {
            Collider2D pes = Jogadora().GetComponentInParent<Rigidbody2D>() != null ? Jogadora().GetComponentInParent<Rigidbody2D>().GetComponentInChildren<Collider2D>() : null;
            int camas = UnityEngine.Object.FindObjectsByType<CamaInterativa>().Length;
            Log($"   camas {camas}; cama {Caminho(cama.transform)} em {(Vector2)cama.transform.position} caixa {c.bounds.min}-{c.bounds.max} gatilho {c.isTrigger} ligada {c.enabled}/{cama.enabled}");
            Log($"   jogadora em {(Vector2)Jogadora().transform.position}; colisor {(pes != null ? pes.name + " " + pes.bounds.min + "-" + pes.bounds.max + " gatilho " + pes.isTrigger + " ligado " + pes.enabled : "nenhum")}; tocando {(pes != null && pes.IsTouching(c))}; camada {LayerMask.LayerToName(Jogadora().layer)}/{LayerMask.LayerToName(cama.gameObject.layer)} colidem {!Physics2D.GetIgnoreLayerCollision(Jogadora().layer, cama.gameObject.layer)}");
            FieldInfo campoVida = typeof(CamaInterativa).GetField("vida", BindingFlags.NonPublic | BindingFlags.Instance);
            Log($"   cama.vida = {(campoVida.GetValue(cama) as PlayerHealth != null ? "ok" : "NULA")}; TransicaoTela.EmAndamento {TransicaoTela.EmAndamento}");
            return;
        }
        Log("PRINT: pergunta de dormir");

        await Medir("dormir", () => Clicar("Dormir"), "MainFarm", false, "MainFarm");
        Conferir(TimeManager.Instance.day == dia + 1 && TimeManager.Instance.hour == 6,
            $"dormir passa para o dia seguinte às 6h (dia {dia} -> {TimeManager.Instance.day}, {TimeManager.Instance.hour}h)");
        DateTime saveDepois = File.Exists(EstadoMundo.Caminho) ? File.GetLastWriteTime(EstadoMundo.Caminho) : DateTime.MinValue;
        Conferir(saveDepois > saveAntes, "dormir salvou o jogo (jogo.json)");
        Player p = Jogadora() != null ? Jogadora().GetComponent<Player>() : null;
        Conferir(p != null && p.CanAct, "depois de dormir dá para andar");
        // O Cinemachine leva alguns segundos para calcular o limite: a câmera fugia depois disso.
        await Esperar(4f);
        Vector3 vp = Camera.main.WorldToViewportPoint(Jogadora().transform.position);
        Conferir(vp.x > 0.05f && vp.x < 0.95f && vp.y > 0.05f && vp.y < 0.95f,
            $"4 s depois de acordar a câmera continua nela (câmera em {(Vector2)Camera.main.transform.position}, ela em {(Vector2)Jogadora().transform.position})");
        Log("PRINT: 4 s depois de acordar");
        // Sai de cima da cama (senão a pergunta volta ao entrar de novo).
        PorJogadora(c.bounds.center + new Vector3(0f, -2.5f, 0f));
    }

    // ------------------------------------------------------------------
    // Morrer na masmorra: acorda na fazenda
    // ------------------------------------------------------------------

    private static async Awaitable Morrer()
    {
        await IrParaMasmorra(1);
        if (Cena() != "Masmorra") { Falha("não entrou na masmorra"); return; }
        PlayerHealth vida = Jogadora().GetComponent<PlayerHealth>();
        int dia = TimeManager.Instance != null ? TimeManager.Instance.day : 0;
        await Medir("morrer na masmorra", () => vida.TakeDamage(999999), "MainFarm", false, "Masmorra");

        GameObject eu = Jogadora();
        PlayerHealth nova = eu != null ? eu.GetComponent<PlayerHealth>() : null;
        Player p = eu != null ? eu.GetComponent<Player>() : null;
        Conferir(nova != null && !nova.IsDead && nova.CurrentHealth > 0, $"acordou viva ({(nova != null ? nova.CurrentHealth : 0)} de vida)");
        Conferir(p != null && p.CanAct, "depois de morrer dá para andar");
        Conferir(GerenciadorMasmorra.Instancia == null, "a masmorra não ficou carregada");
        if (TimeManager.Instance != null) Log($"   dia {dia} -> {TimeManager.Instance.day}, {TimeManager.Instance.hour}h");
    }

    // ------------------------------------------------------------------
    // Teleportes do menu de atalhos (F10 -> TPs)
    // ------------------------------------------------------------------

    private static async Awaitable Tps()
    {
        var lista = new (string nome, string cena, string origem, string alvo)[]
        {
            ("TP Vila (praça)", "MainVillage", null, "Poco_Chines"),
            ("TP Loja do Wang Fu", "MainVillage", null, "Loja_Wang_Fu"),
            ("TP Floresta (entrada)", "Floresta", "MainVillage", null),
            ("TP Escola de artes marciais", "Floresta", null, "Escola_Marcial|Escola"),
            ("TP Pedreira (entrada)", "Mines", "MainVillage", null),
            ("TP Portal da masmorra", "Mines", "Masmorra", null),
            ("TP Fazenda (casa)", "MainFarm", null, null),
        };
        foreach (var tp in lista)
        {
            string de = Cena();
            await Medir(tp.nome, () => Teleportar(tp.cena, tp.origem, tp.alvo), tp.cena, false, de);
            if (tp.alvo != null)
            {
                GameObject alvo = null;
                foreach (string n in tp.alvo.Split('|')) { alvo = GameObject.Find(n); if (alvo != null) break; }
                float d = alvo != null && Jogadora() != null ? Vector2.Distance(alvo.transform.position, Jogadora().transform.position) : 99f;
                Conferir(d < 7f, $"{tp.nome}: aparece perto de {tp.alvo} ({d:0.0})");
            }
        }
        string antes = Cena();
        await Medir("TP Masmorra: andar 1", () => GerenciadorMasmorra.EntrarNoAndar("Masmorra", 1), "Masmorra", false, antes);
        await IrPara("MainFarm");
    }

    // ------------------------------------------------------------------
    // Pausa -> Tela Inicial -> Continuar
    // ------------------------------------------------------------------

    private static async Awaitable Menu()
    {
        if (Cena() == "MainMenu") { Falha("começar dentro do jogo"); return; }
        string cenaJogo = Cena();
        PauseMenuController pausa = UnityEngine.Object.FindAnyObjectByType<PauseMenuController>();
        Conferir(pausa != null, "menu de pausa na cena");
        if (pausa == null) return;
        pausa.TogglePauseMenu();
        await Esperar(0.6f);
        Conferir(PauseMenuController.Aberto && Time.timeScale == 0f, "Esc/pausa abre e congela o jogo");
        Log("PRINT: pausa aberta");

        MenuController mc = null;
        foreach (MenuController m in UnityEngine.Object.FindObjectsByType<MenuController>(FindObjectsInactive.Include))
            if (m.gameObject.scene.name != "MainMenu") { mc = m; break; }
        Conferir(mc != null, "botão Tela Inicial da pausa (MenuController)");
        if (mc == null) { pausa.FecharPause(); return; }

        // pausa nova (MenuNovo.cs): o botão Tela Inicial dela; sem a arte nova, o do MenuController antigo
        await Medir("pausa -> Tela Inicial", () => { if (PausaNova.Disponivel) Clicar("TelaInicial"); else mc.VoltarParaTelaInicial(); }, "MainMenu", false, cenaJogo);
        Conferir(!PauseMenuController.Aberto, "a pausa não fica marcada como aberta no menu principal");
        await Esperar(1f);
        GameObject continuar = GameObject.Find("Continuar");
        Conferir(continuar != null, "menu principal tem Continuar");
        if (continuar == null) return;

        await Medir("Menu -> Continuar", () => continuar.GetComponent<Button>().onClick.Invoke(), "MainFarm", false, "MainMenu");
        Player p = Jogadora() != null ? Jogadora().GetComponent<Player>() : null;
        PauseMenuController pausaNova = UnityEngine.Object.FindAnyObjectByType<PauseMenuController>();
        Conferir(!PauseMenuController.Aberto && (pausaNova == null || !pausaNova.IsPauseOpen), "voltando ao jogo a pausa está fechada");
        Conferir(p != null && p.CanAct, "voltando ao jogo dá para andar");
    }

    // ------------------------------------------------------------------
    // Novo jogo (menu -> criação de personagem -> fazenda)
    // ------------------------------------------------------------------

    private static async Awaitable NovoJogo()
    {
        if (Cena() != "MainMenu")
        {
            await Medir("ir ao menu principal", () => TransicaoTela.TrocarCena("MainMenu"), "MainMenu", false, Cena());
        }
        await Esperar(1f);
        Clicar("NOVO JOGO");
        await Esperar(0.5f);
        if (DialogoMasmorra.Aberto) Clicar("Novo jogo");   // já havia save: confirma apagar
        if (MenuNovo.ConfirmacaoAberta) Clicar("Sim");    // o mesmo, no menu novo
        await Esperar(0.8f);
        TelaCriarPersonagem tela = UnityEngine.Object.FindAnyObjectByType<TelaCriarPersonagem>();
        Conferir(tela != null, "Novo Jogo abre a criação de personagem");
        if (tela == null) return;
        foreach (TMPro.TMP_InputField campo in UnityEngine.Object.FindObjectsByType<TMPro.TMP_InputField>()) campo.text = "Teste";
        Log("PRINT: criação de personagem");
        await Medir("Novo jogo -> fazenda", () => typeof(TelaCriarPersonagem).GetMethod("Comecar", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(tela, null),
            "MainFarm", false, "MainMenu");
        Conferir(Cultivo.Nivel == 0 && !Cultivo.Cultivador, $"começa sem cultivo (nível {Cultivo.Nivel})");
        Conferir(!Escolas.TemEscola && Escolas.Mascara == 0, "começa sem escola e sem técnica");
        if (Tutorial.Ligado)
        {
            bool viu = await EsperarLicao("inicio", 6f);
            Conferir(viu, "no começo do jogo aparece o tutorial de primeiros passos");
            if (viu) await FecharLicao(true);
        }
    }

    // ------------------------------------------------------------------
    // Habilidades: sem escola, nenhuma técnica funciona (nem depois de despertar)
    // ------------------------------------------------------------------

    private static async Awaitable Habilidades()
    {
        if (Jogadora() == null) { Falha("começar dentro do jogo"); return; }
        if (Escolas.TemEscola) Escolas.Sair();   // estado limpo (F10 deixa sair)

        if (!Cultivo.Cultivador)
        {
            await TestarTeclas("antes de despertar (humano comum)", false);
            Cultivo.AprenderCultivo();   // o mesmo que o tomo faz ao acertar o minigame
            await Esperar(0.5f);
        }
        else Log("   (já cultivava: pulei o teste de humano comum)");
        Conferir(!Escolas.TemEscola && Escolas.Mascara == 0, "despertar o cultivo não dá escola nem técnica");
        await TestarTeclas("depois de despertar o cultivo", false);

        Escolas.Entrar(EscolaMarcial.Espada);
        Conferir(Escolas.Mascara == 0, "entrar na escola não dá técnica de graça");
        await TestarTeclas("na escola, sem comprar técnica", false);

        Dinheiro.Adicionar(50);
        Conferir(Escolas.Comprar(0), "comprar a 1ª técnica (Z) com o mestre");
        await TestarTeclas("com a técnica Z comprada", true);
        Escolas.Sair();
    }

    // Aperta Z X C V B de verdade (Input System) e confere se alguma técnica saiu.
    private static async Awaitable TestarTeclas(string quando, bool esperaZ)
    {
        GameObject eu = Jogadora();
        PlayerHealth vida = eu.GetComponent<PlayerHealth>();
        TecnicasJogador tec = eu.GetComponent<TecnicasJogador>();
        tec?.ZerarRecargas();
        if (vida != null) { vida.RestoreQi(9999); }
        int qi0 = vida != null ? vida.CurrentQi : 0, est0 = vida != null ? vida.CurrentStamina : 0;

        Key[] teclas = { Key.Z, Key.X, Key.C, Key.V, Key.B };
        bool chegou = false;
        for (int i = 0; i < teclas.Length; i++)
        {
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(teclas[i]));
            await Awaitable.NextFrameAsync();
            chegou |= Keyboard.current[teclas[i]].isPressed;
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
            await Esperar(0.35f);
            if (i == 0 && EspadaVoadora.Fora(eu)) break;   // Z lançou a espada: não aperta o resto
        }
        if (!chegou) Log("   aviso: as teclas não chegaram ao jogo (janela do Game sem foco?)");

        bool alguma = false;
        for (int i = 0; i < Escolas.Quantidade; i++) if (tec != null && tec.Restante(i) > 0f) alguma = true;
        bool espada = EspadaVoadora.Fora(eu);
        bool gastou = vida != null && (vida.CurrentQi < qi0 || vida.CurrentStamina < est0);
        Log($"PRINT: teclas Z-B {quando}");
        if (esperaZ)
            Conferir(chegou && (espada || alguma), $"{quando}: Z usa a técnica comprada (espada voadora {(espada ? "saiu" : "não saiu")})");
        else
            Conferir(!alguma && !espada && !gastou, $"{quando}: Z X C V B não fazem nada (recarga {alguma}, espada {espada}, gastou {gastou})");

        if (espada) { tec.Usar(0); await Esperar(1.2f); }   // chama a espada de volta
    }

    // ------------------------------------------------------------------
    // Tutorial: cada lição aparece quando fica útil, uma vez só
    // ------------------------------------------------------------------

    private static async Awaitable TesteTutorial()
    {
        if (Jogadora() == null) { Falha("começar dentro do jogo"); return; }
        Tutorial.Zerar();
        Tutorial.Ligado = true;
        if (Escolas.TemEscola) Escolas.Sair();

        await IrPara("MainFarm", true);
        await Licao("inicio", "chegar na fazenda");

        InventoryManager inv = Jogadora().GetComponent<InventoryManager>();
        if (inv == null) inv = UnityEngine.Object.FindAnyObjectByType<InventoryManager>();
        await SegurarFerramenta(inv, TipoFerramenta.Enxada);
        await Licao("enxada", "pegar a enxada");

        InventoryInputController mochila = UnityEngine.Object.FindAnyObjectByType<InventoryInputController>();
        if (mochila != null)
        {
            mochila.Definir(true);
            await Licao("mochila", "abrir a mochila");
            Conferir(Time.timeScale == 0f && InventoryInputController.Aberta, "fechar a lição deixa a mochila aberta (e pausada)");
            mochila.Definir(false);
            await Esperar(0.3f);
        }

        // Tomo: a lição vem ANTES do minigame.
        bool cultivava = Cultivo.Cultivador;
        if (!cultivava && ItemTomo.Simples != null)
        {
            ItemTomo.Simples.Usar(inv);
            await Awaitable.NextFrameAsync();
            Conferir(Tutorial.IdAberto == "tomo" && !MinigameCultivo.Aberto, "estudar o tomo mostra a lição antes do minigame");
            await Esperar(1.5f); Log("PRINT: lição do tomo"); await Esperar(1f);
            await FecharLicao(false);
            await Esperar(0.3f);
            Conferir(MinigameCultivo.Aberto, "fechando a lição, o minigame do tomo abre");
            await Esperar(1.5f); Log("PRINT: minigame depois da lição"); await Esperar(1f);
            MinigameCultivo jogo = UnityEngine.Object.FindAnyObjectByType<MinigameCultivo>();
            if (jogo != null) typeof(MinigameCultivo).GetMethod("Desistir", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(jogo, null);
            await Esperar(0.5f);
            Cultivo.AprenderCultivo();
            await Licao("cultivo", "despertar o cultivo");
        }

        await SegurarFerramenta(inv, TipoFerramenta.Regador);
        await Licao("regador", "pegar o regador");
        if (Cultivo.Cultivador) await Licao("regador_qi", "pegar o regador já cultivando");

        TimeManager.Instance.hour = 20;
        await Licao("noite", "às 20h");
        TimeManager.Instance.hour = 10;

        await IrPara("MainVillage", true);
        await Licao("vila", "chegar na vila");

        LojaUI.Abrir("Wang Fu");
        await Awaitable.NextFrameAsync();
        Conferir(Tutorial.IdAberto == "loja" && !LojaUI.Aberta, "abrir a loja mostra a lição antes");
        await FecharLicao(false);
        await Esperar(0.3f);
        Conferir(LojaUI.Aberta, "fechando a lição, a loja abre");
        FecharLoja();
        await Esperar(0.3f);
        LojaUI.Abrir("Wang Fu");
        await Awaitable.NextFrameAsync();
        Conferir(LojaUI.Aberta && Tutorial.IdAberto == null, "na 2ª vez a loja abre direto (lição não repete)");
        FecharLoja();
        await Esperar(0.3f);

        JanelaEscola.Abrir(EscolaMarcial.Corpo, "Tie Shan");
        await Awaitable.NextFrameAsync();
        Conferir(Tutorial.IdAberto == "escolas" && !JanelaEscola.Aberta, "falar com um mestre (sem escola) mostra a lição das escolas antes");
        await Esperar(1.5f); Log("PRINT: lição das escolas"); await Esperar(1f);
        await FecharLicao(false);
        await Esperar(0.3f);
        Conferir(JanelaEscola.Aberta, "fechando a lição, a janela do mestre abre");
        await Esperar(1.5f); Log("PRINT: janela do mestre depois da lição"); await Esperar(1f);
        JanelaEscola.Fechar();
        await Esperar(0.3f);

        await IrParaMasmorra(1);
        await Licao("masmorra", "entrar na mina");
        await SegurarFerramenta(inv = UnityEngine.Object.FindAnyObjectByType<InventoryManager>(), TipoFerramenta.Espada);
        await Licao("espada", "pegar a espada na mina");

        await IrPara("MainVillage", true);
        await Esperar(3f);
        Conferir(Tutorial.IdAberto == null, $"voltar à vila não repete a lição ({Tutorial.IdAberto ?? "nada"} aberto)");

        int vistas = EstadoMundo.Atual != null && EstadoMundo.Atual.tutoriais != null ? EstadoMundo.Atual.tutoriais.Count : 0;
        Conferir(vistas >= 8, $"lições vistas guardadas no save ({vistas}: {(EstadoMundo.Atual != null ? string.Join(", ", EstadoMundo.Atual.tutoriais) : "")})");
        await IrPara("MainFarm", true);
        await FecharSeAberta();
    }

    private static async Awaitable Licao(string id, string quando)
    {
        bool viu = await EsperarLicao(id, 6f);
        Conferir(viu, $"tutorial \"{id}\" aparece ao {quando}");
        if (!viu) return;
        Conferir(Time.timeScale == 0f, $"\"{id}\": o jogo pausa enquanto a caixa está aberta");
        await Esperar(1.5f); Log($"PRINT: lição {id}"); await Esperar(1f);
        float escalaEsperada = InventoryInputController.Aberta ? 0f : 1f;
        await FecharLicao(false);
        Conferir(Mathf.Approximately(Time.timeScale, escalaEsperada), $"\"{id}\": ao fechar, o jogo volta (timeScale {Time.timeScale})");
    }

    // Espera a lição "id"; outras que aparecerem no caminho são fechadas e anotadas.
    private static async Awaitable<bool> EsperarLicao(string id, float segundos)
    {
        float fim = Time.realtimeSinceStartup + segundos;
        while (Time.realtimeSinceStartup < fim)
        {
            string aberta = Tutorial.IdAberto;
            if (aberta == id) return true;
            if (aberta != null)
            {
                Log($"   (apareceu antes: \"{aberta}\")");
                await FecharLicao(false);
            }
            await Awaitable.NextFrameAsync();
        }
        return false;
    }

    private static async Awaitable FecharLicao(bool registrar)
    {
        string id = Tutorial.IdAberto;
        int paginas = 0;
        while (Tutorial.IdAberto != null && paginas < 20)
        {
            Tutorial.AvancarTeste();
            paginas++;
            await Awaitable.NextFrameAsync();
        }
        await Awaitable.NextFrameAsync();
        await Awaitable.NextFrameAsync();
        if (registrar) Log($"   lição \"{id}\" lida ({paginas} páginas)");
    }

    private static async Awaitable FecharSeAberta()
    {
        await Esperar(2f);
        while (Tutorial.IdAberto != null) await FecharLicao(false);
    }

    private static async Awaitable SegurarFerramenta(InventoryManager inv, TipoFerramenta tipo)
    {
        if (inv == null) return;
        for (int i = 0; i < inv.slots.Count; i++)
        {
            if (inv.slots[i].item is ItemFerramenta f && f.tipo == tipo)
            {
                if (i >= InventoryManager.HotbarSize) { inv.MoverParaOutroLado(i); await Awaitable.NextFrameAsync(); await SegurarFerramenta(inv, tipo); return; }
                inv.SelectSlot(i);
                return;
            }
        }
        Log($"   aviso: sem {tipo} no inventário");
    }

    private static void FecharLoja()
    {
        FieldInfo campo = typeof(LojaUI).GetField("aberta", BindingFlags.NonPublic | BindingFlags.Static);
        object loja = campo?.GetValue(null);
        if (loja != null) typeof(LojaUI).GetMethod("Fechar", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(loja, null);
    }

    // ------------------------------------------------------------------
    // Ajudantes de navegação
    // ------------------------------------------------------------------

    // ------------------------------------------------------------------
    // Diálogos: junta todas as falas que cada morador pode dizer (fixas e as
    // de contexto, passando por chuva, cada escola, reinos, mina, hora, vida
    // baixa, toxina e as duas formas, feminina e masculina) e mostra cada uma
    // na caixa de diálogo de verdade, em português e em inglês: confere se a
    // tradução existe, se não sobrou português nem {0} e se o texto cabe na caixa.
    // Também mede as páginas e títulos de todas as lições do tutorial.
    // ------------------------------------------------------------------
    private static async Awaitable Dialogos()
    {
        await IrPara("MainVillage");
        DadosJogo d = EstadoMundo.Atual;
        if (d == null || Jogadora() == null) { Falha("começar dentro do jogo"); return; }
        PlayerHealth vida = UnityEngine.Object.FindAnyObjectByType<PlayerHealth>();
        FieldInfo fVida = typeof(PlayerHealth).GetField("currentHealth", BindingFlags.NonPublic | BindingFlags.Instance);
        FieldInfo fToxina = typeof(PlayerHealth).GetField("toxicity", BindingFlags.NonPublic | BindingFlags.Instance);
        PropertyInfo pPedras = typeof(Dinheiro).GetProperty("Pedras", BindingFlags.Public | BindingFlags.Static);

        // Estado de antes, para devolver no fim.
        string idiomaAntes = Idioma.Atual, skinAntes = d.skin, nomeAntes = d.nome, fazendaAntes = d.nomeFazenda;
        int escolaAntes = (int)Escolas.Atual, mascaraAntes = Escolas.Mascara, nivelAntes = Cultivo.Nivel;
        float qiAntes = Cultivo.Qi;
        int fundoAntes = PersistenciaMasmorra.Dados.andarMaisFundo, horaAntes = TimeManager.Instance.hour;
        int diaForcadoAntes = d.diaClimaForcado, pedrasAntes = Dinheiro.Pedras;
        bool chuvaAntes = d.climaForcadoChuva;
        int vidaAntes = vida != null ? vida.CurrentHealth : 0;
        float toxinaAntes = vida != null ? vida.Toxicity : 0f;
        d.nome = "Lan";   // nomes de teste sem acento (o acento contaria como português no inglês)
        d.nomeFazenda = "Lotus";

        var npcs = new List<DadosNpc>(BancoNpcs.Todos);
        foreach (DadosNpc m in new[] { BancoNpcs.MestreCorpo, BancoNpcs.MestreEspada, BancoNpcs.MestreElementos })
            if (!npcs.Contains(m)) npcs.Add(m);
        var falas = new Dictionary<DadosNpc, List<string>>();
        foreach (DadosNpc n in npcs) falas[n] = new List<string>();
        void Somar(DadosNpc n, string f) { if (!string.IsNullOrEmpty(f) && !falas[n].Contains(f)) falas[n].Add(f); }

        string[] lojaFechada = (string[])typeof(NpcVila).GetField("LojaFechada", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
        int situacoes = 0;
        // Uma situação: estado do mundo montado na hora, sem passar nenhum quadro.
        void Situacao(bool chuva, int escola, int mascara, int nivel, int fundo, int hora, int corpo, bool rica)
        {
            situacoes++;
            d.diaClimaForcado = EstadoMundo.DiaAtual;
            d.climaForcadoChuva = chuva;
            Escolas.Carregar(escola, mascara);
            Cultivo.Carregar(nivel, 0f);
            PersistenciaMasmorra.Dados.andarMaisFundo = fundo;
            TimeManager.Instance.hour = hora;
            pPedras.SetValue(null, rica ? 5000 : 100);
            if (vida != null)
            {
                fVida.SetValue(vida, corpo == 1 ? 1 : vida.MaxHealth);
                fToxina.SetValue(vida, corpo == 2 ? 100f : 0f);
            }
            foreach (DadosNpc n in npcs)
            {
                if (n.Papel == PapelNpc.Mestre)
                {
                    for (int dia = 0; dia < 6; dia++) foreach (string f in DicasMestre.Falas(dia)) Somar(n, f);
                    continue;
                }
                // 150 sorteios: com até ~7 opções valendo, a chance de faltar uma é desprezível.
                for (int i = 0; i < 150; i++) Somar(n, FalasContexto.AjustarGenero(FalasContexto.Comentario(n)));
            }
        }

        foreach (string skin in new[] { SkinJogador.Masculino, "feminina" })
        {
            d.skin = skin;
            foreach (DadosNpc n in npcs)
            {
                if (n.Apresentacao != null) foreach (string f in n.Apresentacao) Somar(n, FalasContexto.AjustarGenero(f));
                if (n.Falas != null) foreach (string f in n.Falas) Somar(n, FalasContexto.AjustarGenero(f));
                if (n.Segredos != null) foreach (string f in n.Segredos) Somar(n, FalasContexto.AjustarGenero(f));
                if (n.Papel == PapelNpc.Lojista) foreach (string f in lojaFechada) Somar(n, f);
            }
            for (int escola = 0; escola <= 3; escola++)
                foreach (int mascara in escola == 0 ? new[] { 0 } : new[] { 0, 3, 31 })
                    foreach (int nivel in new[] { 0, 1, 12, 40 })
                        Situacao(false, escola, mascara, nivel, 0, 12, 0, false);
            Situacao(true, 0, 0, 0, 0, 12, 0, false);
            foreach (int fundo in new[] { 15, 60, ParametrosAndar.AndarMaximo }) Situacao(false, 0, 0, 0, fundo, 12, 0, false);
            foreach (int hora in new[] { 7, 21 }) Situacao(false, 0, 0, 0, 0, hora, 0, false);
            Situacao(false, 0, 0, 0, 0, 12, 1, false);
            Situacao(false, 0, 0, 0, 0, 12, 2, true);
        }

        // Devolve o mundo como estava (antes de mostrar as caixas).
        d.diaClimaForcado = diaForcadoAntes; d.climaForcadoChuva = chuvaAntes; d.skin = skinAntes;
        d.nome = nomeAntes; d.nomeFazenda = fazendaAntes;
        Escolas.Carregar(escolaAntes, mascaraAntes);
        Cultivo.Carregar(nivelAntes, qiAntes);
        PersistenciaMasmorra.Dados.andarMaisFundo = fundoAntes;
        TimeManager.Instance.hour = horaAntes;
        pPedras.SetValue(null, pedrasAntes);
        if (vida != null) { fVida.SetValue(vida, vidaAntes); fToxina.SetValue(vida, toxinaAntes); }

        int total = 0;
        foreach (DadosNpc n in npcs) { total += falas[n].Count; Log($"   {n.Nome}: {falas[n].Count} falas"); }
        Log($"   {situacoes} situações, {total} falas no total");
        Conferir(total > 250, $"falas juntadas ({total})");

        // Mostra cada fala na caixa de verdade, nos dois idiomas.
        MethodInfo mostrar = typeof(DialogoNpc).GetMethod("Mostrar", BindingFlags.NonPublic | BindingFlags.Instance);
        MethodInfo fechar = typeof(DialogoNpc).GetMethod("Fechar", BindingFlags.NonPublic | BindingFlags.Instance);
        FieldInfo fTexto = typeof(DialogoNpc).GetField("texto", BindingFlags.NonPublic | BindingFlags.Instance);
        var portugues = new System.Text.RegularExpressions.Regex("[ãõçÃÕÇáàâéêíóôúÁÉÍÓÚ]|\\b(você|não|que|para|com|uma)\\b");
        foreach (string idioma in new[] { Idioma.Portugues, Idioma.Ingles })
        {
            Idioma.Atual = idioma;
            await Esperar(0.3f);
            int cabem = 0, traduzidas = 0, maior = 0;
            string pior = "";
            foreach (DadosNpc n in npcs)
            {
                List<string> lista = falas[n];
                if (lista.Count == 0) continue;
                DialogoNpc.Abrir(n.Nome, n.Titulo, new List<string>(lista), null);
                await Awaitable.NextFrameAsync();
                DialogoNpc caixa = UnityEngine.Object.FindAnyObjectByType<DialogoNpc>();
                if (caixa == null) { Falha($"{idioma}: a caixa de {n.Nome} não abriu"); continue; }
                var texto = (TMPro.TextMeshProUGUI)fTexto.GetValue(caixa);
                for (int i = 0; i < lista.Count; i++)
                {
                    mostrar.Invoke(caixa, new object[] { i });
                    await Awaitable.NextFrameAsync();
                    await Awaitable.NextFrameAsync();   // o Tradutor troca no LateUpdate
                    string tela = texto.text;
                    Rect r = texto.rectTransform.rect;
                    float altura = texto.GetPreferredValues(tela, r.width, 10000f).y;
                    if (altura <= r.height + 0.5f) cabem++;
                    else Falha($"{idioma} {n.Nome}: não cabe na caixa ({altura:0}/{r.height:0} px): {tela}");
                    if (altura > maior) { maior = Mathf.RoundToInt(altura); pior = tela; }
                    if (idioma == Idioma.Ingles)
                    {
                        bool ok1 = !System.Text.RegularExpressions.Regex.IsMatch(lista[i], @"\p{L}") || tela != lista[i] && !portugues.IsMatch(tela) && !tela.Contains("{");
                        if (ok1) traduzidas++;
                        else Falha($"en {n.Nome}: sem tradução ou com português: {tela}");
                    }
                }
                fechar.Invoke(caixa, null);
                await Esperar(0.2f);
            }
            Conferir(cabem == total, $"{idioma}: {cabem}/{total} falas cabem na caixa (a maior ocupa {maior}/140 px)");
            if (idioma == Idioma.Ingles) Conferir(traduzidas == total, $"en: {traduzidas}/{total} falas traduzidas, sem português");
            Log($"   {idioma}: fala mais comprida: {pior}");

            // Print de uma fala comprida, para ver na tela.
            DadosNpc liu = npcs.Find(x => x.Id == "liu_yang") ?? npcs[0];
            string longa = falas[liu].Count > 0 ? falas[liu][0] : "";
            foreach (string f in falas[liu]) if (f.Length > longa.Length) longa = f;
            DialogoNpc.Abrir(liu.Nome, liu.Titulo, new List<string> { longa }, null);
            await Esperar(4f);   // letra por letra
            string arq = Path.Combine(Directory.GetCurrentDirectory(), "Prints", $"teste_dialogos_{idioma}.png");
            ScreenCapture.CaptureScreenshot(arq);
            await Esperar(0.5f);
            DialogoNpc c2 = UnityEngine.Object.FindAnyObjectByType<DialogoNpc>();
            if (c2 != null) fechar.Invoke(c2, null);
            Log($"   print: Prints/teste_dialogos_{idioma}.png");
            await Esperar(0.3f);
        }

        // Lições do tutorial: caixa de 1180×160 a 29 pt; cada página e título.
        var licoes = (System.Collections.IDictionary)typeof(Tutorial).GetField("Licoes", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
        Canvas tela2 = TemaUI.CriarCanvas("~Medida", -50);
        TMPro.TextMeshProUGUI medida = TemaUI.CriarTexto("Medida", tela2.transform, 29, Color.white, new Vector2(1180f, 160f), Vector2.zero);
        medida.alignment = TMPro.TextAlignmentOptions.TopLeft;
        int paginas = 0, paginasOk = 0, enOk = 0;
        foreach (System.Collections.DictionaryEntry e in licoes)
        {
            Type tl = e.Value.GetType();
            string titulo = (string)tl.GetField("Titulo").GetValue(e.Value);
            var pags = new List<string>((string[])tl.GetField("Paginas").GetValue(e.Value)) { titulo };
            foreach (string p in pags)
            {
                paginas++;
                string en = Idioma.T(p);
                bool cabe = medida.GetPreferredValues(p, 1180f, 10000f).y <= 160.5f && medida.GetPreferredValues(en, 1180f, 10000f).y <= 160.5f;
                bool trad = en != p && !portugues.IsMatch(en) && !en.Contains("{");
                if (cabe) paginasOk++; else Falha($"tutorial {e.Key}: página não cabe: {p}");
                if (trad) enOk++; else Falha($"tutorial {e.Key}: sem tradução: {p} → {en}");
            }
        }
        UnityEngine.Object.Destroy(tela2.gameObject);
        Conferir(paginasOk == paginas, $"tutorial: {paginasOk}/{paginas} páginas e títulos cabem (pt e en)");
        Conferir(enOk == paginas, $"tutorial: {enOk}/{paginas} páginas e títulos traduzidos");

        Idioma.Atual = idiomaAntes;
        await Esperar(0.3f);
    }

    // ------------------------------------------------------------------
    // Chuva: forçada pelo F10 na fazenda; molha a terra, aparece na tela,
    // mostra a lição; dentro de casa para, e volta ao sair.
    // ------------------------------------------------------------------
    private static async Awaitable Chuva()
    {
        await IrPara("MainFarm", true);
        DadosJogo d = EstadoMundo.Atual;
        if (d == null || Jogadora() == null) { Falha("começar dentro do jogo"); return; }
        int diaForcadoAntes = d.diaClimaForcado;
        bool chuvaAntes = d.climaForcadoChuva;
        d.tutoriais?.Remove("chuva");
        Tutorial.Ligado = true;

        Clima.Forcar(true);
        Conferir(Clima.ChoveHoje && Clima.Chovendo, "F10 força a chuva: chove hoje, na fazenda");
        bool viu = await EsperarLicao("chuva", 6f);
        Conferir(viu, "a lição \"chuva\" aparece no primeiro dia de chuva");
        if (viu) { await Esperar(1.2f); Log("PRINT: lição da chuva"); await Esperar(1f); await FecharLicao(false); }
        Tutorial.Ligado = false;
        await Esperar(3f);
        Conferir(Clima.Intensidade > 0.95f, $"a chuva fica forte na tela ({Clima.Intensidade:0.00})");
        Canvas chuva = GameObject.Find("~Chuva")?.GetComponent<Canvas>();
        int gotas = 0;
        if (chuva != null) foreach (Image img in chuva.GetComponentsInChildren<Image>()) if (img.enabled && img.name == "Gota") gotas++;
        Conferir(gotas > 100, $"gotas caindo na tela ({gotas})");
        FarmManager fazenda = UnityEngine.Object.FindAnyObjectByType<FarmManager>();
        Conferir(fazenda != null && fazenda.RegarTudoPelaChuva() == 0, "a terra arada já está toda molhada pela chuva");
        Color luz = Clima.TintaLuz;
        Conferir(luz.b > luz.r && luz.r < 0.8f, $"a luz fica cinza-azulada ({luz.r:0.00}, {luz.g:0.00}, {luz.b:0.00})");
        ScreenCapture.CaptureScreenshot(Path.Combine(Directory.GetCurrentDirectory(), "Prints", "teste_chuva_fazenda.png"));
        Log("   print: Prints/teste_chuva_fazenda.png");
        await Esperar(0.5f);

        // Entra na casa: lá dentro não chove.
        PortaInterior porta = null;
        foreach (PortaInterior p in UnityEngine.Object.FindObjectsByType<PortaInterior>())
            if (p.Destino != null && p.transform.position.x < 200f && p.Destino.position.x > 200f) { porta = p; break; }
        if (porta == null) Falha("não achei a porta da casa da fazenda");
        else
        {
            Collider2D gat = porta.GetComponent<Collider2D>();
            Vector3 centro = gat != null ? gat.bounds.center : porta.transform.position;
            PorJogadora(centro + new Vector3(0f, 0.8f, 0f));
            await Esperar(2.5f);
            await Esperar(3f);
            Conferir(!Clima.Chovendo && Clima.Intensidade < 0.05f, $"dentro de casa não chove (intensidade {Clima.Intensidade:0.00})");
            ScreenCapture.CaptureScreenshot(Path.Combine(Directory.GetCurrentDirectory(), "Prints", "teste_chuva_casa.png"));
            Log("   print: Prints/teste_chuva_casa.png");
            await Esperar(0.5f);
            PortaInterior volta = MaisPerto(Jogadora().transform.position, porta);
            if (volta != null)
            {
                Collider2D gv = volta.GetComponent<Collider2D>();
                Vector3 cv = gv != null ? gv.bounds.center : volta.transform.position;
                PorJogadora(cv + new Vector3(0f, 0.8f, 0f));
                await Esperar(2.5f);
                await Esperar(3f);
                Conferir(Clima.Chovendo && Clima.Intensidade > 0.95f, $"saindo de casa, chove de novo ({Clima.Intensidade:0.00})");
            }
        }

        // Na vila também chove; na mina, não.
        await IrPara("MainVillage", true);
        Conferir(Clima.Chovendo && Clima.Intensidade > 0.95f, "na vila também chove (já forte ao chegar)");
        await IrParaMasmorra(1);
        Conferir(!Clima.Chovendo && Clima.Intensidade < 0.05f, "na masmorra não chove");

        Clima.Forcar(false);
        Conferir(!Clima.ChoveHoje, "F10 volta o sol");
        d.diaClimaForcado = diaForcadoAntes;
        d.climaForcadoChuva = chuvaAntes;
        await IrPara("MainFarm", true);
    }

    private static void Teleportar(string cena, string origem, string alvo) =>
        typeof(MenuAtalhos).GetMethod("Teleportar", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { cena, origem, alvo });

    // Vai para a cena pelo TP do F10 e espera a tela clarear.
    private static async Awaitable IrPara(string cena, bool mesmoSeJaEsta = false)
    {
        if (Cena() == cena && !mesmoSeJaEsta) return;
        Teleportar(cena, null, null);
        await EsperarChegar(cena);
    }

    private static async Awaitable IrParaMasmorra(int andar)
    {
        GerenciadorMasmorra.EntrarNoAndar("Masmorra", andar);
        await EsperarChegar("Masmorra");
    }

    private static async Awaitable EsperarChegar(string cena)
    {
        float fim = Time.realtimeSinceStartup + 15f;
        await Esperar(0.5f);
        while (Time.realtimeSinceStartup < fim && (Cena() != cena || Cortina() > 0.01f || TransicaoTela.EmAndamento))
            await Awaitable.NextFrameAsync();
        await Esperar(0.3f);
    }

    // Clica no botão ativo cujo texto (ou nome) é este.
    private static void Clicar(string rotulo)
    {
        foreach (Button b in UnityEngine.Object.FindObjectsByType<Button>())
        {
            if (!b.isActiveAndEnabled) continue;
            TMPro.TextMeshProUGUI t = b.GetComponentInChildren<TMPro.TextMeshProUGUI>();
            string texto = t != null ? t.text.Trim() : "";
            if (string.Equals(texto, rotulo, StringComparison.OrdinalIgnoreCase) || b.name == rotulo)
            {
                b.onClick.Invoke();
                return;
            }
        }
        Log($"   aviso: botão \"{rotulo}\" não encontrado");
    }

    // Diagnóstico: como a câmera desta cena está montada.
    private static void Cameras()
    {
        Log("cena " + Cena());
        foreach (Camera c in UnityEngine.Object.FindObjectsByType<Camera>())
        {
            var comps = new List<string>();
            foreach (Component k in c.GetComponents<Component>()) comps.Add(k.GetType().Name + (k is Behaviour b && !b.enabled ? "(desligado)" : ""));
            Log($"  câmera {Caminho(c.transform)} tag={c.tag} pos={(Vector2)c.transform.position}: {string.Join(", ", comps)}");
        }
        foreach (Unity.Cinemachine.CinemachineCamera v in UnityEngine.Object.FindObjectsByType<Unity.Cinemachine.CinemachineCamera>())
        {
            var comps = new List<string>();
            foreach (Component k in v.GetComponents<Component>())
            {
                string extra = "";
                if (k is Unity.Cinemachine.CinemachineConfiner2D cf) extra = $"[forma={(cf.BoundingShape2D != null ? Caminho(cf.BoundingShape2D.transform) : "nenhuma")}, damping={cf.Damping}, slowing={cf.SlowingDistance}]";
                if (k is Unity.Cinemachine.CinemachinePositionComposer pc) extra = $"[damping={pc.Damping}]";
                if (k is Unity.Cinemachine.CinemachineFollow fo) extra = $"[damping={fo.TrackerSettings.PositionDamping}]";
                comps.Add(k.GetType().Name + extra + (k is Behaviour b && !b.enabled ? "(desligado)" : ""));
            }
            Log($"  vcam {Caminho(v.transform)} alvo={(v.Follow != null ? v.Follow.name : "nenhum")} pos={(Vector2)v.transform.position}: {string.Join(", ", comps)}");
        }
        foreach (PortaInterior p in UnityEngine.Object.FindObjectsByType<PortaInterior>())
            Log($"  porta {Caminho(p.transform)} -> destino {(p.Destino != null ? (Vector2)p.Destino.position : Vector2.zero)} limite={(p.LimiteCameraDestino != null ? Caminho(p.LimiteCameraDestino.transform) : "NENHUM")}");
    }

    // ------------------------------------------------------------------
    // Medição de uma passagem
    // ------------------------------------------------------------------

    private static async Awaitable Medir(string nome, Action disparar, string cenaEsperada, bool medir, string origem)
    {
        await Esperar(0.4f);
        GameObject eu = Jogadora();
        if (eu == null && origem != "MainMenu") { Falha(nome + ": sem jogadora"); return; }
        int cenasCarregadas = 0;
        UnityEngine.Events.UnityAction<Scene, LoadSceneMode> aoCarregar = (c, m) => cenasCarregadas++;
        SceneManager.sceneLoaded += aoCarregar;

        Vector3 antes = eu != null ? eu.transform.position : Vector3.zero;
        float inicio = Time.realtimeSinceStartup;
        disparar();

        bool escureceu = false, revelou = false, clareou = false;
        float tPreto = 0f, tRevelou = 0f, tClareou = 0f;
        Vector3 camRevelou = Vector3.zero, jogRevelou = Vector3.zero;
        float caminhoCam = 0f, caminhoJog = 0f;
        Vector3? camAnt = null, jogAnt = null;
        bool printou1 = false;
        float limite = 9f;

        while (Time.realtimeSinceStartup - inicio < limite)
        {
            await Awaitable.NextFrameAsync();
            float a = Cortina();
            float t = Time.realtimeSinceStartup - inicio;
            if (!escureceu && a > 0.98f) { escureceu = true; tPreto = t; }
            if (escureceu && !revelou && a < 0.98f && Cena() == cenaEsperada)
            {
                revelou = true; tRevelou = t;
                eu = Jogadora();
                Camera cam0 = Camera.main;
                camRevelou = cam0 != null ? cam0.transform.position : Vector3.zero;
                jogRevelou = eu != null ? eu.transform.position : Vector3.zero;
            }
            if (revelou)
            {
                eu = Jogadora();
                Camera cam = Camera.main;
                if (cam != null && eu != null)
                {
                    Vector3 c = cam.transform.position, j = eu.transform.position;
                    if (camAnt.HasValue) caminhoCam += Vector2.Distance(c, camAnt.Value);
                    if (jogAnt.HasValue) caminhoJog += Vector2.Distance(j, jogAnt.Value);
                    camAnt = c; jogAnt = j;
                }
                if (!printou1 && a < 0.6f) { printou1 = true; Log("PRINT: " + nome + " (clareando)"); }
                if (!clareou && a < 0.01f) { clareou = true; tClareou = t; limite = t + 1.5f; }
            }
        }
        SceneManager.sceneLoaded -= aoCarregar;

        eu = Jogadora();
        Camera camFim = Camera.main;
        Vector3 posFim = eu != null ? eu.transform.position : Vector3.zero;
        float camJog = camFim != null ? Vector2.Distance(camFim.transform.position, posFim) : -1f;
        Log($"-- {nome}: preto em {tPreto:0.00}s, clareia em {tRevelou:0.00}s, limpa em {tClareou:0.00}s; câmera andou {caminhoCam:0.00} depois de clarear (jogadora {caminhoJog:0.00}); câmera a {camJog:0.00} dela no fim");

        Conferir(escureceu, $"{nome}: a tela escureceu");
        Conferir(Cena() == cenaEsperada, $"{nome}: chegou em {cenaEsperada} (está em {Cena()})");
        Conferir(clareou && Cortina() < 0.01f, $"{nome}: a tela clareou de novo (cortina {Cortina():0.00})");
        Conferir(Time.timeScale > 0.99f, $"{nome}: jogo não ficou pausado (timeScale {Time.timeScale})");
        bool trocouCena = cenaEsperada != origem || cenasCarregadas > 0;
        if (trocouCena)
            Conferir(cenasCarregadas == 1, $"{nome}: carregou 1 cena ({cenasCarregadas}; mais de 1 = a porta de volta disparou sozinha)");
        else
            Conferir(cenasCarregadas == 0, $"{nome}: não recarregou a cena ({cenasCarregadas})");
        if (medir && revelou)
        {
            Conferir(caminhoCam - caminhoJog <= DeslizeAceito,
                $"{nome}: câmera não desliza depois de clarear (andou {caminhoCam:0.00}, jogadora {caminhoJog:0.00}; câmera estava em {(Vector2)camRevelou} e ela em {(Vector2)jogRevelou})");
            Conferir(Vector2.Distance(antes, posFim) > 3f, $"{nome}: a jogadora mudou de lugar ({Vector2.Distance(antes, posFim):0.0})");
        }
        if (eu != null && camFim != null)
        {
            Vector3 v = camFim.WorldToViewportPoint(posFim);
            Conferir(v.x > 0.05f && v.x < 0.95f && v.y > 0.05f && v.y < 0.95f, $"{nome}: a jogadora aparece na tela (câmera em {(Vector2)camFim.transform.position}, ela em {(Vector2)posFim})");
        }
        if (eu != null)
        {
            string solido = SolidoNosPes(posFim);
            Conferir(solido == null, $"{nome}: não nasceu dentro de algo sólido{(solido != null ? " (" + solido + ")" : "")}");
        }
        Duplicados(nome);
        Log("PRINT: " + nome + " (fim)");
        await Esperar(0.6f);
    }

    private static void Duplicados(string nome)
    {
        int jogadoras = 0;
        foreach (Player p in UnityEngine.Object.FindObjectsByType<Player>()) jogadoras++;
        int esperadas = Cena() == "MainMenu" ? 0 : 1;   // no menu principal não há jogadora
        int ouvintes = 0;
        foreach (AudioListener l in UnityEngine.Object.FindObjectsByType<AudioListener>()) if (l.isActiveAndEnabled) ouvintes++;
        int eventos = 0;
        foreach (EventSystem e in UnityEngine.Object.FindObjectsByType<EventSystem>()) if (e.isActiveAndEnabled) eventos++;
        int cameras = 0;
        foreach (Camera c in UnityEngine.Object.FindObjectsByType<Camera>()) if (c.isActiveAndEnabled && c.CompareTag("MainCamera")) cameras++;
        int cortinas = 0;
        foreach (Canvas c in UnityEngine.Object.FindObjectsByType<Canvas>())
            if (c.name == "~SceneFader" || c.name == "Transicao de Tela") cortinas++;
        Conferir(jogadoras == esperadas && ouvintes <= 1 && eventos <= 1 && cameras >= esperadas && cameras <= 1 && cortinas <= 2,
            $"{nome}: sem duplicados (jogadoras {jogadoras}, ouvintes de áudio {ouvintes}, EventSystems {eventos}, câmeras {cameras}, cortinas {cortinas})");
    }

    // Opacidade da cortina mais escura no momento (SceneFader ou TransicaoTela).
    private static float Cortina()
    {
        float a = 0f;
        if (SceneFader.Instance != null)
        {
            CanvasGroup g = SceneFader.Instance.GetComponent<CanvasGroup>();
            if (g != null) a = Mathf.Max(a, g.alpha);
        }
        GameObject t = GameObject.Find("Transicao de Tela/Cortina");
        if (t != null)
        {
            Image i = t.GetComponent<Image>();
            if (i != null && i.isActiveAndEnabled) a = Mathf.Max(a, i.color.a);
        }
        return a;
    }

    private static string SolidoNosPes(Vector3 pivo)
    {
        Vector2 pes = new Vector2(pivo.x, pivo.y - 0.6f);
        foreach (Collider2D c in Physics2D.OverlapBoxAll(pes, new Vector2(0.6f, 0.5f), 0f))
            if (!c.isTrigger && c.GetComponentInParent<Player>() == null) return Caminho(c.transform);
        return null;
    }

    private static void PorJogadora(Vector3 pos)
    {
        GameObject eu = Jogadora();
        Transform raiz = eu.transform.root;
        Vector3 delta = raiz.position - eu.transform.position;
        raiz.position = new Vector3(pos.x, pos.y, eu.transform.position.z) + delta;
        Rigidbody2D corpo = eu.GetComponentInParent<Rigidbody2D>();
        if (corpo != null) { corpo.position = eu.transform.position; corpo.linearVelocity = Vector2.zero; }
    }

    private static string Caminho(Transform t)
    {
        string s = t.name;
        if (t.parent != null) s = t.parent.name + "/" + s;
        return s;
    }

    private static string Cena() => SceneManager.GetActiveScene().name;
    private static GameObject Jogadora() => GameObject.FindGameObjectWithTag("Player");

    private static async Awaitable Esperar(float segundos)
    {
        float fim = Time.realtimeSinceStartup + segundos;
        while (Time.realtimeSinceStartup < fim) await Awaitable.NextFrameAsync();
    }

    private static void Conferir(bool condicao, string texto)
    {
        if (condicao) ok++; else falhas++;
        Log((condicao ? "OK    " : "FALHA ") + texto);
    }

    private static void Falha(string texto) { falhas++; Log("FALHA " + texto); }

    private static void Log(string texto)
    {
        Debug.Log("[TesteTransicoes] " + texto);
        File.AppendAllText(Saida, texto + Environment.NewLine, Encoding.UTF8);
    }
}
