using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

// Teste das escolas marciais rodando dentro do Play (sem clicar em nada).
// Para disparar de fora do Unity (o Claude usa pelo PowerShell), criar o arquivo
// Temp/teste_escolas.txt com o nome do teste dentro:
//   vila      = mestres, templo e boneco na vila, Yun Feng na escola da floresta e as janelas;
//   corpo | espada | elementos = entra na escola, aprende tudo e usa o ataque básico e as
//               5 técnicas num grupo de javalis parados no andar 12 (mede o dano de cada uma);
//   save      = escola e técnicas passam pelo Capturar/Carregar do EstadoMundo.
//   "masc" depois do nome (ex.: "corpo masc") = veste o personagem masculino antes e
//               confere, quadro a quadro, que só aparece a arte dele (MCMasc e Escolas/PosesMasc).
// Cada "PRINT:" no resultado é a deixa para o PowerShell tirar um print da tela.
// Também pelo menu Ferramentas/Testes. Resultado em Prints/teste_escolas.txt.
[InitializeOnLoad]
public static class TesteEscolasAoVivo
{
    private static readonly string Gatilho = Path.Combine(Directory.GetCurrentDirectory(), "Temp", "teste_escolas.txt");
    private static readonly string Saida = Path.Combine(Directory.GetCurrentDirectory(), "Prints", "teste_escolas.txt");
    private static bool rodando;
    private static int ok, falhas;
    private static readonly List<EnemyHealth> alvos = new List<EnemyHealth>();
    private static readonly List<int> vidaMax = new List<int>();
    private static bool masc;
    private static readonly Dictionary<string, int> pastasVistas = new Dictionary<string, int>();

    static TesteEscolasAoVivo()
    {
        EditorApplication.update += Vigiar;
    }

    private static void Vigiar()
    {
        if (rodando || !Application.isPlaying || !File.Exists(Gatilho)) return;   // espera entrar no Play
        string teste = File.ReadAllText(Gatilho).Trim().ToLowerInvariant();
        File.Delete(Gatilho);
        Rodar(teste);
    }

    [MenuItem("Ferramentas/Testes/Escolas - Vila e Mestres")] private static void MVila() => Rodar("vila");
    [MenuItem("Ferramentas/Testes/Escolas - Corpo")] private static void MCorpo() => Rodar("corpo");
    [MenuItem("Ferramentas/Testes/Escolas - Espada")] private static void MEspada() => Rodar("espada");
    [MenuItem("Ferramentas/Testes/Escolas - Cinco Elementos")] private static void MElementos() => Rodar("elementos");

    private static async void Rodar(string teste)
    {
        if (!Application.isPlaying) { Log($"[{teste}] precisa estar no Play"); return; }
        rodando = true;
        bool fundoAntes = Application.runInBackground;
        Application.runInBackground = true;   // o teste segue com o Unity atrás de outra janela
        ok = falhas = 0;
        masc = teste.EndsWith(" masc");
        if (masc) teste = teste.Substring(0, teste.Length - 5).Trim();
        Log($"== {teste}{(masc ? " (personagem masculino)" : "")} ({DateTime.Now:HH:mm:ss}) ==");
        if (masc) VestirMasculino();
        bool tutorialAntes = Tutorial.Ligado;   // caixa de tutorial pausa o jogo e trava o teste
        try
        {
            Tutorial.Ligado = false;
            for (int i = 0; i < 60 && Tutorial.IdAberto != null; i++) { Tutorial.AvancarTeste(); await Awaitable.NextFrameAsync(); }
            switch (teste)
            {
                case "vila": await Vila(); break;
                case "placas": await Placas(); break;
                case "corpo": await Combate(EscolaMarcial.Corpo); break;
                case "espada": await Combate(EscolaMarcial.Espada); break;
                case "elementos": await Combate(EscolaMarcial.Elementos); break;
                case "save": Save(); break;
                case "mapa": await Mapa(); break;
                case "estradas": await Estradas(); break;
                case "sons": await SonsJogo(); break;
                default: Log("teste desconhecido: " + teste); break;
            }
        }
        catch (Exception e) { Falha("exceção: " + e); }
        TecnicasJogador.MiraTeste = null;
        Application.runInBackground = fundoAntes;
        Tutorial.Ligado = tutorialAntes;
        Log($"== fim de {teste}: {ok} ok, {falhas} falhas ==");
        rodando = false;
    }

    // ------------------------------------------------------------------
    // Vila: mestres, templo, boneco, janelas
    // ------------------------------------------------------------------

