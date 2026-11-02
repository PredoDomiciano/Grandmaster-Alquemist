using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

// Monta o andar atual da masmorra quando a cena carrega: gera o mapa pela
// seed do andar, pinta os Tilemaps, cria minérios, inimigos, caixas de
// suprimento, luzes e decoração, e posiciona a jogadora. Também aplica o que
// já foi alterado no andar (persistência) e troca de andar pelos selos.
public class GerenciadorMasmorra : MonoBehaviour
{
    public static GerenciadorMasmorra Instancia { get; private set; }
    public static bool TrocandoDeCena { get; private set; }

    [Header("Tilemaps")]
    [SerializeField] private Tilemap tilemapFundo;
    [SerializeField] private Tilemap tilemapParedes;
    [SerializeField] private Tilemap tilemapChao;

    [Header("Peças")]
    [SerializeField] private TileBase tileRocha;
    [Tooltip("Peças do chão na ordem do molde de autotile (índice = posição na folha).")]
    [SerializeField] private TileBase[] tilesChao;
    [SerializeField] private int margemRocha = 10;

    [Header("Prefabs")]
    [SerializeField] private GameObject prefabMinerio;
    [SerializeField] private GameObject prefabInimigo;

    [Header("Minérios por profundidade")]
    [SerializeField] private Sprite[] mineriosRasos;
    [SerializeField] private Sprite[] mineriosMedios;
    [SerializeField] private Sprite[] mineriosFundos;

    [Header("Drops dos minérios (carvão e veio azul soltam a pedra padrão)")]
    [SerializeField] private GameObject dropSeixoJade;
    [SerializeField] private GameObject dropLascaCristal;
    [SerializeField] private GameObject dropCristalRoxo;
    [SerializeField] private GameObject dropBlocoJade;

    [Header("Ambiente")]
    [SerializeField] private Sprite[] luzesNaturais;   // cristais e cogumelos luminosos
    [SerializeField] private Sprite[] lanternas;       // lanternas de pedra (marcam os selos)
    [SerializeField] private Sprite[] ruinas;          // pilares e pedras com talismã
    [SerializeField] private Sprite[] rochas;
    [SerializeField] private Sprite[] vegetacao;       // cogumelos, samambaias, lascas de cristal
    [SerializeField] private Sprite spriteCaixaFechada;
    [SerializeField] private Sprite spriteCaixaAberta;
    [SerializeField] private Sprite spriteSaida;
    [SerializeField] private Sprite spriteEntrada;
    [SerializeField] private Material materialSprites;

    [Header("Caixas de suprimento")]
    [SerializeField] private ItemData[] recompensasBau;

    [Header("Cena")]
    [SerializeField] private string cenaSuperior = "Mines";
    [Range(0f, 1f)]
    [SerializeField] private float intensidadeLuzGlobal = 0.3f;

    private DadosAndar dadosAndar;
    private MapaMasmorra mapa;
    private Transform raizObjetos;
    private readonly HashSet<Vector2Int> ocupado = new HashSet<Vector2Int>();
    private readonly List<(int id, EnemyHealth vida)> inimigosVivos = new List<(int, EnemyHealth)>();
    private bool desafio;
    private TextMeshProUGUI hudAndar;
    private TextMeshProUGUI hudDetalhe;
    private const int IdInimigoExtra = 1000;
    private const int IdBauDesafio = 1000;

    public int AndarAtual => PersistenciaMasmorra.Dados.andarAtual;

    private void Awake()
    {
        Instancia = this;
        TrocandoDeCena = false;
    }

    private void OnDestroy()
    {
        if (Instancia == this)
        {
            Instancia = null;
        }
    }

    private void OnApplicationQuit()
    {
        TrocandoDeCena = true;
    }

