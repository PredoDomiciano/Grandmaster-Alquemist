using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

// Teste ao vivo dos minijogos, dentro do Play, sem clicar em nada: um "piloto" segura e solta
// o comando olhando a posição do peixe / a temperatura. Disparo: Temp/teste_minijogos.txt com
//   pesca     = puxa os 8 peixes até o fim e deixa um escapar;
//   ingles    = junto com os outros ("pesca alquimia ingles"), confere em inglês e volta o idioma;
//   alquimia  = refina uma pílula, refina outra errando um ingrediente e explode o caldeirão.
//   rompimento = janela, os 4 portões (acertando tudo) e um sem apertar nada (perde, e os materiais ficam);
//   tomo      = a Circulação do Qi até aprender;
//   medita    = senta nas 3 aparências e nos 5 reinos, respira no ritmo e avança uma camada.
// Não mexe no save nem na mochila guardada no disco. Resultado em Prints/teste_minijogos.txt,
// fotos em Prints/teste_minijogo_*.png.
[InitializeOnLoad]
public static class TesteMinijogosAoVivo
{
    private static readonly string Gatilho = Path.Combine(Directory.GetCurrentDirectory(), "Temp", "teste_minijogos.txt");
    private static readonly string Saida = Path.Combine(Directory.GetCurrentDirectory(), "Prints", "teste_minijogos.txt");
    private static bool rodando;
    private static int ok, falhas;

    static TesteMinijogosAoVivo() { EditorApplication.update += Vigiar; }

    private static async void Vigiar()
    {
        if (rodando || !Application.isPlaying || !File.Exists(Gatilho)) return;
        string teste = File.ReadAllText(Gatilho).Trim().ToLowerInvariant();
        File.Delete(Gatilho);
        if (teste == "sair") { EditorApplication.isPlaying = false; return; }   // sai do Play (o arquivo de comandos só funciona fora dele)
        rodando = true;
        ok = falhas = 0;
        bool fundoAntes = Application.runInBackground, tutorialAntes = Tutorial.Ligado;
        string idiomaAntes = Idioma.Atual;
        Application.runInBackground = true;
        Tutorial.Ligado = false;
        Application.logMessageReceived += Erro;
        Log($"== {teste} ({DateTime.Now:HH:mm:ss}) ==");
        try
        {
            float espera = Time.realtimeSinceStartup + 2.5f;   // o tutorial da fazenda pode abrir ao entrar no Play
            while (Time.realtimeSinceStartup < espera || Tutorial.IdAberto != null) { if (Tutorial.IdAberto != null) Tutorial.AvancarTeste(); await Awaitable.NextFrameAsync(); }
            if (teste.Contains("ingles")) Idioma.Atual = Idioma.Ingles;
            if (teste.Contains("pescaver")) await PescaVer();
            else if (teste.Contains("pesca")) await Pesca();
            if (teste.Contains("alquimia")) await Alquimia();
            if (teste.Contains("rompimento")) await Rompimento();
            if (teste.Contains("tomo")) await Tomo();
            if (teste.Contains("medita")) await Medita();
        }
        catch (Exception e) { Falha("exceção: " + e); }
        Application.logMessageReceived -= Erro;
        MinigamePesca.SegurarTeste = MinigameAlquimia.SegurarTeste = null;
        MinigameRompimento.Automatico = 0;
        Meditacao.RespirarSozinha = false;
        Tutorial.Ligado = tutorialAntes;
        Idioma.Atual = idiomaAntes;
        Application.runInBackground = fundoAntes;
        Log($"== fim de {teste}: {ok} ok, {falhas} falhas ==");
        rodando = false;
    }