    private static async Awaitable Vila()
    {
        // Mestres do Punho e dos Elementos dentro dos dojos das áreas novas (17/12).
        NpcVila Mestre(EscolaMarcial e)
        {
            foreach (NpcVila n in UnityEngine.Object.FindObjectsByType<NpcVila>())
                if (n.Dados != null && n.Dados.Papel == PapelNpc.MestreEscola && n.Dados.Escola == e) return n;
            return null;
        }
        await IrPara("MontanhaFerro");
        Conferir(Mestre(EscolaMarcial.Corpo) != null, "Tie Shan (Corpo) na Montanha de Ferro");
        Conferir(GameObject.Find("Dojo_Corpo") != null, "dojo do Punho montado");
        Por(BancoNpcs.MestreCorpo.PontoTrabalho + new Vector2(0f, -1.6f));
        await Esperar(1.5f);
        Log("PRINT: Tie Shan no dojo do Punho");
        await Esperar(1f);
        await IrPara("LagoLuaAzul");
        Conferir(Mestre(EscolaMarcial.Elementos) != null, "Lan Yue (Cinco Elementos) no Lago da Lua Azul");
        Conferir(GameObject.Find("Dojo_Elementos") != null, "templo dos Elementos montado");
        Por(BancoNpcs.MestreElementos.PontoTrabalho + new Vector2(0f, -1.6f));
        await Esperar(1.5f);
        Log("PRINT: Lan Yue no templo");
        await Esperar(1f);
        await IrPara("MainVillage");
        Conferir(GameObject.Find("Saida para a Montanha de Ferro") != null, "saída da vila para a Montanha");
        Conferir(GameObject.Find("Saida para o Lago da Lua Azul") != null, "estrada do rio para o Lago");
        Conferir(Mestre(EscolaMarcial.Corpo) == null && Mestre(EscolaMarcial.Elementos) == null, "mestres não estão mais na vila");

        Escolas.Resetar();
        JanelaEscola.Abrir(EscolaMarcial.Elementos, "Lan Yue");
        await Esperar(0.6f);
        Conferir(JanelaEscola.Aberta && Time.timeScale == 0f, "janela da escola abre e pausa");
        Log("PRINT: janela de convite (Cinco Elementos)");
        await Esperar(1f);
        JanelaEscola.Fechar();
        await Esperar(0.3f);
        Conferir(!JanelaEscola.Aberta && Time.timeScale > 0f, "janela fecha e despausa");

        await IrPara("Floresta");
        NpcVila yun = null;
        foreach (NpcVila n in UnityEngine.Object.FindObjectsByType<NpcVila>())
            if (n.Dados != null && n.Dados.Escola == EscolaMarcial.Espada) yun = n;
        Conferir(yun != null, "Yun Feng (Espada) na floresta");
        Por(BancoNpcs.MestreEspada.PontoTrabalho + new Vector2(0f, -1.6f));
        await Esperar(1.5f);
        Log("PRINT: Yun Feng na escola");
        await Esperar(1f);

        if (!Cultivo.Cultivador) Cultivo.AprenderCultivo();
        Escolas.Entrar(EscolaMarcial.Espada, true);
        JanelaEscola.Abrir(EscolaMarcial.Espada, "Yun Feng");
        await Esperar(0.6f);
        Log("PRINT: janela de técnicas (Espada)");
        await Esperar(1f);
        JanelaEscola.Fechar();
        await Esperar(0.3f);
    }

    // ------------------------------------------------------------------
    // Combate: ataque básico + 5 técnicas
    // ------------------------------------------------------------------