    private void Start()
    {
        int andar = Mathf.Clamp(AndarAtual, 1, ParametrosAndar.AndarMaximo);
        dadosAndar = PersistenciaMasmorra.ObterAndar(andar);
        int maisFundoAntes = PersistenciaMasmorra.Dados.andarMaisFundo;
        PersistenciaMasmorra.Dados.andarMaisFundo = Mathf.Max(maisFundoAntes, andar);

        ResultadoGeracao resultado = ConstrutorAndar.Gerar(GeradoresMasmorra.Padrao(), dadosAndar.seed, andar);
        mapa = resultado.Mapa;
        Debug.Log($"[Masmorra] Andar {andar} (seed {dadosAndar.seed}) gerado em {resultado.TempoMs:0.0} ms, " +
                  $"{resultado.Tentativas} tentativa(s), válido: {resultado.Valido}.");

        raizObjetos = new GameObject("Andar " + andar).transform;
        Random.InitState(dadosAndar.seed); // sorteios visuais também se repetem igual ao voltar

        PintarTilemaps();
        CriarSelos();
        CriarMinerios(andar);
        CriarInimigos();
        PrepararDesafio(andar);
        CriarCaixas();
        CriarLuzes();
        CriarDecoracao();
        EscurecerAmbiente();
        PosicionarJogadora();
        MontarHud();
        AvisarChegada(andar, maisFundoAntes);

        PersistenciaMasmorra.Salvar();
    }

    private void Update()
    {
#if UNITY_EDITOR
        // Atalho de teste (só no Editor): abre as mesmas telas dos selos.
        // F9 = "Deseja descer mais?", F8 = "Sair da masmorra?".
        if (!DialogoMasmorra.Aberto && UnityEngine.InputSystem.Keyboard.current != null)
        {
            if (UnityEngine.InputSystem.Keyboard.current.f9Key.wasPressedThisFrame) PerguntarDescer();
            if (UnityEngine.InputSystem.Keyboard.current.f8Key.wasPressedThisFrame) PerguntarSair();
        }
#endif

        for (int i = inimigosVivos.Count - 1; i >= 0; i--)
        {
            if (inimigosVivos[i].vida == null || inimigosVivos[i].vida.IsDead)
            {
                AdicionarUnico(dadosAndar.inimigosDerrotados, inimigosVivos[i].id);
                inimigosVivos.RemoveAt(i);
                PersistenciaMasmorra.Salvar();
                AtualizarHud();
            }
        }

        VerificarDesafio();
    }

    // ------------------------------------------------------------------
    // Checkpoints e andares de desafio
    // ------------------------------------------------------------------

    private bool DesafioAtivo => desafio && !dadosAndar.desafioVencido;

    // Andares 10, 20, 30...: o dobro de inimigos e o selo de descida lacrado
    // até todos caírem. Os inimigos extras usam ids a partir de 1000, então
    // os derrotados ficam salvos como os outros.
    private void PrepararDesafio(int andar)
    {
        desafio = PersistenciaMasmorra.EhDesafio(andar);
        if (!desafio)
        {
            return;
        }

        if (!dadosAndar.desafioVencido && prefabInimigo != null)
        {
            var rnd = new System.Random(dadosAndar.seed + 777);
            int extras = Mathf.Max(3, mapa.Inimigos.Count);
            for (int i = 0, tentativas = 0; i < extras && tentativas < 400; tentativas++)
            {
                var c = new Vector2Int(rnd.Next(1, mapa.Largura - 1), rnd.Next(1, mapa.Altura - 1));
                if (!mapa.EhChao(c) || ocupado.Contains(c) || Vector2Int.Distance(c, mapa.Entrada) < 8f)
                {
                    continue;
                }
                int id = IdInimigoExtra + i;
                i++;
                Reservar(c, 1);
                if (dadosAndar.inimigosDerrotados.Contains(id))
                {
                    continue;
                }
                GameObject inimigo = Instantiate(prefabInimigo, new Vector3(c.x + 0.5f, c.y + 0.5f, 0f), Quaternion.identity, raizObjetos);
                inimigo.name = "Inimigo do Desafio " + i;
                inimigosVivos.Add((id, inimigo.GetComponent<EnemyHealth>()));
            }
        }

        if (dadosAndar.desafioVencido)
        {
            CriarBauDoDesafio();
        }
    }

    private void VerificarDesafio()
    {
        if (!DesafioAtivo || inimigosVivos.Count > 0)
        {
            return;
        }

        dadosAndar.desafioVencido = true;
        PersistenciaMasmorra.Salvar();
        CriarBauDoDesafio();
        AtualizarHud();
        AvisoTela.Mostrar("Desafio vencido!", "O selo foi liberado e um baú de recompensa apareceu.", TemaUI.Jade);
    }

