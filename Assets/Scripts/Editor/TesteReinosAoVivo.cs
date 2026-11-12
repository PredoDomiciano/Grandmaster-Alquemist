using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

// Teste do que os reinos liberam, rodando dentro do Play (sem clicar em nada).
// Para disparar de fora do Unity (o Claude usa pelo PowerShell), basta criar o
// arquivo Temp/teste_reinos.txt com o nome do teste dentro:
//   fazenda  = adubo, mutante, planta espiritual, canalizador, tronco antigo e save;
//   toxina   = limite de 75 (90 no reino 4);
//   lava | pantano | ceu = perigos dos biomas (andares 42, 62, 82);
//   andar100 = vence o dragão e confere o aviso e o baú;
//   tg       = testes de 1000 gerações (fora do Play).
// Também pelo menu Ferramentas/Testes. Resultado em Prints/teste_reinos_vivo.txt.
[InitializeOnLoad]
public static class TesteReinosAoVivo
{
    private static readonly string Gatilho = Path.Combine(Directory.GetCurrentDirectory(), "Temp", "teste_reinos.txt");
    private static readonly string Saida = Path.Combine(Directory.GetCurrentDirectory(), "Prints", "teste_reinos_vivo.txt");
    private static bool rodando;
    private static int ok, falhas;

    static TesteReinosAoVivo()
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

    [MenuItem("Ferramentas/Testes/Reinos ao Vivo - Fazenda")] private static void MFazenda() => Rodar("fazenda");
    [MenuItem("Ferramentas/Testes/Reinos ao Vivo - Toxina")] private static void MToxina() => Rodar("toxina");
    [MenuItem("Ferramentas/Testes/Reinos ao Vivo - Andar 100")] private static void MAndar100() => Rodar("andar100");

    private static async void Rodar(string teste)
    {
        if (teste == "tg")
        {
            Log("== Testes do TG (1000 gerações) ==");
            TestesMasmorra.CompararTecnicas();
            TestesMasmorra.ValidacaoFinal();
            Log("TG: terminou (ver a pasta TestesMasmorra/ mais nova)");
            return;
        }
        if (!Application.isPlaying) { Log($"[{teste}] precisa estar no Play"); return; }

        rodando = true;
        ok = falhas = 0;
        Log($"== {teste} ({DateTime.Now:HH:mm:ss}) ==");
        try
        {
            switch (teste)
            {
                case "fazenda": await Fazenda(); break;
                case "toxina": await Toxina(); break;
                case "lava": await Perigo(42, PerigoBioma.Tipo.Lava); break;
                case "pantano": await Perigo(62, PerigoBioma.Tipo.PocaToxica); break;
                case "ceu": await Ceu(); break;
                case "andar100": await Andar100(); break;
                default: Log("teste desconhecido: " + teste); break;
            }
        }
        catch (Exception e)
        {
            Falha("exceção: " + e);
        }
        Log($"== fim de {teste}: {ok} ok, {falhas} falhas ==");
        rodando = false;
    }

    // ------------------------------------------------------------------
    // Fazenda: adubo, mutante, espiritual, canalizador, tronco e save
    // ------------------------------------------------------------------