    private static async Awaitable Combate(EscolaMarcial escola)
    {
        for (int tentativa = 0; tentativa < 3 && SceneManager.GetActiveScene().name != "Masmorra"; tentativa++)
        {
            await Esperar(2f);
            GerenciadorMasmorra.EntrarNoAndar("Masmorra", 12);
            await EsperarCena("Masmorra");
        }
        Conferir(SceneManager.GetActiveScene().name == "Masmorra", "teste no andar 12 da masmorra");
        if (SceneManager.GetActiveScene().name != "Masmorra") return;
        await Esperar(3f);
        TirarInimigos();

        GameObject eu = Jogadora();
        var vida = eu.GetComponent<PlayerHealth>();
        var mochila = eu.GetComponent<InventoryManager>();
        var tec = eu.GetComponent<TecnicasJogador>();
        Conferir(tec != null, "TecnicasJogador na jogadora");
        if (tec == null) return;

        Cultivo.Carregar(37, 0f);   // reino 5: todas as técnicas e Qi de sobra
        Cultivo.AplicarNoJogador(vida, true);
        if (masc) VestirMasculino();
        pastasVistas.Clear();
        Escolas.Entrar(escola, true);
        Escolas.AprenderTodas();
        ArmasEscola.Entregar(escola);
        Conferir(Escolas.Atual == escola && Escolas.Mascara == 31, $"entrou na escola {Escolas.Nome(escola)} e aprendeu as 5");
        Conferir(escola == EscolaMarcial.Espada || ArmasEscola.DaEscola(escola) != null && mochila.Contar(ArmasEscola.DaEscola(escola)) == 1,
            "recebeu a arma da escola");
        await Esperar(0.5f);
        Log("PRINT: barra de técnicas na HUD");

        Vector2 Centro() => (Vector2)eu.transform.position + new Vector2(0f, -0.5f);
        Vector2? livre = LugarLivre(Centro());
        Conferir(livre.HasValue, "achou um lugar sem paredes em volta (raio 3,8)");
        if (livre.HasValue) { Por(livre.Value + new Vector2(0f, 0.5f)); await Esperar(0.3f); }
        eu.GetComponent<Player>().Olhar(Vector2.right);

        // Ataque básico (Punhos / Cajado; a Espada usa a espada de sempre).
        if (escola != EscolaMarcial.Espada)
        {
            CriarAlvos(Centro());
            TecnicasJogador.MiraTeste = Centro() + new Vector2(3f, 0f);
            MethodInfo basico = typeof(TecnicasJogador).GetMethod("Basico", BindingFlags.NonPublic | BindingFlags.Instance);
            for (int k = 0; k < 3; k++)
            {
                basico.Invoke(tec, new object[] { escola == EscolaMarcial.Corpo });
                await EsperarOlhando(eu, escola == EscolaMarcial.Corpo ? 0.4f : 0.45f, "básico");
                if (k == 1) Log("PRINT: ataque básico");
            }
            await Esperar(0.8f);
            Conferir(DanoNosAlvos() > 0, $"ataque básico x3: {DanoNosAlvos()} de dano");
            TirarInimigos();
        }

        TecnicaInfo[] lista = Escolas.Tecnicas(escola);
        for (int i = 0; i < Escolas.Quantidade; i++)
        {
            await Esperar(0.6f);
            vida.RestoreQi(99999);
            vida.RestoreStamina(99999);
            vida.Invulneravel(30f);
            tec.ZerarRecargas();
            eu.GetComponent<Player>().Olhar(Vector2.right);
            CriarAlvos(Centro());
            TecnicasJogador.MiraTeste = Centro() + new Vector2(3f, 0f);
            int qi0 = vida.CurrentQi, est0 = vida.CurrentStamina;
            string nome = $"{lista[i].Tecla} {lista[i].Nome}";
            await Esperar(0.1f);   // a física registra os colisores dos javalis novos

            tec.Usar(i);
            float total = DuracaoTeste(escola, i);
            bool printou = false;
            for (float t = 0f; t < total; t += 0.1f)
            {
                if (!printou && t >= MomentoPrint(escola, i)) { printou = true; Log($"PRINT: {nome}"); }
                // Espada Voadora: chama a espada de volta no meio do teste.
                if (escola == EscolaMarcial.Espada && i == 0 && Mathf.Abs(t - 2.5f) < 0.05f) tec.Usar(0);
                await EsperarOlhando(eu, 0.1f, lista[i].Tecla);
            }

            int dano = DanoNosAlvos();
            bool pagou = escola == EscolaMarcial.Corpo ? vida.CurrentStamina < est0 : vida.CurrentQi < qi0;
            Conferir(pagou || escola == EscolaMarcial.Espada && i == 0, $"{nome}: gastou {(escola == EscolaMarcial.Corpo ? "estamina " + est0 + "->" + vida.CurrentStamina : "Qi " + qi0 + "->" + vida.CurrentQi)}");
            Conferir(tec.Restante(i) > 0f || escola == EscolaMarcial.Espada && i == 0, $"{nome}: em recarga ({tec.Restante(i):0.0} s)");

            if (escola == EscolaMarcial.Corpo && i == 3)
            {
                // Corpo de Ferro: o teste usou o tempo todo; usa de novo e leva um golpe.
                tec.ZerarRecargas();
                vida.RestoreStamina(99999);
                TirarInimigos();
                await Esperar(0.1f);
                CriarAlvos(Centro());
                tec.Usar(3);
                await Esperar(0.3f);
                Conferir(vida.CorpoDeFerro, "Corpo de Ferro ligado");
                Transform visual = eu.transform.Find("Ordem pelos pes/Visual");
                Color vista = visual != null ? visual.GetComponent<SpriteRenderer>().color : Color.white;
                Conferir(vista.b > vista.r + 0.1f, $"Corpo de Ferro pinta o desenho visível ({vista.r:0.00}, {vista.g:0.00}, {vista.b:0.00})");
                int v0 = vida.CurrentHealth;
                FieldInfo inv = typeof(PlayerHealth).GetField("invulneravelAte", BindingFlags.NonPublic | BindingFlags.Instance);
                inv?.SetValue(vida, 0f);
                vida.TakeDamage(100);
                await Esperar(0.3f);
                Conferir(v0 - vida.CurrentHealth < 100, $"Corpo de Ferro: golpe de 100 tirou {v0 - vida.CurrentHealth}");
                Conferir(DanoNosAlvos() > 0, $"Corpo de Ferro devolveu {DanoNosAlvos()} ao bicho mais perto");
                vida.Invulneravel(30f);
            }
            else if (escola == EscolaMarcial.Espada && i == 0)
                Conferir(dano > 0 && !EspadaVoadora.Fora(eu), $"{nome}: {dano} de dano e a espada voltou");
            else
                Conferir(dano > 0, $"{nome}: {dano} de dano em {MortosOuFeridos()} bicho(s)");

            if (escola == EscolaMarcial.Elementos && i == 3)
                Conferir(tec.OrdemCompleta, $"ciclo dos elementos completo antes do B ({tec.OrdemElementos}/4)");
            TirarInimigos();
        }
        TecnicasJogador.MiraTeste = null;
        await EsperarOlhando(eu, 0.5f, "fim");
        RelatarPastas();
        Log($"(dano base da jogadora: {eu.GetComponent<PlayerCombat>()?.DanoAtual})");
    }