    // pescaver (18/12): a jogadora pescando de verdade na MainFarm, nas 3 aparências e 4 direções; fotos
    // ampliadas de cada fase (armando, arremesso, esperando, mordida) em Prints/pescaver_<skin>_<dir>_<fase>.png.
    private static async Awaitable PescaVer()
    {
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "MainFarm")
        {
            TransicaoTela.TrocarCena("MainFarm");
            await Esperar(1.2f);
            for (int i = 0; i < 100 && UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "MainFarm"; i++) await Esperar(0.2f);
            await Esperar(2f);
        }
        Player p = UnityEngine.Object.FindAnyObjectByType<Player>();
        var inv = p.GetComponent<InventoryManager>();
        var vara = Resources.Load<ItemFerramenta>("Ferramentas/VaraPesca");
        int slot = 8;
        InventorySlot antes = inv.slots[slot];
        inv.slots[slot] = new InventorySlot(vara, 1);
        int selAntes = inv.SelectedIndex;
        inv.SelectSlot(slot);
        string skinAntes = EstadoMundo.Atual.skin;
        var agua = new System.Collections.Generic.List<UnityEngine.Tilemaps.Tilemap>();
        foreach (var tm in UnityEngine.Object.FindObjectsByType<UnityEngine.Tilemaps.Tilemap>()) if (tm.name.Contains("Water") && !tm.name.Contains("Ponte")) agua.Add(tm);
        bool Agua(Vector3 w) { foreach (var tm in agua) if (tm.HasTile(tm.WorldToCell(w))) return true; return false; }
        Vector3 inicio = p.transform.position;
        // Só lugares onde a câmera alcança: dentro do limite da câmera (Confiner) com meia tela de folga.
        // Antes o teste achava água fora do mapa jogável e a câmera ficava presa na borda.
        Bounds limite = new Bounds(inicio, Vector3.one * 9999f);
        foreach (var conf in UnityEngine.Object.FindObjectsByType<Unity.Cinemachine.CinemachineConfiner2D>())
            if (conf.isActiveAndEnabled && conf.BoundingShape2D != null) { limite = conf.BoundingShape2D.bounds; break; }
        float meiaAltura = Camera.main.orthographicSize, meiaLargura = meiaAltura * Camera.main.aspect;
        limite.Expand(new Vector3(-2f * meiaLargura, -2f * meiaAltura, 0f));
        Log($"  limite da câmera para a jogadora: {limite.min} a {limite.max} (tela {2f * meiaLargura:0.0} x {2f * meiaAltura:0.0})");
        try
        {
            foreach (string skin in new[] { SkinJogador.Classica, SkinJogador.Feminina, SkinJogador.Masculino })
            {
                EstadoMundo.Atual.skin = skin;
                AparenciaJogador.Vestir();
                foreach (var (dir, nome) in new[] { (Vector2.right, "dir"), (Vector2.left, "esq"), (Vector2.down, "baixo"), (Vector2.up, "cima") })
                {
                    // ponto de terra com água 2 a 3 unidades à frente dos pés, o mais perto de onde ela estava
                    Vector3 melhor = Vector3.zero; float dist = float.MaxValue;
                    foreach (var tm in agua) foreach (var c in tm.cellBounds.allPositionsWithin)
                    {
                        if (!tm.HasTile(c)) continue;
                        Vector3 w = tm.GetCellCenterWorld(c);
                        Vector3 pes = w - (Vector3)(dir * 2.5f);
                        if (Agua(pes) || Agua(pes + (Vector3)dir) || Agua(pes - (Vector3)dir) || !Agua(pes + (Vector3)(dir * 2f))) continue;
                        if (Ocupado(pes)) continue;
                        Vector3 meio = pes + new Vector3(0f, 1.05f, 0f); meio.z = limite.center.z;
                        if (!limite.Contains(meio)) continue;
                        float d = (pes - inicio).sqrMagnitude;
                        if (d < dist) { dist = d; melhor = pes; }
                    }
                    if (dist == float.MaxValue) { Falha($"{nome}: sem lugar de pesca"); continue; }
                    PortaInterior.LevarPara(p, melhor + new Vector3(0f, 1.05f, 0f), null);   // câmera vai junto, sem deslizar
                    p.Olhar(dir);
                    await Esperar(0.8f);
                    var pesc = p.GetComponent<Pescaria>() ?? p.gameObject.AddComponent<Pescaria>();
                    pesc.Usar(vara);
                    float t0 = Time.realtimeSinceStartup;
                    foreach (var (ate, fase) in new[] { (0.1f, "1armando"), (0.27f, "2arremesso"), (0.5f, "3boia"), (1.4f, "4esperando") })
                    {
                        while (Time.realtimeSinceStartup - t0 < ate) await Awaitable.NextFrameAsync();
                        await FotoPerto(p.transform.position + (Vector3)(dir * 1.2f), $"pescaver_{skin}_{nome}_{fase}");
                    }
                    pesc.GetType().GetField("esperaMordida", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(pesc, 0f);
                    await Esperar(0.25f);
                    await FotoPerto(p.transform.position + (Vector3)(dir * 1.2f), $"pescaver_{skin}_{nome}_5mordida");
                    pesc.GetType().GetMethod("Recolher", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(pesc, new object[] { null });
                    Conferir(true, $"{skin} {nome}: fotos");
                }
            }
        }
        finally
        {
            EstadoMundo.Atual.skin = skinAntes;
            AparenciaJogador.Vestir();
            inv.slots[slot] = antes;
            inv.SelectSlot(selAntes);
            PortaInterior.LevarPara(p, inicio, null);   // volta com a câmera junto
        }
    }

    // Tem algo sólido nos pés? (ignora gatilhos, como o limite da câmera, que cobre o mapa inteiro)
    private static bool Ocupado(Vector3 pes)
    {
        foreach (Collider2D c in Physics2D.OverlapCircleAll(pes, 0.3f)) if (!c.isTrigger) return true;
        return false;
    }

    private static async Awaitable Esperar(float s) { float fim = Time.realtimeSinceStartup + s; while (Time.realtimeSinceStartup < fim) await Awaitable.NextFrameAsync(); }

    // foto de 7x5 unidades em volta de um ponto, ampliada 4x pixel a pixel
    private static async Awaitable FotoPerto(Vector3 centro, string nome)
    {
        while (Tutorial.IdAberto != null) { Tutorial.AvancarTeste(); await Awaitable.NextFrameAsync(); }   // nenhuma lição por cima da foto
        await Awaitable.EndOfFrameAsync();
        Texture2D tela = ScreenCapture.CaptureScreenshotAsTexture();
        Camera cam = Camera.main;
        float ppu = tela.height / (2f * cam.orthographicSize);
        Vector3 s = cam.WorldToScreenPoint(centro);
        int w = Mathf.RoundToInt(7f * ppu), h = Mathf.RoundToInt(5f * ppu);
        int x0 = Mathf.Clamp(Mathf.RoundToInt(s.x - w / 2f), 0, tela.width - w), y0 = Mathf.Clamp(Mathf.RoundToInt(s.y - h / 2f), 0, tela.height - h);
        var recorte = new Texture2D(w, h, TextureFormat.RGB24, false);
        recorte.SetPixels(tela.GetPixels(x0, y0, w, h));
        recorte.Apply();
        File.WriteAllBytes(Path.Combine("Prints", nome + ".png"), recorte.EncodeToPNG());
        UnityEngine.Object.Destroy(tela); UnityEngine.Object.Destroy(recorte);
    }

    private static async Awaitable Pesca()
    {
        foreach (ItemPeixe peixe in ItemPeixe.Todos)
        {
            if (TimeManager.Instance != null) TimeManager.Instance.hour = peixe.horaInicio >= 18 ? 21 : 10;   // peixe da noite: lago de noite
            bool? pescou = null;
            MinigamePesca.Abrir(peixe, p => pescou = p);
            var mg = UnityEngine.Object.FindAnyObjectByType<MinigamePesca>();
            float inicio = Time.realtimeSinceStartup;
            bool foto = false, fotoFim = false;
            float fim = 0f;
            while (pescou == null && Time.realtimeSinceStartup - inicio < 40f)
            {
                float rede = Campo<float>(mg, "posRede") + 0.13f, vel = Campo<float>(mg, "velRede"), alvo = Campo<float>(mg, "posPeixe");
                MinigamePesca.SegurarTeste = rede + vel * 0.28f < alvo;
                float passou = Time.realtimeSinceStartup - inicio;
                if (!foto && passou > 1.3f) { foto = true; Foto("pesca_" + peixe.name); }
                if (Campo<bool>(mg, "terminou")) { fim += Time.unscaledDeltaTime; if (!fotoFim && fim > 1.1f) { fotoFim = true; Foto("pesca_fim_" + peixe.name); } }
                await Awaitable.NextFrameAsync();
            }
            Conferir(pescou != null, $"{peixe.itemName}: terminou em {Time.realtimeSinceStartup - inicio:0.0} s ({(pescou == true ? "pescou" : "escapou")})");
            Conferir(Time.timeScale == 1f && !MinigamePesca.Aberto, "jogo voltou a andar");
            await Awaitable.NextFrameAsync();
        }

        bool? escapou = null;
        MinigamePesca.Abrir(ItemPeixe.Todos[0], p => escapou = !p);
        MinigamePesca.SegurarTeste = false;
        var m2 = UnityEngine.Object.FindAnyObjectByType<MinigamePesca>();
        m2.GetType().GetField("posPeixe", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(m2, 0.95f);
        float t0 = Time.realtimeSinceStartup;
        bool f2 = false;
        while (escapou == null && Time.realtimeSinceStartup - t0 < 30f)
        {
            m2.GetType().GetField("alvoPeixe", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(m2, 0.95f);
            if (!f2 && Campo<bool>(m2, "terminou")) { f2 = true; float ate = Time.realtimeSinceStartup + 0.35f; while (Time.realtimeSinceStartup < ate) await Awaitable.NextFrameAsync(); Foto("pesca_escapou"); }
            await Awaitable.NextFrameAsync();
        }
        Conferir(escapou == true, "rede longe do peixe: ele escapa");
    }

    private static async Awaitable Alquimia()
    {
        var jogadora = GameObject.FindGameObjectWithTag("Player");
        var mochila = jogadora != null ? jogadora.GetComponent<InventoryManager>() : null;
        if (mochila == null) { Falha("sem jogadora na cena"); return; }
        ReceitaPilula[] todas = ReceitaPilula.Todas();
        ReceitaPilula longa = todas[0];
        foreach (ReceitaPilula r in todas) if (r.ordem.Length > longa.ordem.Length) longa = r;

        await Refino(todas[0], mochila, "cura", false);
        await Refino(longa, mochila, "longa", true);

        MinigameAlquimia.Abrir(todas[1], mochila);
        MinigameAlquimia.SegurarTeste = true;
        var mg = UnityEngine.Object.FindAnyObjectByType<MinigameAlquimia>();
        float ini = Time.realtimeSinceStartup, fim = 0f;
        int fotos = 0;
        while (MinigameAlquimia.Aberto && Time.realtimeSinceStartup - ini < 15f)
        {
            if (fotos == 0 && Campo<float>(mg, "temperatura") > 0.92f) { fotos = 1; Foto("alquimia_quente"); }
            if (Campo<bool>(mg, "terminou")) { fim += Time.unscaledDeltaTime; if (fotos == 1 && fim > 0.14f) { fotos = 2; Foto("alquimia_explosao"); } if (fotos == 2 && fim > 0.75f) { fotos = 3; Foto("alquimia_fumaca"); } }
            await Awaitable.NextFrameAsync();
        }
        Conferir(!MinigameAlquimia.Aberto && fim > 0f && Time.timeScale == 1f, "chama no topo: explode e fecha");
    }

    private static async Awaitable Refino(ReceitaPilula receita, InventoryManager mochila, string nome, bool errar)
    {
        MinigameAlquimia.Abrir(receita, mochila);
        var mg = UnityEngine.Object.FindAnyObjectByType<MinigameAlquimia>();
        MethodInfo adicionar = mg.GetType().GetMethod("Adicionar", BindingFlags.NonPublic | BindingFlags.Instance);
        float ini = Time.realtimeSinceStartup, dentro = 0f, fim = 0f, pureza = 0f;
        int fotos = 0;
        while (MinigameAlquimia.Aberto && Time.realtimeSinceStartup - ini < 40f)
        {
            float t = Campo<float>(mg, "temperatura"), c = Campo<float>(mg, "centroFaixa");
            int prox = Campo<int>(mg, "proximo");
            MinigameAlquimia.SegurarTeste = t < c;
            dentro = Mathf.Abs(t - c) < 0.08f ? dentro + Time.unscaledDeltaTime : 0f;
            if (dentro > 1.1f && prox < receita.ordem.Length)
            {
                if (errar)
                {
                    errar = false;
                    foreach (ItemData i in receita.ordem) if (i != receita.ordem[prox]) { adicionar.Invoke(mg, new object[] { i }); break; }
                    await Awaitable.NextFrameAsync();
                    await Awaitable.NextFrameAsync();
                    Foto($"alquimia_{nome}_erro");
                }
                else adicionar.Invoke(mg, new object[] { receita.ordem[prox] });
                dentro = 0f;
                if (fotos == 0) { fotos = 1; for (int k = 0; k < 12; k++) await Awaitable.NextFrameAsync(); Foto($"alquimia_{nome}"); }
            }
            if (Campo<bool>(mg, "terminou")) { fim += Time.unscaledDeltaTime; if (fotos == 1 && fim > 1.2f) { fotos = 2; Foto($"alquimia_{nome}_fim"); } }
            else pureza = (float)mg.GetType().GetProperty("Pureza", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(mg);
            await Awaitable.NextFrameAsync();
        }
        Conferir(!MinigameAlquimia.Aberto && fim > 0f && Time.timeScale == 1f, $"{receita.nome} ({receita.ordem.Length} passos): refinada com {pureza:P0} em {Time.realtimeSinceStartup - ini:0.0} s");
        await Awaitable.WaitForSecondsAsync(0.3f);
    }

    private static async Awaitable Espera(float s) { float ate = Time.realtimeSinceStartup + s; while (Time.realtimeSinceStartup < ate) await Awaitable.NextFrameAsync(); }

    // Cultivo, fundação e mina voltam ao que eram; a mina usa dados falsos só na memória.
    private static async Awaitable Rompimento()
    {
        var mochila = GameObject.FindGameObjectWithTag("Player").GetComponent<InventoryManager>();
        FieldInfo campoMina = typeof(PersistenciaMasmorra).GetField("dados", BindingFlags.NonPublic | BindingFlags.Static);
        object minaAntes = PersistenciaMasmorra.Dados;
        int nivelAntes = Cultivo.Nivel;
        float qiAntes = Cultivo.Qi;
        var fundacaoAntes = Fundacao.Exportar();
        var mina = new DadosMasmorra();
        foreach (int a in new[] { 20, 40, 60, 80 }) mina.andares.Add(new DadosAndar { andar = a, desafioVencido = true });
        campoMina.SetValue(null, mina);
        try
        {
            for (int reino = 1; reino <= 4; reino++)
            {
                await Barreira(reino);
                TabelaRompimento.Conjunto c = TabelaRompimento.Carregar().DoReino(reino + 1);
                int cat = reino - 1, pedido = Fundacao.QuantidadePedida[cat];
                mochila.AddItem(c.minerios[cat], pedido);
                mochila.AddItem(c.plantas[cat], pedido);
                int tinha = mochila.Contar(c.minerios[cat]);
                JanelaRompimento.Abrir();
                var janela = UnityEngine.Object.FindAnyObjectByType<JanelaRompimento>();
                Conferir(janela != null, "a janela do rompimento abre");
                if (janela == null) continue;
                await Espera(0.3f);
                if (reino == 1) Foto("rompimento_janela_vazia");
                await Espera(0.3f);
                Escolher(janela, "minerioEscolhido", cat);
                Escolher(janela, "plantaEscolhida", cat);
                await Espera(1.4f);
                Foto("rompimento_janela_" + (reino + 1));
                await Espera(0.3f);
                if (reino == 1)
                {
                    float qi = Cultivo.Qi;
                    MinigameRompimento.Automatico = 2;
                    ClicarRomper(janela);
                    await Jogar("perde", 60f);
                    Conferir(Cultivo.Reino == 1 && Cultivo.Qi < qi && mochila.Contar(c.minerios[cat]) == tinha, "perder: mesmo reino, perde Qi e fica com os materiais");
                    await Barreira(reino);
                    JanelaRompimento.Abrir();
                    janela = UnityEngine.Object.FindAnyObjectByType<JanelaRompimento>();
                    Escolher(janela, "minerioEscolhido", cat);
                    Escolher(janela, "plantaEscolhida", cat);
                    await Espera(0.2f);
                }
                MinigameRompimento.Automatico = 1;
                ClicarRomper(janela);
                await Jogar("reino" + (reino + 1), 90f);
                Conferir(Cultivo.Reino == reino + 1 && mochila.Contar(c.minerios[cat]) == tinha - pedido, $"quebrar o portão leva para a {Cultivo.NomesReinos[reino + 1]} e gasta os materiais");
                await Espera(1.5f);
            }
            await Barreira(4);
            foreach (ItemPilulaAvanco p in Resources.FindObjectsOfTypeAll<ItemPilulaAvanco>()) if (p.reinoDestino == 5 && p.categoria != CategoriaMaterial.Supremo) { mochila.AddItem(p, 1); break; }
            JanelaRompimento.Abrir();
            var aba = UnityEngine.Object.FindAnyObjectByType<JanelaRompimento>();
            aba.GetType().GetField("modoPilula", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(aba, true);
            aba.GetType().GetMethod("MostrarConteudo", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(aba, null);
            await Espera(1.2f);
            Foto("rompimento_pilula");
            await Espera(0.3f);
            JanelaRompimento.Fechar();
        }
        finally
        {
            campoMina.SetValue(null, minaAntes);
            Fundacao.Carregar(fundacaoAntes);
            Cultivo.Carregar(nivelAntes, qiAntes);
        }
    }

    private static async Awaitable Barreira(int reino)
    {
        Cultivo.Carregar(reino * Cultivo.CamadasPorReino, 0f);
        Cultivo.Carregar(reino * Cultivo.CamadasPorReino, Cultivo.QiNecessario);
        await Awaitable.NextFrameAsync();
    }

    private static void Escolher(JanelaRompimento j, string campo, int valor)
    {
        j.GetType().GetField(campo, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(j, valor);
        j.GetType().GetMethod("MostrarConteudo", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(j, null);
    }

    private static void ClicarRomper(JanelaRompimento j)
    {
        foreach (var b in j.GetComponentsInChildren<UnityEngine.UI.Button>()) if (b.name == "Romper" && b.interactable) { b.onClick.Invoke(); return; }
        Falha("botão Romper não encontrado ou desligado");
    }

    private static async Awaitable Jogar(string nome, float limite)
    {
        float ini = Time.realtimeSinceStartup, fim = 0f;
        int fotos = 0;
        var mg = UnityEngine.Object.FindAnyObjectByType<MinigameRompimento>();
        while (MinigameRompimento.Aberto && Time.realtimeSinceStartup - ini < limite)
        {
            float passou = Time.realtimeSinceStartup - ini;
            if (fotos == 0 && passou > 3.1f) { fotos = 1; Foto($"rompimento_{nome}_1"); }
            if (fotos == 1 && MinigameRompimento.ProgressoAtual > 0.6f) { fotos = 2; Foto($"rompimento_{nome}_2"); }
            if (Campo<float>(mg, "fim") >= 0f) { fim += Time.unscaledDeltaTime; if (fotos < 3 && fim > 0.7f) { fotos = 3; Foto($"rompimento_{nome}_fim"); } }
            await Awaitable.NextFrameAsync();
        }
        Conferir(!MinigameRompimento.Aberto && Time.timeScale == 1f, $"portão ({nome}) terminou em {Time.realtimeSinceStartup - ini:0.0} s");
        await Awaitable.NextFrameAsync();
    }

    private static async Awaitable Tomo()
    {
        int nivelAntes = Cultivo.Nivel;
        float qiAntes = Cultivo.Qi;
        Cultivo.Carregar(0, 0f);
        MinigameCultivo.Abrir(null);
        var mg = UnityEngine.Object.FindAnyObjectByType<MinigameCultivo>();
        MethodInfo tentar = mg.GetType().GetMethod("Tentar", BindingFlags.NonPublic | BindingFlags.Instance);
        float ini = Time.realtimeSinceStartup, fim = 0f;
        int foto = 0;
        while (MinigameCultivo.Aberto && Time.realtimeSinceStartup - ini < 40f)
        {
            if (!Campo<bool>(mg, "terminou"))
            {
                float dentro = Mathf.Repeat(Campo<float>(mg, "angulo") - Campo<float>(mg, "inicioMarca"), 360f);
                if (dentro > 8f && dentro < Campo<float>(mg, "tamanhoMarca")) tentar.Invoke(mg, null);
                if (foto == 0 && Campo<int>(mg, "acertos") == 3) { foto = 1; Foto("tomo"); }
            }
            else { fim += Time.unscaledDeltaTime; if (foto == 1 && fim > 0.6f) { foto = 2; Foto("tomo_fim"); } }
            await Awaitable.NextFrameAsync();
        }
        Conferir(Cultivo.Nivel == 1 && Time.timeScale == 1f, $"tomo: aprendeu em {Time.realtimeSinceStartup - ini:0.0} s");
        Cultivo.Carregar(nivelAntes, qiAntes);
        await Espera(0.5f);
    }

    private static async Awaitable Medita()
    {
        var jogadora = GameObject.FindGameObjectWithTag("Player");
        var med = jogadora.GetComponent<Meditacao>();
        MethodInfo comecar = med.GetType().GetMethod("Comecar", BindingFlags.NonPublic | BindingFlags.Instance), parar = med.GetType().GetMethod("Parar", BindingFlags.NonPublic | BindingFlags.Instance);
        var animador = jogadora.GetComponent<Animator>();
        int nivelAntes = Cultivo.Nivel;
        float qiAntes = Cultivo.Qi;
        string skinAntes = EstadoMundo.Atual.skin;
        string[] skins = { SkinJogador.Feminina, SkinJogador.Masculino, null };
        for (int reino = 1; reino <= 5; reino++)
        {
            Cultivo.Carregar((reino - 1) * 9 + 2, 0f);
            EstadoMundo.Atual.skin = skins[reino % 3];
            await Espera(1f);
            comecar.Invoke(med, null);
            Conferir(med.Meditando && !animador.enabled, $"medita sentada no reino {reino} (skin {EstadoMundo.Atual.skin ?? "clássica"})");
            Meditacao.RespirarSozinha = reino >= 3;
            await Espera(reino == 5 ? 13f : 3f);
            Foto("medita_" + reino);
            await Espera(0.3f);
            if (reino == 5)
            {
                Conferir(med.Harmonia >= 3, $"respirando no ritmo: harmonia {med.Harmonia}");
                int antes = Cultivo.Nivel;
                Cultivo.AdicionarQi(Cultivo.QiNecessario);
                await Espera(0.35f);
                Foto("medita_avanco");
                Conferir(Cultivo.Nivel == antes + 1, "encher a barra avança a camada");
                await Espera(0.5f);
            }
            parar.Invoke(med, null);
            await Espera(0.2f);
            Conferir(!med.Meditando && animador.enabled, "levanta e volta a andar");
        }
        EstadoMundo.Atual.skin = skinAntes;
        Cultivo.Carregar(nivelAntes, qiAntes);
    }

    private static T Campo<T>(object o, string nome) => o as UnityEngine.Object == null ? default : (T)o.GetType().GetField(nome, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(o);
    private static void Foto(string nome) => ScreenCapture.CaptureScreenshot(Path.Combine("Prints", $"teste_minijogo_{nome}.png"));
    private static void Erro(string msg, string pilha, LogType tipo) { if (tipo == LogType.Error || tipo == LogType.Exception || msg.Contains("[Minijogos]")) Falha("console: " + msg); }
    private static void Conferir(bool certo, string texto) { if (certo) { ok++; Log("ok " + texto); } else Falha(texto); }
    private static void Falha(string texto) { falhas++; Log("FALHA " + texto); }
    private static void Log(string t) => File.AppendAllText(Saida, t + Environment.NewLine);
}