    private static async Awaitable Fazenda()
    {
        await IrPara("MainFarm");
        var vida = Jogadora().GetComponent<PlayerHealth>();
        var mochila = Jogadora().GetComponent<InventoryManager>();
        var fazenda = UnityEngine.Object.FindAnyObjectByType<FarmManager>();
        Conferir(fazenda != null, "FarmManager na MainFarm");
        if (fazenda == null) return;

        Cultivo.Carregar(19, 0f);   // reino 3 (Tendões): adubo e machado espiritual
        Cultivo.AplicarNoJogador(vida, true);

        // Terreno livre: 6x6 abaixo e à direita da jogadora.
        List<Vector3Int> celulas = AcharTerreno(fazenda, 36);
        Conferir(celulas.Count >= 30, $"achou {celulas.Count} células livres para plantar");
        if (celulas.Count < 30) return;

        // --- Adubo + mutante (Arroz de Jade, comum) ---
        CropData arroz = RegistroItens.Planta("Crop_ArrozJade");
        mochila.AddItem(arroz.SeedItem, 30);
        var plantas = new List<Crop>();
        for (int i = 0; i < 30; i++)
        {
            fazenda.TillCell(celulas[i]);
            if (fazenda.TryPlant(celulas[i], arroz, mochila)) plantas.Add(fazenda.PlantaEm(celulas[i]));
        }
        Conferir(plantas.Count == 30, $"plantou {plantas.Count}/30 arroz");

        Crop amostra = plantas[0];
        bool adubou = amostra.Adubar();
        bool deNovo = amostra.Adubar();
        Conferir(adubou && !deNovo && amostra.WateredGrowthDays == 1, $"adubar pula 1 dia e só 1 vez por dia (dias={amostra.WateredGrowthDays})");

        int dias = 0;
        while (dias < 30 && plantas.Exists(p => p != null && !p.IsMature))
        {
            foreach (Crop p in plantas)
            {
                if (p == null || p.IsMature) continue;
                p.Adubar();
                fazenda.TryWaterCell(p.CellPosition, false);
            }
            NovoDia(fazenda);
            dias++;
        }
        int maduras = plantas.FindAll(p => p != null && p.IsMature).Count;
        int mutantes = plantas.FindAll(p => p != null && p.Mutante).Count;
        Conferir(maduras == 30, $"30 maduras em {dias} dias (adubando todo dia)");
        Conferir(mutantes > 0, $"mutantes: {mutantes}/30 (esperado ~15%)");

        Crop mutante = plantas.Find(p => p != null && p.Mutante);
        if (mutante != null)
        {
            ItemData comum = arroz.HarvestedItem, itemMut = arroz.ColheitaMutante;
            int antes = mochila.Contar(itemMut);
            Vector3Int cMut = mutante.CellPosition;
            bool colheu = fazenda.TryHarvest(cMut, mochila);
            Conferir(colheu && mochila.Contar(itemMut) > antes, $"colheita mutante foi para a mochila ({itemMut.itemName})");
            Conferir(LojaUI.Preco(itemMut) == LojaUI.Preco(comum) * 4, $"preço da mutante {LojaUI.Preco(itemMut)} = 4 x {LojaUI.Preco(comum)}");
            Conferir(Mutantes.Contar(mochila, comum) >= mochila.Contar(itemMut), "a mutante conta como a planta comum");
            fazenda.TillCell(cMut);
        }
        Jogadora().transform.position = fazenda.GetCellCenterFixed(celulas[0]) + new Vector3(-1.5f, 1.9f, 0f);
        await Awaitable.WaitForSecondsAsync(1.5f);
        Log("PRINT: plantas mutantes (aura vermelha/roxa)");
        await Awaitable.WaitForSecondsAsync(4f);

        // --- Planta espiritual: só cresce com água de Qi ---
        CropData junco = RegistroItens.Planta("Crop_JuncoRio");
        Vector3Int ce = celulas[30];
        fazenda.TillCell(ce);
        mochila.AddItem(junco.SeedItem, 1);
        fazenda.TryPlant(ce, junco, mochila);
        Crop esp = fazenda.PlantaEm(ce);
        fazenda.TryWaterCell(ce, false);
        NovoDia(fazenda);
        int semQi = esp.WateredGrowthDays;
        fazenda.TryWaterCell(ce, true);
        NovoDia(fazenda);
        Conferir(semQi == 0 && esp.WateredGrowthDays == 1, $"espiritual: água comum {semQi} dia, água de Qi +1 (={esp.WateredGrowthDays})");

        // --- Canalizador: rega o 5x5 com Qi toda manhã e gasta carga ---
        var item = RegistroItens.Item(CanalizadorQi.NomeItem) as ItemMovel;
        Conferir(item != null, "Movel_Canalizador no registro");
        if (item == null) return;
        Vector3Int centro = celulas[31] + new Vector3Int(8, 0, 0);
        for (int dx = -2; dx <= 2; dx++)
            for (int dy = -2; dy <= 2; dy++)
                if (dx != 0 || dy != 0) fazenda.TillCell(centro + new Vector3Int(dx, dy, 0));
        var criar = typeof(DecoracaoCasa).GetMethod("Criar", BindingFlags.NonPublic | BindingFlags.Static);
        var go = (GameObject)criar.Invoke(null, new object[] { item, (Vector2)fazenda.GetCellCenterFixed(centro) });
        var canal = go.GetComponent<CanalizadorQi>();
        canal.DefinirCarga(2);
        NovoDia(fazenda);
        Vector3Int doCanal = fazenda.GroundTilemap.WorldToCell(go.transform.position);
        Log($"   centro do teste {centro}, centro do canalizador {doCanal}, pos {go.transform.position}");
        for (int dy = 3; dy >= -3; dy--)
        {
            var linha = new StringBuilder("   ");
            for (int dx = -3; dx <= 3; dx++)
            {
                var c = centro + new Vector3Int(dx, dy, 0);
                linha.Append(fazenda.IsCellQi(c) ? 'Q' : fazenda.IsCellWatered(c) ? 'w' : fazenda.IsCellDry(c) ? 'd' : '.');
            }
            Log(linha.ToString());
        }
        int comQi = 0;
        for (int dx = -2; dx <= 2; dx++)
            for (int dy = -2; dy <= 2; dy++)
                if (fazenda.IsCellQi(centro + new Vector3Int(dx, dy, 0))) comQi++;
        Conferir(comQi >= 24 && canal.Carga == 1, $"canalizador: {comQi} células com Qi no 5x5, carga 2 -> {canal.Carga}");

        var bateria = RegistroItens.Item(CanalizadorQi.NomeBateria);
        mochila.AddItem(bateria, 1);
        canal.Usar();
        Conferir(canal.Carga == 1 + CanalizadorQi.CargaPorBateria && mochila.Contar(bateria) == 0, $"bateria: carga {canal.Carga}");
        vida.RestaurarVitais(vida.CurrentHealth, vida.CurrentStamina, 60, vida.Toxicity);
        int qiAntes = vida.CurrentQi;
        canal.Usar();
        Conferir(canal.Carga == 9 && vida.CurrentQi == qiAntes - CanalizadorQi.QiPorDia, $"sem bateria: -50 Qi ({qiAntes} -> {vida.CurrentQi}), carga {canal.Carga}");

        Jogadora().transform.position = go.transform.position + new Vector3(-1.5f, 0.5f, 0f);
        await Awaitable.WaitForSecondsAsync(1.5f);
        Log("PRINT: canalizador e o 5x5 azul");
        await Awaitable.WaitForSecondsAsync(4f);

        // --- Tronco antigo ---
        TroncoAntigo tronco = UnityEngine.Object.FindAnyObjectByType<TroncoAntigo>();
        Conferir(tronco != null, "tronco antigo na MainFarm");
        string idTronco = null;
        if (tronco != null)
        {
            idTronco = $"{tronco.gameObject.scene.name}/{tronco.name}";
            Jogadora().transform.position = tronco.transform.position + new Vector3(-1.2f, 0.9f, 0f);
            await Awaitable.WaitForSecondsAsync(0.5f);
            ItemData madeiraItem = RegistroItens.Item("Madeira_Antiga");
            int madeiraAntes = ContarNoChao("Madeira_Antiga") + mochila.Contar(madeiraItem);

            NaMao(mochila, "Machado_2");
            for (int i = 0; i < 12; i++) tronco.TakeHit(3);
            Conferir(tronco != null && !Caindo(tronco), "machado nível 2 não corta o tronco");

            NaMao(mochila, "Machado_4");   // reino 3 não aguenta o nível 4
            for (int i = 0; i < 12; i++) tronco.TakeHit(5);
            Conferir(!Caindo(tronco), "machado nível 4 no reino 3 (falta Qi) não corta");

            NaMao(mochila, "Machado_3");
            for (int i = 0; i < 9; i++) tronco.TakeHit(4);
            bool emPe9 = !Caindo(tronco);
            Log("PRINT: tronco depois de 9 golpes");
            await Awaitable.WaitForSecondsAsync(2.5f);
            tronco.TakeHit(4);
            Conferir(emPe9 && Caindo(tronco), "machado espiritual: em pé com 9 golpes, cai no 10º");
            await Awaitable.WaitForSecondsAsync(3f);
            int madeira = ContarNoChao("Madeira_Antiga") + mochila.Contar(madeiraItem) - madeiraAntes;
            Conferir(madeira >= 3 && madeira <= 5, $"soltou {madeira} Madeira Antiga, chão + ímã (3 a 5)");
            Conferir(EstadoMundo.TroncoCortado(idTronco, TroncoAntigo.DiasParaVoltar), "tronco marcado como cortado no save");
            Log("PRINT: madeira antiga no chão");
            await Awaitable.WaitForSecondsAsync(3f);
        }

        // --- Save: dormir grava o jogo.json; Continuar traz tudo de volta ---
        int mutAntes = 0;
        foreach (Crop p in fazenda.ListarPlantas()) if (p != null && p.Mutante) mutAntes++;
        int cargaAntes = canal.Carga;
        Vector3Int cQi = centro + new Vector3Int(1, 1, 0);
        bool qiAntesSave = fazenda.IsCellQi(cQi);
        EstadoMundo.SalvarNoDisco();
        string json = File.ReadAllText(EstadoMundo.Caminho);
        Conferir(json.Contains("\"qi\": true") && json.Contains("\"mutante\": true") && json.Contains("\"adubada\": true")
                 && json.Contains($"\"carga\": {cargaAntes}") && (idTronco == null || json.Contains(idTronco)),
                 "jogo.json tem qi, adubada, mutante, carga e o tronco cortado");

        Conferir(EstadoMundo.CarregarDoDisco(), "Continuar: leu o jogo.json");
        TransicaoTela.TrocarCena("MainFarm");
        await EsperarCena("MainFarm");
        await Awaitable.WaitForSecondsAsync(2f);
        fazenda = UnityEngine.Object.FindAnyObjectByType<FarmManager>();
        int mutDepois = 0;
        foreach (Crop p in fazenda.ListarPlantas()) if (p != null && p.Mutante) mutDepois++;
        CanalizadorQi canal2 = UnityEngine.Object.FindAnyObjectByType<CanalizadorQi>();
        Conferir(mutDepois == mutAntes, $"mutantes voltaram: {mutDepois}/{mutAntes}");
        Conferir(canal2 != null && canal2.Carga == cargaAntes, $"canalizador voltou com carga {(canal2 != null ? canal2.Carga : -1)}/{cargaAntes}");
        Conferir(fazenda.IsCellQi(cQi) == qiAntesSave, $"terra com Qi voltou ({qiAntesSave})");
        bool troncoSumiu = true;
        foreach (TroncoAntigo t in UnityEngine.Object.FindObjectsByType<TroncoAntigo>())
            if ($"{t.gameObject.scene.name}/{t.name}" == idTronco) troncoSumiu = false;
        Conferir(troncoSumiu, "tronco cortado continua fora depois de recarregar");
    }