    // Baú de recompensa ao lado do selo de descida.
    private void CriarBauDoDesafio()
    {
        Vector2Int lugar = mapa.Saida;
        foreach (var d in new[] { new Vector2Int(3, 0), new Vector2Int(-3, 0), new Vector2Int(0, -2), new Vector2Int(2, -2), new Vector2Int(-2, -2) })
        {
            var c = mapa.Saida + d;
            if (mapa.EhChao(c) && mapa.EhChao(c.x, c.y + 1))
            {
                lugar = c;
                break;
            }
        }
        bool aberta = dadosAndar.bausAbertos.Contains(IdBauDesafio);
        GameObject caixa = CriarObjeto("Bau do Desafio", spriteCaixaFechada, lugar, 5, true);
        caixa.transform.localScale = Vector3.one * 1.25f;
        AdicionarLuz(caixa.transform, new Color(1f, 0.8f, 0.35f), 3.5f, 1.1f);
        caixa.AddComponent<BauMasmorra>().Configurar(IdBauDesafio, recompensasBau, aberta, spriteCaixaAberta);
    }

    private void AvisarChegada(int andar, int maisFundoAntes)
    {
        if (DesafioAtivo)
        {
            AvisoTela.Mostrar($"Andar {andar}: Desafio", "Derrote todos os inimigos para liberar o selo de descida.", TemaUI.VermelhoAviso, 3.2f);
        }
        else if (PersistenciaMasmorra.EhCheckpoint(andar) && andar > maisFundoAntes)
        {
            AvisoTela.Mostrar("Checkpoint conquistado!", $"Agora o portal da pedreira pode te trazer direto ao andar {andar}.", TemaUI.Ouro);
        }
    }

    // ------------------------------------------------------------------
    // HUD do andar: placa no topo da tela
    // ------------------------------------------------------------------

    private void MontarHud()
    {
        Canvas canvas = TemaUI.CriarCanvas("HUD da Masmorra", 90);
        canvas.transform.SetParent(raizObjetos, false);
        Image placa = TemaUI.CriarImagem("Placa", canvas.transform, TemaUI.PlacaPequena, Color.white, new Vector2(520f, 92f), true);
        var rt = (RectTransform)placa.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -18f);