    // Quanto esperar por técnica (as longas: Cem Punhos, Corte do Céu, Fênix).
    private static float DuracaoTeste(EscolaMarcial e, int i)
    {
        if (e == EscolaMarcial.Espada && i == 0) return 4f;
        if (e == EscolaMarcial.Corpo && i == 4) return 3.6f;
        if (e == EscolaMarcial.Espada && i == 4) return 2.4f;
        if (e == EscolaMarcial.Elementos && i == 4) return 4.2f;
        if (e == EscolaMarcial.Elementos && i == 3) return 3.2f;
        if (e == EscolaMarcial.Corpo && i == 3) return 1.2f;
        return 2f;
    }

    // Quando tirar o print (no meio do efeito).
    private static float MomentoPrint(EscolaMarcial e, int i)
    {
        if (e == EscolaMarcial.Espada && i == 0) return 1f;
        if (e == EscolaMarcial.Espada && i == 3) return 0.9f;
        if (e == EscolaMarcial.Espada && i == 4) return 1.3f;
        if (e == EscolaMarcial.Elementos && i == 4) return 0.7f;
        if (e == EscolaMarcial.Corpo && i == 4) return 1f;
        if (e == EscolaMarcial.Elementos && i == 0) return 0.6f;
        return 0.2f;
    }