    private static void NovoDia(FarmManager fazenda)
    {
        typeof(FarmManager).GetMethod("ProcessNewDay", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(fazenda, null);
    }

    private static List<Vector3Int> AcharTerreno(FarmManager fazenda, int quantas)
    {
        var lista = new List<Vector3Int>();
        Vector3Int baseCel = fazenda.GroundTilemap.WorldToCell(Jogadora().transform.position + new Vector3(0f, -0.9f, 0f));
        baseCel.z = 0;
        for (int raio = 2; raio < 30 && lista.Count < quantas; raio++)
            for (int dx = -raio; dx <= raio && lista.Count < quantas; dx++)
                for (int dy = -raio; dy <= raio && lista.Count < quantas; dy++)
                {
                    if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) != raio) continue;
                    var c = baseCel + new Vector3Int(dx, dy, 0);
                    if (lista.Contains(c) || !Livre(fazenda, c)) continue;
                    lista.Add(c);
                }
        return lista;
    }

    private static bool Livre(FarmManager fazenda, Vector3Int c)
    {
        if (fazenda.GroundTilemap.GetTile(c) == null || fazenda.PlantaEm(c) != null) return false;
        Vector2 centro = fazenda.GetCellCenterFixed(c);
        foreach (Collider2D col in Physics2D.OverlapBoxAll(centro, new Vector2(0.9f, 0.9f), 0f))
            if (!col.isTrigger) return false;
        foreach (Tilemap mapa in UnityEngine.Object.FindObjectsByType<Tilemap>())
        {
            if (mapa == fazenda.GroundTilemap || mapa.GetComponent<TilemapCollider2D>() == null) continue;
            if (mapa.GetTile(mapa.WorldToCell(centro)) != null) return false;
        }
        return true;
    }

    private static int ContarNoChao(string nomeItem)
    {
        int n = 0;
        foreach (CollectibleItem c in UnityEngine.Object.FindObjectsByType<CollectibleItem>())
            if (c.Item != null && c.Item.name == nomeItem) n++;
        return n;
    }

    private static bool Caindo(TroncoAntigo t)
    {
        if (t == null) return true;
        return (bool)typeof(TreeObject).GetField("caindo", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(t);
    }

    private static void NaMao(InventoryManager mochila, string nome)
    {
        mochila.slots[0] = new InventorySlot(RegistroItens.Item(nome), 1);
        mochila.AvisarMudanca();
        mochila.SelectSlot(0);
    }

    // ------------------------------------------------------------------
    // Toxina
    // ------------------------------------------------------------------

    private static async Awaitable Toxina()
    {
        var vida = Jogadora().GetComponent<PlayerHealth>();
        Cultivo.Carregar(10, 0f);   // reino 2
        Cultivo.AplicarNoJogador(vida, true);
        vida.RestaurarVitais(vida.MaxHealth, vida.MaxStamina, vida.CurrentQi, 70f);
        int v0 = vida.CurrentHealth;
        await Awaitable.WaitForSecondsAsync(4.5f);
        Conferir(vida.CurrentHealth == v0 && !vida.Intoxicada, $"toxina 70 no reino 2: sem perda ({v0} -> {vida.CurrentHealth})");

        vida.AddToxicity(10f);
        v0 = vida.CurrentHealth;
        await Awaitable.WaitForSecondsAsync(1f);
        Log("PRINT: aviso Intoxicada e gota verde");
        await Awaitable.WaitForSecondsAsync(4f);
        Conferir(vida.Intoxicada && vida.CurrentHealth <= v0 - 2, $"toxina {vida.Toxicity:0} (limite 75): perde vida ({v0} -> {vida.CurrentHealth})");

        Cultivo.Carregar(28, 0f);   // reino 4 (Ossos)
        Cultivo.AplicarNoJogador(vida, true);
        vida.RestaurarVitais(vida.MaxHealth, vida.MaxStamina, vida.CurrentQi, 80f);
        v0 = vida.CurrentHealth;
        await Awaitable.WaitForSecondsAsync(4.5f);
        Conferir(!vida.Intoxicada && vida.CurrentHealth == v0, $"toxina 80 no reino 4 (limite 90): sem perda ({v0} -> {vida.CurrentHealth})");

        vida.AddToxicity(12f);
        v0 = vida.CurrentHealth;
        await Awaitable.WaitForSecondsAsync(4.5f);
        Conferir(vida.Intoxicada && vida.CurrentHealth <= v0 - 2, $"toxina {vida.Toxicity:0} no reino 4: perde vida ({v0} -> {vida.CurrentHealth})");

        vida.ReduceToxicity(100f);
        Conferir(!vida.Intoxicada, "limpou a toxina");
    }

    // ------------------------------------------------------------------
    // Perigos dos biomas e andar 100
    // ------------------------------------------------------------------

    private static async Awaitable EntrarMasmorra(int andar)
    {
        GerenciadorMasmorra.EntrarNoAndar("Masmorra", andar);
        await EsperarCena("Masmorra");
        await Awaitable.WaitForSecondsAsync(3f);
        Conferir(GerenciadorMasmorra.Instancia != null && GerenciadorMasmorra.Instancia.AndarAtual == andar, $"entrou no andar {andar}");
    }

    private static void TirarInimigos()
    {
        foreach (EnemyHealth e in UnityEngine.Object.FindObjectsByType<EnemyHealth>()) UnityEngine.Object.Destroy(e.gameObject);
    }

    private static async Awaitable Perigo(int andar, PerigoBioma.Tipo tipo)
    {
        await EntrarMasmorra(andar);
        TirarInimigos();
        var vida = Jogadora().GetComponent<PlayerHealth>();
        Cultivo.Carregar(37, 0f);   // reino 5: aguenta o teste
        Cultivo.AplicarNoJogador(vida, true);
        vida.ReduceToxicity(100f);

        PerigoBioma alvo = null;
        foreach (PerigoBioma p in UnityEngine.Object.FindObjectsByType<PerigoBioma>()) if (p.tipo == tipo) { alvo = p; break; }
        int quantos = 0;
        foreach (PerigoBioma p in UnityEngine.Object.FindObjectsByType<PerigoBioma>()) if (p.tipo == tipo) quantos++;
        Conferir(alvo != null, $"{quantos} perigo(s) do tipo {tipo} no andar {andar}");
        if (alvo == null) return;

        SpriteRenderer sr = alvo.GetComponentInChildren<SpriteRenderer>();
        Vector2 centro = sr != null ? (Vector2)sr.bounds.center : (Vector2)alvo.transform.position;
        Jogadora().transform.position = centro + new Vector2(0f, 0.9f);
        TirarInimigos();
        int v0 = vida.CurrentHealth;
        float t0 = vida.Toxicity;
        await Awaitable.WaitForSecondsAsync(1f);
        Log("PRINT: jogadora em cima do perigo");
        await Awaitable.WaitForSecondsAsync(2f);
        if (tipo == PerigoBioma.Tipo.Lava)
            Conferir(QueimaduraMasmorra.Queimando && vida.CurrentHealth < v0, $"lava queima: vida {v0} -> {vida.CurrentHealth}");
        else
            Conferir(VenenoMasmorra.Envenenada && vida.Toxicity > t0, $"poça: veneno e toxina {t0:0.0} -> {vida.Toxicity:0.0}, vida {v0} -> {vida.CurrentHealth}");

        Jogadora().transform.position = centro + new Vector2(0f, 4f);
        await Awaitable.WaitForSecondsAsync(3f);
        int v1 = vida.CurrentHealth;
        await Awaitable.WaitForSecondsAsync(2f);
        Conferir(vida.CurrentHealth == v1, "fora do perigo para de machucar");
    }

    private static async Awaitable Ceu()
    {
        await EntrarMasmorra(82);
        TirarInimigos();
        var vida = Jogadora().GetComponent<PlayerHealth>();
        Cultivo.Carregar(37, 0f);
        Cultivo.AplicarNoJogador(vida, true);
        int raios = 0;
        bool printou = false;
        for (float t = 0f; t < 16f; t += 0.2f)
        {
            TirarInimigos();
            int agora = 0;
            foreach (RaioMasmorra r in UnityEngine.Object.FindObjectsByType<RaioMasmorra>()) if (r.name == "Raio") agora++;
            if (agora > 0 && !printou) { printou = true; Log("PRINT: raio do céu"); }
            raios = Mathf.Max(raios, agora);
            await Awaitable.WaitForSecondsAsync(0.2f);
        }
        Conferir(raios > 0, "caiu raio perto da jogadora em 16 s (a cada 9-14 s)");
    }

    private static async Awaitable Andar100()
    {
        await EntrarMasmorra(100);
        var vida = Jogadora().GetComponent<PlayerHealth>();
        Cultivo.Carregar(45, 0f);
        Cultivo.AplicarNoJogador(vida, true);
        await Awaitable.WaitForSecondsAsync(2f);
        int chefes = UnityEngine.Object.FindObjectsByType<InimigoDragao>().Length;
        Conferir(chefes == 1, "Dragão Azul Celeste no andar 100");
        for (int i = 0; i < 40; i++)
        {
            bool vivo = false;
            foreach (EnemyHealth e in UnityEngine.Object.FindObjectsByType<EnemyHealth>())
            {
                if (e.IsDead) continue;
                vivo = true;
                e.Invulneravel = false;
                e.TakeDamage(e.MaxHealth * 3);
            }
            if (!vivo) break;
            await Awaitable.WaitForSecondsAsync(0.5f);
        }
        await Awaitable.WaitForSecondsAsync(1f);
        Log("PRINT: aviso do auge do Houtian");
        await Awaitable.WaitForSecondsAsync(3f);
        Conferir(PersistenciaMasmorra.Dados != null, "andar 100 vencido");

        // Baú do desafio: leva a jogadora até ele (o E é apertado de fora).
        GameObject bau = null;
        foreach (GameObject go in UnityEngine.Object.FindObjectsByType<GameObject>())
            if (go.name.Contains("Desafio") && go.scene.name == "Masmorra" && go.GetComponent<SpriteRenderer>() != null) { bau = go; break; }
        Conferir(bau != null, "baú do dragão apareceu" + (bau != null ? $" ({bau.name})" : ""));
        if (bau != null) Jogadora().transform.position = bau.transform.position + new Vector3(0f, -0.4f, 0f);
    }

    // ------------------------------------------------------------------
    // Ajudantes
    // ------------------------------------------------------------------

    private static GameObject Jogadora() => GameObject.FindGameObjectWithTag("Player");

    private static async Awaitable IrPara(string cena)
    {
        if (SceneManager.GetActiveScene().name == cena) return;
        TransicaoTela.TrocarCena(cena);
        await EsperarCena(cena);
        await Awaitable.WaitForSecondsAsync(2f);
    }

    private static async Awaitable EsperarCena(string cena)
    {
        // Espera sair da cena atual (se for recarregar a mesma) e entrar na nova.
        await Awaitable.WaitForSecondsAsync(1.2f);
        for (int i = 0; i < 100 && SceneManager.GetActiveScene().name != cena; i++)
            await Awaitable.WaitForSecondsAsync(0.2f);
        await Awaitable.WaitForSecondsAsync(1f);
    }

    private static void Conferir(bool condicao, string texto)
    {
        if (condicao) ok++; else falhas++;
        Log((condicao ? "OK    " : "FALHA ") + texto);
    }

    private static void Falha(string texto) { falhas++; Log("FALHA " + texto); }

    private static void Log(string texto)
    {
        Debug.Log("[TesteReinos] " + texto);
        File.AppendAllText(Saida, texto + Environment.NewLine, Encoding.UTF8);
    }
}