        hudAndar = TemaUI.CriarTexto("Andar", placa.transform, 34, TemaUI.Ouro, new Vector2(500f, 44f), new Vector2(0f, 14f));
        hudAndar.fontStyle = FontStyles.Bold;
        hudDetalhe = TemaUI.CriarTexto("Detalhe", placa.transform, 22, TemaUI.Jade, new Vector2(500f, 30f), new Vector2(0f, -22f));
        AtualizarHud();
    }

    private void AtualizarHud()
    {
        if (hudAndar == null)
        {
            return;
        }

        hudAndar.text = $"Masmorra  ·  Andar {AndarAtual}";
        if (DesafioAtivo)
        {
            hudDetalhe.text = $"Desafio: {inimigosVivos.Count} inimigo(s) restante(s)";
            hudDetalhe.color = TemaUI.VermelhoAviso;
        }
        else if (desafio)
        {
            hudDetalhe.text = "Desafio vencido";
            hudDetalhe.color = TemaUI.Jade;
        }
        else
        {
            int proximo = (AndarAtual / PersistenciaMasmorra.IntervaloCheckpoint + 1) * PersistenciaMasmorra.IntervaloCheckpoint;
            hudDetalhe.text = PersistenciaMasmorra.EhCheckpoint(AndarAtual) ? "Checkpoint" : $"Próximo checkpoint: andar {proximo}";
            hudDetalhe.color = TemaUI.Jade;
        }
    }

    // ------------------------------------------------------------------
    // Troca de andar e registro de alterações
    // ------------------------------------------------------------------

    public void PerguntarDescer()
    {
        if (AndarAtual >= ParametrosAndar.AndarMaximo)
        {
            DialogoMasmorra.Mostrar("Fim da masmorra",
                $"O andar {ParametrosAndar.AndarMaximo} é o mais fundo.", "Ok", null, null);
            return;
        }

        if (DesafioAtivo)
        {
            DialogoMasmorra.Mostrar("O selo está lacrado",
                $"Este é um andar de desafio.\nDerrote todos os inimigos para descer (faltam {inimigosVivos.Count}).",
                "Entendi", null, null);
            return;
        }

        int proximo = AndarAtual + 1;
        string extra = PersistenciaMasmorra.EhDesafio(proximo) ? "\nO próximo andar é um desafio!"
            : PersistenciaMasmorra.EhCheckpoint(proximo) ? "\nO próximo andar é um checkpoint." : "";
        DialogoMasmorra.Mostrar("Deseja descer mais?",
            $"Andar {AndarAtual}  >  Andar {proximo}{extra}", "Descer", "Ficar", Descer);
    }

    public void PerguntarSair()
    {
        DialogoMasmorra.Mostrar("Sair da masmorra?",
            "Você volta direto para a mina.\nO que já fez nos andares fica salvo.", "Sair", "Ficar", Sair);
    }

    public void Descer()
    {
        if (TrocandoDeCena)
        {
            return;
        }

        dadosAndar.concluido = true;
        DadosMasmorra dados = PersistenciaMasmorra.Dados;
        if (dados.andarAtual >= ParametrosAndar.AndarMaximo)
        {
            PersistenciaMasmorra.Salvar();
            return;
        }

        dados.andarAtual++;
        TrocarCena(SceneManager.GetActiveScene().name);
    }

    // Sai da masmorra direto para a mina, de qualquer andar.
    public void Sair()
    {
        if (!TrocandoDeCena)
        {
            ChegadaEntreCenas.AnotarOrigem(SceneManager.GetActiveScene().name);   // aparece na frente do portal
            TrocarCena(cenaSuperior);
        }
    }

    // Entrada vinda da pedreira, pelo portal da cena Mines: andar 1 ou um
    // checkpoint já conquistado (escolhido no SeletorAndar).
    public static void EntrarNoAndar(string cenaMasmorra, int andar)
    {
        PersistenciaMasmorra.Dados.andarAtual = Mathf.Clamp(andar, 1, Mathf.Max(1, PersistenciaMasmorra.UltimoCheckpoint));
        TrocarCena(cenaMasmorra);
    }

    public static void EntrarPeloTopo(string cenaMasmorra) => EntrarNoAndar(cenaMasmorra, 1);

    private static void TrocarCena(string cena)
    {
        PersistenciaMasmorra.Salvar();
        TrocandoDeCena = true;
        TransicaoTela.TrocarCena(cena);
    }

    public void RegistrarMinerioRemovido(int id)
    {
        AdicionarUnico(dadosAndar.mineriosRemovidos, id);
        PersistenciaMasmorra.Salvar();
    }

    public void RegistrarBauAberto(int id)
    {
        AdicionarUnico(dadosAndar.bausAbertos, id);
        PersistenciaMasmorra.Salvar();
    }

    private static void AdicionarUnico(List<int> lista, int id)
    {
        if (!lista.Contains(id))
        {
            lista.Add(id);
        }
    }

    // ------------------------------------------------------------------
    // Montagem do andar
    // ------------------------------------------------------------------

    private void PintarTilemaps()
    {
        tilemapFundo.ClearAllTiles();
        tilemapParedes.ClearAllTiles();
        tilemapChao.ClearAllTiles();

        int[] variacoes = { 48, 49, 50, 54, 55, 56 };

        for (int x = -margemRocha; x < mapa.Largura + margemRocha; x++)
        {
            for (int y = -margemRocha; y < mapa.Altura + margemRocha; y++)
            {
                var celula = new Vector3Int(x, y, 0);
                tilemapFundo.SetTile(celula, tileRocha);

                if (!mapa.EhChao(x, y))
                {
                    tilemapParedes.SetTile(celula, tileRocha);
                    continue;
                }

                int indice = AutotileBlob.Indice(mapa.EhChao, x, y);
                if (indice == AutotileBlob.IndiceMiolo && Random.value < 0.15f)
                {
                    indice = variacoes[Random.Range(0, variacoes.Length)];
                }
                if (indice < tilesChao.Length && tilesChao[indice] != null)
                {
                    tilemapChao.SetTile(celula, tilesChao[indice]);
                }
            }
        }

        // Os pontos do gerador já são reservados para não receberem decoração.
        Reservar(mapa.Entrada, 2);
        Reservar(mapa.Saida, 2);
        foreach (Vector2Int c in mapa.Minerios) Reservar(c, 1);
        foreach (Vector2Int c in mapa.Inimigos) Reservar(c, 1);
        foreach (Vector2Int c in mapa.Baus) Reservar(c, 1);
        foreach (Vector2Int c in mapa.Luzes) Reservar(c, 1);
    }

    private void CriarSelos()
    {
        GameObject saida = CriarObjeto("Selo de Descida", spriteSaida, mapa.Saida, 5, false);
        AdicionarLuz(saida.transform, new Color(0.45f, 0.75f, 1f), 5f, 1.2f);
        AdicionarGatilho(saida, true);
        CriarLanternasAoLado(mapa.Saida);

        GameObject entrada = CriarObjeto("Selo de Saida da Masmorra", spriteEntrada, mapa.Entrada, 5, false);
        AdicionarLuz(entrada.transform, new Color(0.5f, 1f, 0.65f), 4f, 0.9f);
        AdicionarGatilho(entrada, false);
        CriarLanternasAoLado(mapa.Entrada);
    }

    // Duas lanternas de pedra marcando o selo, como num santuário.
    private void CriarLanternasAoLado(Vector2Int selo)
    {
        Sprite lanterna = Sortear(lanternas);
        if (lanterna == null)
        {
            return;
        }

        foreach (int lado in new[] { -2, 2 })
        {
            var c = new Vector2Int(selo.x + lado, selo.y);
            if (mapa.EhChao(c) && mapa.EhChao(c.x, c.y + 1) && mapa.EhChao(c.x + System.Math.Sign(lado), c.y))
            {
                GameObject go = CriarObjeto(lanterna.name, lanterna, c, 5, true);
                AdicionarLuz(go.transform, new Color(1f, 0.75f, 0.45f), 4f, 0.9f);
            }
        }
    }

    private static void AdicionarGatilho(GameObject alvo, bool desce)
    {
        var gatilho = alvo.AddComponent<BoxCollider2D>();
        gatilho.isTrigger = true;
        // Vai um pouco abaixo da base do desenho: a colisão da jogadora fica nos pés.
        gatilho.size = new Vector2(1.8f, 1.8f);
        gatilho.offset = new Vector2(0f, 0.4f);
        alvo.AddComponent<PassagemMasmorra>().Desce = desce;
    }

    private void CriarMinerios(int andar)
    {
        for (int id = 0; id < mapa.Minerios.Count; id++)
        {
            Sprite sprite = MinerioDaProfundidade(andar);
            if (dadosAndar.mineriosRemovidos.Contains(id) || prefabMinerio == null)
            {
                continue;
            }

            GameObject minerio = Instantiate(prefabMinerio, PosicaoNoChao(mapa.Minerios[id]), Quaternion.identity, raizObjetos);
            minerio.name = sprite != null ? sprite.name : "Minerio";

            PrepararMinerio(minerio, sprite);

            minerio.AddComponent<MinerioMasmorra>().Id = id;

            GameObject drop = sprite != null ? DropDoMinerio(sprite.name) : null;
            Stone pedra = minerio.GetComponent<Stone>();
            if (pedra != null && drop != null)
            {
                pedra.DefinirDrop(drop);
            }

            if (sprite != null && BrilhaQi(sprite.name))
            {
                AdicionarLuz(minerio.transform, CorDoSprite(sprite.name), 2.5f, 0.6f);
            }
        }
    }

    // Raso: carvão e veios simples. Meio: jade e ferro estelar.
    // Fundo: jade de qi, ouro e minério de relâmpago.
    private Sprite MinerioDaProfundidade(int andar)
    {
        float t = (andar - 1) / (float)(ParametrosAndar.AndarMaximo - 1);
        float pesoRaso = Mathf.Clamp01(1f - t * 1.8f);
        float pesoMedio = Mathf.Clamp01(1f - Mathf.Abs(t - 0.45f) * 2.2f);
        float pesoFundo = Mathf.Clamp01(t * 1.8f - 0.6f);
        float total = pesoRaso + pesoMedio + pesoFundo;

        float sorteio = Random.value * total;
        if (sorteio < pesoRaso) return Sortear(mineriosRasos);
        if (sorteio < pesoRaso + pesoMedio) return Sortear(mineriosMedios);
        return Sortear(mineriosFundos);
    }

    private GameObject DropDoMinerio(string nome)
    {
        if (nome.Contains("Jade_Qi") || nome.Contains("Ouro")) return dropBlocoJade;
        if (nome.Contains("Relampago")) return dropCristalRoxo;
        if (nome.Contains("Estelar")) return dropLascaCristal;
        if (nome.Contains("Jade")) return dropSeixoJade;
        return null; // carvão e veio azul: pedra comum
    }

    private void CriarInimigos()
    {
        for (int id = 0; id < mapa.Inimigos.Count; id++)
        {
            if (dadosAndar.inimigosDerrotados.Contains(id) || prefabInimigo == null)
            {
                continue;
            }

            Vector2Int c = mapa.Inimigos[id];
            GameObject inimigo = Instantiate(prefabInimigo, new Vector3(c.x + 0.5f, c.y + 0.5f, 0f), Quaternion.identity, raizObjetos);
            inimigo.name = "Inimigo " + id;
            inimigosVivos.Add((id, inimigo.GetComponent<EnemyHealth>()));
        }
    }

    private void CriarCaixas()
    {
        for (int id = 0; id < mapa.Baus.Count; id++)
        {
            bool aberta = dadosAndar.bausAbertos.Contains(id);
            GameObject caixa = CriarObjeto("Caixa de Suprimentos " + id, spriteCaixaFechada, mapa.Baus[id], 5, true);
            AdicionarLuz(caixa.transform, new Color(1f, 0.85f, 0.4f), 2.5f, 0.7f);
            caixa.AddComponent<BauMasmorra>().Configurar(id, recompensasBau, aberta, spriteCaixaAberta);
        }
    }

    private void CriarLuzes()
    {
        foreach (Vector2Int c in mapa.Luzes)
        {
            Sprite sprite = Sortear(luzesNaturais);
            if (sprite == null)
            {
                continue;
            }

            GameObject luz = CriarObjeto(sprite.name, sprite, c, 5, true);
            AdicionarLuz(luz.transform, CorDoSprite(sprite.name), 4.5f, 1f);
        }
    }

    // Cada ponto de decoração vira um "canto" coerente: rocha encostada na
    // parede, uma pequena ruína (2-3 peças juntas) ou um tufo de cogumelos.
    private void CriarDecoracao()
    {
        foreach (Vector2Int c in mapa.Decoracoes)
        {
            if (ocupado.Contains(c))
            {
                continue;
            }

            bool pertoDaParede = ParedesProximas(c) >= 3;
            float sorteio = Random.value;

            if (pertoDaParede ? sorteio < 0.5f : sorteio < 0.1f)
            {
                ColocarSolido(Sortear(rochas), c);
            }
            else if (pertoDaParede ? sorteio < 0.7f : sorteio < 0.3f)
            {
                CriarRuina(c);
            }
            else
            {
                CriarTufo(c);
            }
        }
    }

    private void CriarRuina(Vector2Int centro)
    {
        int pecas = Random.Range(2, 4);
        Vector2Int[] posicoes = { centro, centro + new Vector2Int(2, 0), centro + new Vector2Int(-2, 0), centro + new Vector2Int(1, 2) };
        for (int i = 0; i < posicoes.Length && pecas > 0; i++)
        {
            if (ColocarSolido(Sortear(ruinas), posicoes[i]))
            {
                pecas--;
            }
        }
    }

    private void CriarTufo(Vector2Int centro)
    {
        int pecas = Random.Range(1, 4);
        for (int i = 0; i < pecas; i++)
        {
            Vector2Int c = i == 0 ? centro : centro + new Vector2Int(Random.Range(-1, 2), Random.Range(-1, 2));
            if (!mapa.EhChao(c) || ocupado.Contains(c) || mapa.Caminho.Contains(c))
            {
                continue;
            }

            Sprite sprite = Sortear(vegetacao);
            if (sprite != null)
            {
                CriarObjeto(sprite.name, sprite, c, 3, false);
                ocupado.Add(c);
            }
        }
    }

    private bool ColocarSolido(Sprite sprite, Vector2Int c)
    {
        if (sprite == null || !ConstrutorAndar.Cabe(mapa, c) || mapa.Caminho.Contains(c) || OcupadoAoRedor(c))
        {
            return false;
        }

        CriarObjeto(sprite.name, sprite, c, 5, true);
        Reservar(c, 1);
        return true;
    }

    private void EscurecerAmbiente()
    {
        foreach (Light2D luz in FindObjectsByType<Light2D>())
        {
            if (luz.lightType == Light2D.LightType.Global)
            {
                luz.intensity = intensidadeLuzGlobal;
            }
        }
    }

    private void PosicionarJogadora()
    {
        Player jogadora = FindAnyObjectByType<Player>();
        if (jogadora == null)
        {
            return;
        }

        // Nasce logo abaixo do selo de saída, sem pisar nele.
        int[,] dist = AnalisadorMapa.Distancias(mapa, mapa.Entrada);
        Vector2Int nascimento = mapa.Entrada;
        int melhor = int.MaxValue;
        for (int x = 0; x < mapa.Largura; x++)
        {
            for (int y = 0; y < mapa.Altura; y++)
            {
                if (dist[x, y] >= 3 && dist[x, y] < melhor && ParedesProximas(new Vector2Int(x, y)) == 0)
                {
                    melhor = dist[x, y];
                    nascimento = new Vector2Int(x, y);
                }
            }
        }

        Transform raiz = jogadora.transform.root;
        Vector3 deslocamento = raiz.position - jogadora.transform.position;
        raiz.position = new Vector3(nascimento.x + 0.5f, nascimento.y + 0.5f, raiz.position.z) + deslocamento;

        Rigidbody2D corpo = jogadora.GetComponentInParent<Rigidbody2D>();
        if (corpo != null)
        {
            corpo.position = jogadora.transform.position;
        }

        Camera cam = Camera.main;
        if (cam != null)
        {
            cam.transform.position = new Vector3(jogadora.transform.position.x, jogadora.transform.position.y, cam.transform.position.z);
        }
    }

    // ------------------------------------------------------------------
    // Auxiliares
    // ------------------------------------------------------------------

    private static Vector3 PosicaoNoChao(Vector2Int c)
    {
        return new Vector3(c.x + 0.5f, c.y + 0.05f, 0f);
    }

    // Sprites importados recortados no desenho e com pivô na base: o objeto
    // "pisa" no chão da célula, centralizado nela.
    private GameObject CriarObjeto(string nome, Sprite sprite, Vector2Int celula, int ordem, bool colisor)
    {
        var go = new GameObject(nome);
        go.transform.SetParent(raizObjetos, false);
        go.transform.position = PosicaoNoChao(celula);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = ordem;
        if (materialSprites != null)
        {
            sr.sharedMaterial = materialSprites;
        }

        if (colisor && sprite != null)
        {
            AjustarColisor(go.AddComponent<BoxCollider2D>(), sprite, 0.75f, 0.35f);
        }

        return go;
    }

    // O prefab da pedra foi feito para uma pedrinha de 14 px (colisor circular
    // minúsculo). Com o desenho maior do minério, troca por uma caixa do
    // tamanho do desenho: a picareta acerta e a jogadora não atravessa a pedra.
    // Ordem 5 (a mesma da jogadora) para a ordenação por altura funcionar.
    public static void PrepararMinerio(GameObject minerio, Sprite sprite)
    {
        // A picareta só acerta objetos na camada "Stone".
        int camadaPedra = LayerMask.NameToLayer("Stone");
        if (camadaPedra >= 0) foreach (Transform t in minerio.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = camadaPedra;
        SpriteRenderer sr = minerio.GetComponentInChildren<SpriteRenderer>();
        if (sr != null)
        {
            if (sprite != null)
            {
                sr.sprite = sprite;
            }
            sr.sortingOrder = 5;
        }

        foreach (Collider2D antigo in minerio.GetComponents<Collider2D>())
        {
            if (!(antigo is BoxCollider2D))
            {
                if (Application.isPlaying) Destroy(antigo); else DestroyImmediate(antigo);
            }
        }

        BoxCollider2D caixa = minerio.GetComponent<BoxCollider2D>();
        if (caixa == null)
        {
            caixa = minerio.AddComponent<BoxCollider2D>();
        }

        if (sr != null && sr.sprite != null)
        {
            AjustarColisor(caixa, sr.sprite, 0.85f, 0.5f);
        }
    }

    // Colisor na base do desenho: largura proporcional e profundidade
    // suficiente para a jogadora não "entrar" no objeto.
    private static void AjustarColisor(BoxCollider2D caixa, Sprite sprite, float fracaoLargura, float fracaoAltura)
    {
        Bounds b = sprite.bounds;
        float largura = Mathf.Max(0.5f, b.size.x * fracaoLargura);
        float altura = Mathf.Clamp(b.size.y * fracaoAltura, 0.4f, 0.9f);
        caixa.size = new Vector2(largura, altura);
        caixa.offset = new Vector2(b.center.x, b.min.y + altura / 2f);
    }

    private static void AdicionarLuz(Transform pai, Color cor, float raio, float intensidade)
    {
        var go = new GameObject("Luz");
        go.transform.SetParent(pai, false);
        go.transform.localPosition = new Vector3(0f, 0.8f, 0f);

        Light2D luz = go.AddComponent<Light2D>();
        luz.lightType = Light2D.LightType.Point;
        luz.color = cor;
        luz.pointLightOuterRadius = raio;
        luz.pointLightInnerRadius = raio * 0.15f;
        luz.intensity = intensidade;

        go.AddComponent<LuzTremula>().Intensidade = intensidade;
    }

    private void Reservar(Vector2Int c, int raio)
    {
        for (int dx = -raio; dx <= raio; dx++)
        {
            for (int dy = -raio; dy <= raio + 1; dy++)
            {
                ocupado.Add(new Vector2Int(c.x + dx, c.y + dy));
            }
        }
    }

    private bool OcupadoAoRedor(Vector2Int c)
    {
        for (int dx = -1; dx <= 1; dx++)
        {
            for (int dy = 0; dy <= 1; dy++)
            {
                if (ocupado.Contains(new Vector2Int(c.x + dx, c.y + dy)))
                {
                    return true;
                }
            }
        }
        return false;
    }

    private int ParedesProximas(Vector2Int c)
    {
        int paredes = 0;
        for (int x = c.x - 2; x <= c.x + 2; x++)
        {
            for (int y = c.y - 1; y <= c.y + 2; y++)
            {
                if (!mapa.EhChao(x, y))
                {
                    paredes++;
                }
            }
        }
        return paredes;
    }

    private static Sprite Sortear(Sprite[] sprites)
    {
        return sprites == null || sprites.Length == 0 ? null : sprites[Random.Range(0, sprites.Length)];
    }

    private static bool BrilhaQi(string nome)
    {
        return nome.Contains("Jade") || nome.Contains("Ouro") || nome.Contains("Relampago") || nome.Contains("Estelar");
    }

    private static Color CorDoSprite(string nome)
    {
        if (nome.Contains("Azul") || nome.Contains("Estelar") || nome.Contains("Relampago")) return new Color(0.45f, 0.7f, 1f);
        if (nome.Contains("Vermelho") || nome.Contains("Rubi")) return new Color(1f, 0.4f, 0.35f);
        if (nome.Contains("Rosa")) return new Color(1f, 0.55f, 0.85f);
        if (nome.Contains("Jade") || nome.Contains("Verde")) return new Color(0.45f, 1f, 0.65f);
        if (nome.Contains("Dourado") || nome.Contains("Ouro")) return new Color(1f, 0.85f, 0.4f);
        if (nome.Contains("Roxo")) return new Color(0.75f, 0.45f, 1f);
        if (nome.Contains("Laranja")) return new Color(1f, 0.6f, 0.3f);
        if (nome.Contains("Branco")) return new Color(0.85f, 0.95f, 1f);
        return new Color(1f, 0.75f, 0.45f);
    }
}