    // Chão livre em volta (sem parede, rocha ou móvel num raio de 3,8): procura em espiral.
    private static Vector2? LugarLivre(Vector2 de)
    {
        for (int r = 0; r <= 30; r++)
            for (int x = -r; x <= r; x++)
                for (int y = -r; y <= r; y++)
                {
                    if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)) != r) continue;
                    Vector2 p = de + new Vector2(x, y);
                    bool ok = true;
                    foreach (Collider2D c in Physics2D.OverlapCircleAll(p, 3.8f))
                    {
                        if (c.isTrigger || c.CompareTag("Player") || c.GetComponentInParent<EnemyHealth>() != null) continue;
                        ok = false;
                        break;
                    }
                    if (ok) return p;
                }
        return null;
    }

    // Quatro javalis parados (IA desligada, vida alta): três à frente em fila e um atrás.
    private static void CriarAlvos(Vector2 centro)
    {
        alvos.Clear();
        vidaMax.Clear();
        GameObject prefab = Resources.Load<GameObject>("Inimigos/Javali");
        Vector2[] lugares = { new Vector2(1.1f, 0f), new Vector2(2.2f, 0.5f), new Vector2(3.1f, -0.3f), new Vector2(-1.1f, 0.1f) };
        foreach (Vector2 l in lugares)
        {
            GameObject go = GerenciadorMasmorra.InstanciarInimigo(prefab, centro + l + new Vector2(0f, 0.3f), 1, null);
            var ia = go.GetComponent<InimigoBase>();
            if (ia != null) ia.enabled = false;
            var e = go.GetComponent<EnemyHealth>();
            e.MultiplicarVida(200f);
            alvos.Add(e);
            vidaMax.Add(e.MaxHealth);
        }
    }

    private static int DanoNosAlvos()
    {
        int soma = 0;
        // Bicho morto (ou já sumido) conta a vida toda.
        for (int i = 0; i < alvos.Count; i++)
            soma += alvos[i] == null || alvos[i].IsDead ? vidaMax[i] : vidaMax[i] - alvos[i].CurrentHealth;
        return soma;
    }

    private static int MortosOuFeridos()
    {
        int n = 0;
        foreach (EnemyHealth e in alvos) if (e == null || e.IsDead || e.CurrentHealth < e.MaxHealth) n++;
        return n;
    }

    private static void TirarInimigos()
    {
        foreach (EnemyHealth e in UnityEngine.Object.FindObjectsByType<EnemyHealth>()) UnityEngine.Object.Destroy(e.gameObject);
    }

    // Mapa da vila em volta do templo (para escolher o lugar): câmera de cima,
    // 16 px por unidade, grade a cada 1 unidade e linha forte a cada 5 (x e y múltiplos de 5).
    private static async Awaitable Mapa()
    {
        await IrPara("MainVillage");
        await Esperar(1f);
        Rect area = new Rect(-60f, -28f, 50f, 36f);
        const int Ppu = 16;
        int w = (int)(area.width * Ppu), h = (int)(area.height * Ppu);
        var go = new GameObject("Camera Mapa");
        var cam = go.AddComponent<Camera>();
        cam.CopyFrom(Camera.main);
        cam.orthographic = true;
        cam.orthographicSize = area.height / 2f;
        cam.aspect = area.width / area.height;
        cam.transform.position = new Vector3(area.center.x, area.center.y, -10f);
        var rt = new RenderTexture(w, h, 24) { filterMode = FilterMode.Point };
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        RenderTexture.active = null;
        for (int ux = Mathf.CeilToInt(area.xMin); ux <= area.xMax; ux++)
            for (int y = 0; y < h; y++)
            {
                int x = (int)((ux - area.xMin) * Ppu);
                if (x >= w) continue;
                bool forte = ux % 5 == 0;
                if (!forte && y % 2 == 1) continue;
                tex.SetPixel(x, y, Color.Lerp(tex.GetPixel(x, y), forte ? Color.red : Color.black, forte ? 0.8f : 0.35f));
            }
        for (int uy = Mathf.CeilToInt(area.yMin); uy <= area.yMax; uy++)
            for (int x = 0; x < w; x++)
            {
                int y = (int)((uy - area.yMin) * Ppu);
                if (y >= h) continue;
                bool forte = uy % 5 == 0;
                if (!forte && x % 2 == 1) continue;
                tex.SetPixel(x, y, Color.Lerp(tex.GetPixel(x, y), forte ? Color.red : Color.black, forte ? 0.8f : 0.35f));
            }
        tex.Apply();
        File.WriteAllBytes(Path.Combine("Prints", "mapa_escolas.png"), tex.EncodeToPNG());
        UnityEngine.Object.Destroy(go);
        rt.Release();
        Log($"OK    Prints/mapa_escolas.png: x {area.xMin}..{area.xMax}, y {area.yMin}..{area.yMax} (linhas vermelhas a cada 5)");
        ok++;
    }

    // ------------------------------------------------------------------
    // Save
    // ------------------------------------------------------------------

    private static void Save()
    {
        if (!Cultivo.Cultivador) Cultivo.AprenderCultivo();
        Escolas.Entrar(EscolaMarcial.Elementos, true);
        Escolas.Resetar();
        Escolas.Entrar(EscolaMarcial.Elementos, true);
        Dinheiro.Adicionar(50);
        Conferir(Escolas.Comprar(0), "comprou o Z por 50 pedras");
        EstadoMundo.Capturar();
        Conferir(EstadoMundo.Atual.escola == (int)EscolaMarcial.Elementos && EstadoMundo.Atual.tecnicas == 1,
            $"Capturar grava escola {EstadoMundo.Atual.escola} e técnicas {EstadoMundo.Atual.tecnicas}");
        Escolas.Resetar();
        Conferir(!Escolas.TemEscola, "resetar tira a escola");
        Escolas.Carregar(EstadoMundo.Atual.escola, EstadoMundo.Atual.tecnicas);
        Conferir(Escolas.Atual == EscolaMarcial.Elementos && Escolas.Aprendeu(0), $"carregar volta escola {Escolas.Atual} e máscara {Escolas.Mascara}");

        Conferir(typeof(DadosJogo).GetField("escola") != null && typeof(DadosJogo).GetField("tecnicas") != null, "DadosJogo tem escola e tecnicas");
        Escolas.Resetar();
    }

    // ------------------------------------------------------------------
    // Ajudantes
    // ------------------------------------------------------------------

    // Ponte da fazenda (corrimões seguram a jogadora) e as saídas novas da vila, ida e volta.
    // As placas com texto: a tecla E acende perto, a caixa abre, o texto cabe, e em inglês também.
    // Sons (18/12): música de cada cena, ambiente da caverna, efeitos carregando e passos andando de verdade.
    private static async Awaitable SonsJogo()
    {
        if (SceneManager.GetActiveScene().name == "MainMenu")
        {
            await Esperar(1.6f);
            Conferir(Sons.MusicaAtual == "musica_menu", $"MainMenu: música '{Sons.MusicaAtual}'");
        }
        foreach (string id in new[] { "ferr_machado", "ferr_picareta", "ferr_enxada", "ferr_regador", "passo_pedra", "passo_madeira", "passo_terra", "passo_grama", "passo_caverna" })
            Conferir(Sons.Variacoes(id) >= 3, $"efeito {id}: {Sons.Variacoes(id)} variações");
        foreach (var (cena, musica, amb) in new[] { ("MainFarm", "musica_jogo", ""), ("MainVillage", "musica_jogo", ""), ("Floresta", "musica_jogo", ""), ("Mines", "musica_jogo", ""), ("Masmorra", "", "cav_ambiente") })
        {
            await IrPara(cena);
            await Esperar(1.6f);   // termina a troca de música
            Conferir(Sons.MusicaAtual == musica && Sons.AmbienteAtual == amb, $"{cena}: música '{Sons.MusicaAtual}', ambiente '{Sons.AmbienteAtual}'");
            Player p = UnityEngine.Object.FindAnyObjectByType<Player>();
            PassosJogador passos = p != null ? p.GetComponent<PassosJogador>() : null;
            Conferir(passos != null, $"{cena}: jogadora tem os passos");
            if (passos == null) continue;
            foreach (var (tecla, nome) in new[] { (UnityEngine.InputSystem.Key.D, "direita"), (UnityEngine.InputSystem.Key.A, "esquerda") })
            {
                int antes = Sons.Tocados;
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(UnityEngine.InputSystem.Keyboard.current, new UnityEngine.InputSystem.LowLevel.KeyboardState(tecla));
                await Esperar(1.2f);
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(UnityEngine.InputSystem.Keyboard.current, new UnityEngine.InputSystem.LowLevel.KeyboardState());
                await Esperar(0.3f);
                int n = Sons.Tocados - antes;
                Conferir(n >= 3 && n <= 6 && Sons.UltimoTocado.StartsWith("passo_"), $"{cena}: andando para a {nome} tocou {n} passos ({Sons.UltimoTocado}, chão {passos.Chao()})");
            }
        }
        // não volta para o MainMenu: trocar de cena direto para o menu (sem a pausa "Tela Inicial") deixa a HUD do jogo por cima do menu
        // a música do menu é conferida ao dar Play na MainMenu: no começo do teste já tem que estar tocando
    }

    private static async Awaitable Placas()
    {
        string idioma = Idioma.Atual;
        try
        {
            foreach (var (cena, quantas) in new[] { ("MainVillage", 4), ("Floresta", 1), ("Mines", 1) })
            {
                await IrPara(cena);
                PlacaInformativa[] placas = UnityEngine.Object.FindObjectsByType<PlacaInformativa>();
                Conferir(placas.Length == quantas, $"{cena}: {placas.Length} placas com texto");
                foreach (PlacaInformativa placa in placas)
                {
                    Por((Vector2)placa.transform.position + new Vector2(0f, 0.3f));   // pés logo abaixo da placa
                    await Esperar(0.6f);
                    Conferir(placa.Perto, $"{placa.id}: tecla E acende de perto");
                    foreach (string i in new[] { Idioma.Portugues, Idioma.Ingles })
                    {
                        Idioma.Atual = i;
                        UnityEngine.InputSystem.InputSystem.QueueStateEvent(UnityEngine.InputSystem.Keyboard.current, new UnityEngine.InputSystem.LowLevel.KeyboardState(UnityEngine.InputSystem.Key.E));   // a tecla de verdade
                        await Esperar(0.1f);
                        UnityEngine.InputSystem.InputSystem.QueueStateEvent(UnityEngine.InputSystem.Keyboard.current, new UnityEngine.InputSystem.LowLevel.KeyboardState());
                        await Esperar(0.3f);
                        var d = UnityEngine.Object.FindAnyObjectByType<DialogoNpc>();
                        Conferir(d != null, $"{placa.id}: abre a caixa");
                        if (d == null) continue;
                        foreach (string fala in placa.Falas)
                        {
                            var t = (TMPro.TextMeshProUGUI)typeof(DialogoNpc).GetField("texto", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(d);
                            string texto = Idioma.T(fala);
                            if (t.GetPreferredValues(texto, 1180f, 0f).y > 140f || (i == Idioma.Ingles && texto == fala)) Conferir(false, $"{placa.id}: texto não cabe ou sem tradução: {texto}");
                        }
                        await Esperar(3f);
                        ScreenCapture.CaptureScreenshot($"Prints/teste_placa_{placa.id}{(i == Idioma.Ingles ? "_en" : "")}.png");
                        await Esperar(0.4f);
                        typeof(DialogoNpc).GetMethod("Fechar", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(d, null);
                        await Esperar(0.3f);
                        Conferir(!DialogoNpc.Aberto, $"{placa.id}: fecha");
                    }
                    Idioma.Atual = Idioma.Portugues;
                }
            }
        }
        finally { Idioma.Atual = idioma; }
    }

    private static async Awaitable Estradas()
    {
        bool tutorial = Tutorial.Ligado;
        Tutorial.Ligado = false;
        try
        {
            await IrPara("MainFarm");
            // Empurra a colisão dela para cima e para baixo em vários pontos da ponte.
            foreach (float x in new[] { 16.3f, 17.5f, 19f, 21f, 23f, 24.5f, 25.7f })
            {
                Por(new Vector2(x, 14.2f));   // pés em ~13,2, no meio do tabuleiro
                Physics2D.SyncTransforms();
                var rb = Jogadora().GetComponent<Rigidbody2D>();
                var batidas = new RaycastHit2D[8];
                var filtro = new ContactFilter2D { useTriggers = false };
                int cima = rb.Cast(Vector2.up, filtro, batidas, 8f);
                float dCima = cima > 0 ? batidas[0].distance : 99f;
                int baixo = rb.Cast(Vector2.down, filtro, batidas, 8f);
                float dBaixo = baixo > 0 ? batidas[0].distance : 99f;
                Conferir(dCima < 3.2f && dBaixo < 3.2f, $"ponte x={x}: bloqueia a {dCima:0.0} para cima e {dBaixo:0.0} para baixo");
            }
            Por(new Vector2(12f, 14f));
            Physics2D.SyncTransforms();
            var livre = new RaycastHit2D[8];
            int lado = Jogadora().GetComponent<Rigidbody2D>().Cast(Vector2.right, new ContactFilter2D { useTriggers = false }, livre, 18f);
            Conferir(lado == 0, "atravessa a ponte de ponta a ponta" + (lado > 0 ? " (bateu em " + livre[0].collider.name + ")" : ""));
            Por(new Vector2(21f, 12.9f));
            await Esperar(1.5f);
            ScreenCapture.CaptureScreenshot("Prints/teste_ponte.png");
            await Esperar(1f);

            foreach (var (cena, saida) in new[] { ("LagoLuaAzul", "Saida para o Lago da Lua Azul"), ("MontanhaFerro", "Saida para a Montanha de Ferro") })
            {
                await IrPara("MainVillage");
                Por((Vector2)GameObject.Find(saida).transform.position + Vector2.up);
                await EsperarCena(cena);
                Conferir(SceneManager.GetActiveScene().name == cena, $"vila → {cena}");
                await Esperar(1.5f);
                Log($"chegou em {(Vector2)Jogadora().transform.position}");
                Conferir(SceneManager.GetActiveScene().name == cena, "não volta sozinha");
                ScreenCapture.CaptureScreenshot($"Prints/teste_chegada_{cena}.png");
                await Esperar(1f);
                Por((Vector2)GameObject.Find("Saida para a Vila").transform.position + Vector2.up);
                await EsperarCena("MainVillage");
                Conferir(SceneManager.GetActiveScene().name == "MainVillage", $"{cena} → vila");
                await Esperar(1.5f);
                Log($"voltou em {(Vector2)Jogadora().transform.position}");
                ScreenCapture.CaptureScreenshot($"Prints/teste_volta_{cena}.png");
                await Esperar(1f);
            }
        }
        finally { Tutorial.Ligado = tutorial; }
    }

    private static GameObject Jogadora() => GameObject.FindGameObjectWithTag("Player");

    private static void Por(Vector2 pivo)
    {
        GameObject eu = Jogadora();
        var rb = eu.GetComponent<Rigidbody2D>();
        eu.transform.position = pivo;
        if (rb != null) rb.position = pivo;
    }

    // Espera em tempo real (as janelas pausam o jogo com timeScale 0).
    // Veste o personagem masculino (como se fosse escolhido na tela de criação).
    private static void VestirMasculino()
    {
        if (EstadoMundo.Atual == null) EstadoMundo.DefinirPersonagem("Teste", "Teste", "", SkinJogador.Masculino);
        EstadoMundo.Atual.skin = SkinJogador.Masculino;
        AparenciaJogador.Vestir();
        GameObject eu = Jogadora();
        Conferir(eu != null && eu.GetComponent<AparenciaJogador>() != null, "skin masculina vestida (AparenciaJogador na jogadora)");
    }

    // Espera olhando o quadro que está na tela (o "Visual" da OrdemPelosPes) e anota de que pasta veio.
    private static async Awaitable EsperarOlhando(GameObject eu, float segundos, string etapa)
    {
        float fim = Time.realtimeSinceStartup + segundos;
        Transform t = eu != null ? eu.transform.Find("Ordem pelos pes/Visual") : null;
        SpriteRenderer visivel = t != null ? t.GetComponent<SpriteRenderer>() : null;
        while (Time.realtimeSinceStartup < fim)
        {
            await Awaitable.NextFrameAsync();
            if (visivel == null || visivel.sprite == null) continue;
            string caminho = AssetDatabase.GetAssetPath(visivel.sprite);
            string pasta = caminho.Contains("/Escolas/PosesMasc/") ? "Escolas/PosesMasc"
                : caminho.Contains("/Escolas/Poses/") ? "Escolas/Poses (dela)"
                : caminho.Contains("/MCMasc/") ? "MCMasc"
                : caminho.Contains("/MCFemPrata/") ? "MCFemPrata"
                : caminho.Contains("/MCFem/") ? "MCFem (dela)"
                : string.IsNullOrEmpty(caminho) ? "(feito em memória)" : caminho;
            string chave = pasta + " | " + etapa;
            if (pasta.Contains("dela")) chave += " | " + visivel.sprite.name;
            pastasVistas[chave] = pastasVistas.TryGetValue(chave, out int n) ? n + 1 : 1;
        }
    }

    private static void RelatarPastas()
    {
        int dela = 0, poseDele = 0;
        foreach (var kv in pastasVistas)
        {
            Log($"  quadros: {kv.Key} = {kv.Value}");
            if (kv.Key.Contains("dela")) dela += kv.Value;
            if (kv.Key.StartsWith("Escolas/PosesMasc")) poseDele += kv.Value;
        }
        if (!masc) return;
        Conferir(dela == 0, $"nenhum quadro dela na tela com o personagem masculino ({dela})");
        Conferir(poseDele > 0 || Escolas.Atual == EscolaMarcial.Espada, $"poses das escolas dele apareceram ({poseDele} quadros)");
    }

    private static async Awaitable Esperar(float segundos)
    {
        float fim = Time.realtimeSinceStartup + segundos;
        while (Time.realtimeSinceStartup < fim) await Awaitable.NextFrameAsync();
    }

    private static async Awaitable IrPara(string cena)
    {
        if (SceneManager.GetActiveScene().name == cena) return;
        TransicaoTela.TrocarCena(cena);
        await EsperarCena(cena);
        await Esperar(2f);
    }

    private static async Awaitable EsperarCena(string cena)
    {
        await Esperar(1.2f);
        for (int i = 0; i < 100 && SceneManager.GetActiveScene().name != cena; i++) await Esperar(0.2f);
        await Esperar(1f);
    }

    private static void Conferir(bool condicao, string texto)
    {
        if (condicao) ok++; else falhas++;
        Log((condicao ? "OK    " : "FALHA ") + texto);
    }

    private static void Falha(string texto) { falhas++; Log("FALHA " + texto); }

    private static void Log(string texto)
    {
        Debug.Log("[TesteEscolas] " + texto);
        File.AppendAllText(Saida, texto + Environment.NewLine, Encoding.UTF8);
    }
}
