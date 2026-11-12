using System.Collections.Generic;
using UnityEngine;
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
    private int bioma;   // BiomaMasmorra: 1 a cada 20 andares (paleta e enfeites)
    private readonly HashSet<Vector2Int> ocupado = new HashSet<Vector2Int>();
    private readonly List<(int id, EnemyHealth vida)> inimigosVivos = new List<(int, EnemyHealth)>();
    private bool desafio;
    private const int IdBauDesafio = 1000;
    private const int IdChefe = 2000;
    private const int IdMorcegos = 3000;
    public const int AndarDoTomo = 5;   // o tomo de cultivo só cai daqui para baixo
    private GameObject tomoNoChao;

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
        // Cada entrada reconstrói o andar: semente nova (outro mapa), minérios,
        // baús e bichos de volta. Fica salvo só o que é progresso: andar mais
        // fundo, checkpoints e o guardião da arena vencido (com o baú dele).
        dadosAndar.seed = unchecked(ConstrutorAndar.SeedDoAndar(PersistenciaMasmorra.Dados.seedMundo, andar) * 31
                                    + System.Environment.TickCount + Random.Range(0, int.MaxValue));
        dadosAndar.mineriosRemovidos.Clear();
        dadosAndar.bausAbertos.RemoveAll(id => id != IdBauDesafio);
        dadosAndar.inimigosDerrotados.RemoveAll(id => id != IdChefe);
        int maisFundoAntes = PersistenciaMasmorra.Dados.andarMaisFundo;
        PersistenciaMasmorra.Dados.andarMaisFundo = Mathf.Max(maisFundoAntes, andar);

        // Andares de desafio (10, 20...) são arenas; os outros, minas.
        IGeradorMasmorra gerador = PersistenciaMasmorra.EhDesafio(andar) ? new GeradorArena() : GeradoresMasmorra.Padrao();
        ResultadoGeracao resultado = ConstrutorAndar.Gerar(gerador, dadosAndar.seed, andar);
        mapa = resultado.Mapa;
        Debug.Log($"[Masmorra] Andar {andar} (seed {dadosAndar.seed}) gerado em {resultado.TempoMs:0.0} ms, " +
                  $"{resultado.Tentativas} tentativa(s), válido: {resultado.Valido}.");

        raizObjetos = new GameObject("Andar " + andar).transform;
        bioma = BiomaMasmorra.DoAndar(andar);
        Random.InitState(dadosAndar.seed); // sorteios visuais também se repetem igual ao voltar
        EsculpirSalaObsidiana(andar);   // depois do gerador: os testes do TG não mudam

        PintarTilemaps();
        CriarSelos();
        CriarMinerios(andar);
        CriarInimigos();
        PrepararDesafio(andar);
        CriarCaixas();
        CriarSalaObsidiana(andar);
        CriarLuzes();
        CriarDecoracao();
        EscurecerAmbiente();
        PosicionarJogadora();
        AvisarChegada(andar, maisFundoAntes);
        OrdenarPelaBase.Aplicar();   // tudo do andar foi criado agora, depois da cena carregar

        PersistenciaMasmorra.Salvar();
    }

    private void Update()
    {
        // Os atalhos de teste (descer, sair, próximo guardião) ficam no menu de atalhos (F10).
        for (int i = inimigosVivos.Count - 1; i >= 0; i--)
        {
            if (inimigosVivos[i].vida == null || inimigosVivos[i].vida.IsDead)
            {
                if (inimigosVivos[i].vida != null)
                {
                    DroparLoot(inimigosVivos[i].vida);
                }
                AdicionarUnico(dadosAndar.inimigosDerrotados, inimigosVivos[i].id);
                inimigosVivos.RemoveAt(i);
                PersistenciaMasmorra.Salvar();
            }
        }

        VerificarDesafio();
        TrovaoDoCeu();
    }

    // Céu Estrelado (81-100): fora das arenas, um raio cai perto dos pés da
    // jogadora a cada 9-14 s (marca de 1 s antes: dá para sair).
    private float proximoTrovao = -1f;

    private void TrovaoDoCeu()
    {
        if (bioma != 4 || desafio || Time.timeScale == 0f) return;
        if (proximoTrovao < 0f) proximoTrovao = Time.time + Random.Range(9f, 14f);
        if (Time.time < proximoTrovao) return;
        proximoTrovao = Time.time + Random.Range(9f, 14f);

        Transform j = ProjetilMasmorra.Jogadora;
        if (j == null) return;
        Vector2 alvo = (Vector2)j.position + new Vector2(0f, -0.9f) + Random.insideUnitCircle * 1.2f;
        int dano = Mathf.RoundToInt(30f + (AndarAtual - 80) * 1.5f);
        RaioMasmorra.Cair(alvo, 1f, dano, 0.9f, 0.3f);
    }

    // ------------------------------------------------------------------
    // Checkpoints e andares de desafio
    // ------------------------------------------------------------------

    private bool DesafioAtivo => desafio && !dadosAndar.desafioVencido;

    // Andares 10, 20, 30...: arena com o guardião no centro e o selo de
    // descida lacrado até ele cair.
    private void PrepararDesafio(int andar)
    {
        desafio = PersistenciaMasmorra.EhDesafio(andar);
        if (!desafio)
        {
            return;
        }

        if (!dadosAndar.desafioVencido)
        {
            CriarGuardiao(andar);
        }
        else
        {
            CriarBauDoDesafio();
        }
    }

    // Andar 10: Pangolim Couraça-de-Bronze. Andar 20: Escorpião Rei de Jade.
    // Andar 30: Tigre Branco. Andar 40: Tartaruga Negra da Montanha. Andar 50:
    // Taotie, a Fera Devoradora. Andar 60: Pássaro Vermelhão. Andar 70:
    // Centopeia Gigante. Andar 80: Serpente de Nove Cabeças. Andar 90: Qilin do
    // Trovão. Andar 100: Dragão Azul Celeste. Sem o prefab de algum deles, o
    // Taotie (chefe) ou a tartaruga (guardião) tingidos e mais fortes fazem o papel.
    private void CriarGuardiao(int andar)
    {
        if (dadosAndar.inimigosDerrotados.Contains(IdChefe))
        {
            return;
        }

        int intervalo = PersistenciaMasmorra.IntervaloDesafio;
        GameObject escorpiao = Resources.Load<GameObject>("Inimigos/Escorpiao");
        GameObject tigre = Resources.Load<GameObject>("Inimigos/Tigre");
        GameObject tartaruga = Resources.Load<GameObject>("Inimigos/Tartaruga");
        GameObject taotie = Resources.Load<GameObject>("Inimigos/Taotie");
        GameObject passaro = Resources.Load<GameObject>("Inimigos/PassaroVermelhao");
        GameObject centopeia = Resources.Load<GameObject>("Inimigos/Centopeia");
        GameObject serpente = Resources.Load<GameObject>("Inimigos/Serpente");
        GameObject qilin = Resources.Load<GameObject>("Inimigos/Qilin");
        GameObject dragao = Resources.Load<GameObject>("Inimigos/Dragao");
        bool chefe = (andar / intervalo) % 2 == 1;   // 10, 30, 50...: chefe; 20, 40...: guardião do reino
        GameObject prefab = andar <= intervalo ? PrefabInimigo("Pangolim")
            : andar == intervalo * 10 && dragao != null ? dragao
            : andar == intervalo * 9 && qilin != null ? qilin
            : andar == intervalo * 8 && serpente != null ? serpente
            : andar == intervalo * 7 && centopeia != null ? centopeia
            : andar == intervalo * 6 && passaro != null ? passaro
            : chefe && andar >= intervalo * 5 && taotie != null ? taotie
            : chefe && tigre != null ? tigre
            : andar >= intervalo * 4 && tartaruga != null ? tartaruga
            : escorpiao != null ? escorpiao : PrefabInimigo("Pangolim");
        if (prefab == null)
        {
            return;
        }

        Vector2Int centro = GeradorArena.Centro;
        Reservar(centro, 3);
        GameObject guardiao = CriarInimigo(prefab, new Vector3(centro.x + 0.5f, centro.y + 0.5f, 0f), andar);
        if (andar == intervalo)
        {
            ChefeMasmorra.MostrarBarra(guardiao, "Pangolim Couraça-de-Bronze", new Color32(232, 170, 90, 255));
        }
        else if (andar == intervalo * 2 && prefab == escorpiao)
        {
            ChefeMasmorra.MostrarBarra(guardiao, "Escorpião Rei de Jade", new Color32(120, 230, 170, 255));
        }
        else if (andar == intervalo * 3 && prefab == tigre)
        {
            ChefeMasmorra.MostrarBarra(guardiao, "Tigre Branco", new Color32(170, 215, 255, 255));
        }
        else if (andar == intervalo * 4 && prefab == tartaruga)
        {
            ChefeMasmorra.MostrarBarra(guardiao, "Tartaruga Negra da Montanha", new Color32(90, 225, 185, 255));
        }
        else if (andar == intervalo * 5 && prefab == taotie)
        {
            ChefeMasmorra.MostrarBarra(guardiao, "Taotie, a Fera Devoradora", new Color32(255, 150, 60, 255));
        }
        else if (andar == intervalo * 6 && prefab == passaro)
        {
            ChefeMasmorra.MostrarBarra(guardiao, "Pássaro Vermelhão", new Color32(240, 90, 60, 255));
        }
        else if (andar == intervalo * 7 && prefab == centopeia)
        {
            ChefeMasmorra.MostrarBarra(guardiao, "Centopeia Gigante", new Color32(215, 130, 70, 255));
        }
        else if (andar == intervalo * 8 && prefab == serpente)
        {
            ChefeMasmorra.MostrarBarra(guardiao, "Serpente de Nove Cabeças", new Color32(150, 230, 70, 255));
        }
        else if (andar == intervalo * 9 && prefab == qilin)
        {
            ChefeMasmorra.MostrarBarra(guardiao, "Qilin do Trovão", new Color32(255, 230, 110, 255));
        }
        else if (andar == intervalo * 10 && prefab == dragao)
        {
            ChefeMasmorra.MostrarBarra(guardiao, "Dragão Azul Celeste", new Color32(110, 170, 240, 255));
        }
        else
        {
            ChefeMasmorra.Transformar(guardiao, andar);
        }
        inimigosVivos.Add((IdChefe, guardiao.GetComponent<EnemyHealth>()));
    }

    // Prefabs dos inimigos novos (Assets/Resources/Inimigos, criados pelo menu
    // Ferramentas/Masmorra/Criar Inimigos). Sem eles, usa o inimigo da cena.
    private GameObject PrefabInimigo(string nome)
    {
        GameObject prefab = Resources.Load<GameObject>("Inimigos/" + nome);
        return prefab != null ? prefab : prefabInimigo;
    }

    // Cria um inimigo já ajustado à profundidade: +12% de vida e +8% de dano
    // por andar (andar 50: ~7x a vida e ~5x o dano do andar 1).
    private GameObject CriarInimigo(GameObject prefab, Vector3 posicao, int andar)
    {
        return InstanciarInimigo(prefab, posicao, andar, raizObjetos);
    }

    // Também usado pela floresta (MonstrosDaFloresta).
    public static GameObject InstanciarInimigo(GameObject prefab, Vector3 posicao, int andar, Transform pai)
    {
        GameObject inimigo = Instantiate(prefab, posicao, Quaternion.identity, pai);
        OrdenarPelaBase.Ajustar(inimigo);
        int profundidade = Mathf.Max(0, andar - 1);
        inimigo.GetComponent<EnemyHealth>().MultiplicarVida(1f + 0.12f * profundidade);
        float fatorDano = 1f + 0.08f * profundidade;
        var novo = inimigo.GetComponent<InimigoBase>();
        if (novo != null) novo.MultiplicarDano(fatorDano);
        var antigo = inimigo.GetComponent<EnemyAI>();
        if (antigo != null) antigo.MultiplicarDano(fatorDano);
        return inimigo;
    }

    // Drops de um inimigo que acabou de cair: núcleo e cristal (chances no
    // prefab de cada um) e, enquanto o jogador não cultiva, o tomo.
    private void DroparLoot(EnemyHealth vida)
    {
        TentarDroparTomo(vida.transform.position);
        SortearDrops(vida, raizObjetos, materialSprites);
    }

    // Núcleo e cristal; a floresta usa o mesmo sorteio (MonstrosDaFloresta).
    public static void SortearDrops(EnemyHealth vida, Transform pai, Material material)
    {
        Vector3 posicao = vida.transform.position;
        InimigoBase inimigo = vida.GetComponent<InimigoBase>();
        if (inimigo == null)
        {
            return;
        }
        if (inimigo.nucleo != null && Random.value < inimigo.chanceNucleo)
        {
            ItemNoChao(inimigo.nucleo, posicao + new Vector3(-0.4f, 0f, 0f), new Color(1f, 0.55f, 0.3f), pai, material);
        }
        if (inimigo.cristal != null && Random.value < inimigo.chanceCristal)
        {
            ItemNoChao(inimigo.cristal, posicao + new Vector3(0.4f, 0.2f, 0f), new Color(0.6f, 0.85f, 1f), pai, material);
            AvisoTela.Mostrar("Cristal de Qi Celeste!", "Um cristal raro brilha no chão.", TemaUI.Jade, 2.4f);
        }
        if (inimigo.extra != null && Random.value < inimigo.chanceExtra)
        {
            ItemNoChao(inimigo.extra, posicao + new Vector3(0f, -0.35f, 0f), new Color(1f, 0.35f, 0.35f), pai, material);
        }
    }

    // Item que salta do inimigo, fica flutuando e vai para a mochila (AnimacaoDrop).
    public static GameObject ItemNoChao(ItemData item, Vector3 posicao, Color luz, Transform pai, Material material)
    {
        var go = new GameObject(item.itemName + " no Chao");
        go.transform.SetParent(pai, false);
        go.transform.position = posicao;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = item.icon;
        sr.sortingOrder = 6;
        if (material != null)
        {
            sr.sharedMaterial = material;
        }
        var colisor = go.AddComponent<CircleCollider2D>();
        colisor.isTrigger = true;
        colisor.radius = 0.45f;
        go.AddComponent<CollectibleItem>().Configurar(item, 1);
        go.GetComponent<AnimacaoDrop>().Lancar(posicao);
        AdicionarLuz(go.transform, luz, 2f, 0.8f);
        return go;
    }

    // Enquanto o jogador não sabe cultivar, cada inimigo derrotado pode
    // deixar cair o Tomo de Cultivo Simples, a partir do andar 5 (o Mestre da
    // vila avisa): 15% no andar 5, +10% por andar, até 75%. Só existe um por
    // vez (no chão ou na mochila).
    private void TentarDroparTomo(Vector3 posicao, bool forcar = false)
    {
        ItemTomo tomo = ItemTomo.Simples;
        if (tomo == null || Cultivo.Cultivador || tomoNoChao != null)
        {
            return;
        }

        InventoryManager inventario = FindAnyObjectByType<InventoryManager>();
        if (inventario != null && inventario.Possui(tomo))
        {
            return;
        }

        float chance = AndarAtual < AndarDoTomo ? 0f : Mathf.Min(0.15f + 0.1f * (AndarAtual - AndarDoTomo), 0.75f);
        if (!forcar && Random.value > chance)
        {
            return;
        }

        tomoNoChao = ItemNoChao(tomo, posicao, new Color(1f, 0.85f, 0.45f), raizObjetos, materialSprites);
        AvisoTela.Mostrar("Algo caiu do inimigo!", "Um tomo antigo brilha no chão.", TemaUI.Ouro, 2.4f);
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
        if (AndarAtual >= ParametrosAndar.AndarMaximo)
        {
            // Dragão Azul Celeste vencido: fim da 1ª mina e auge do Houtian.
            AvisoTela.Mostrar("Auge do Houtian", "A montanha se cala. O baú do dragão guarda o Núcleo do Trovão Celeste.", TemaUI.Ouro, 5f);
        }
        else
        {
            AvisoTela.Mostrar("Desafio vencido!", "O selo foi liberado e um baú de recompensa apareceu.", TemaUI.Jade);
        }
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
        Tingir(caixa);
        caixa.transform.localScale = Vector3.one * 1.25f;
        AdicionarLuz(caixa.transform, new Color(1f, 0.8f, 0.35f), 3.5f, 1.1f);
        BauMasmorra bau = caixa.AddComponent<BauMasmorra>();
        bau.Configurar(IdBauDesafio, recompensasBau, aberta, spriteCaixaAberta);
        if (!aberta) PremiosRompimento.BauDaArena(bau, AndarAtual);
    }

    private void AvisarChegada(int andar, int maisFundoAntes)
    {
        if (DesafioAtivo)
        {
            AvisoTela.Mostrar($"Andar {andar}: Arena", "Derrote o guardião da arena para liberar o selo de descida.", TemaUI.VermelhoAviso, 3.2f);
        }
        else if (PersistenciaMasmorra.EhCheckpoint(andar) && andar > maisFundoAntes)
        {
            AvisoTela.Mostrar("Checkpoint conquistado!", $"Agora o portal da pedreira pode te trazer direto ao andar {andar}.", TemaUI.Ouro);
        }
    }

    // ------------------------------------------------------------------
    // Troca de andar e registro de alterações
    // ------------------------------------------------------------------

    public void PerguntarDescer()
    {
        if (AndarAtual >= ParametrosAndar.AndarMaximo)
        {
            DialogoMasmorra.Mostrar("Fim da 1ª mina",
                $"O andar {ParametrosAndar.AndarMaximo} é o fundo desta montanha.\nO que vem depois do Houtian ainda está selado.", "Ok", null, null);
            return;
        }

        if (DesafioAtivo)
        {
            DialogoMasmorra.Mostrar("O selo está lacrado",
                "Este andar é uma arena.\nDerrote o guardião para descer.",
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

    // Menu de atalhos: pula direto para o próximo andar de guardião (10, 20...).
    public void IrProximoDesafio()
    {
        if (TrocandoDeCena) return;
        int intervalo = PersistenciaMasmorra.IntervaloDesafio;
        PersistenciaMasmorra.Dados.andarAtual = Mathf.Min(ParametrosAndar.AndarMaximo, (AndarAtual / intervalo + 1) * intervalo);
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
        // Rocha em volta do mapa até além do que a câmera alcança: perto da
        // borda não pode aparecer o fundo vazio.
        int margem = margemRocha;
        Camera cam = Camera.main;
        if (cam != null && cam.orthographic)
        {
            margem = Mathf.Max(margem, Mathf.CeilToInt(cam.orthographicSize * Mathf.Max(cam.aspect, 16f / 9f)) + 4);
        }
        margem = Mathf.Max(margem, 24);

        // Paredes em 3/4 (topo, face e chão com sombra), desenhadas pelo ArteCaverna.
        ArteCaverna.Pintar(tilemapFundo, tilemapParedes, tilemapChao, mapa.EhChao,
            -margem, -margem, mapa.Largura + margem, mapa.Altura + margem, Vector3Int.zero, bioma);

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
                Tingir(go);
                AdicionarLuz(go.transform, BiomaMasmorra.CorLuz(bioma), 4f, 0.9f);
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
        // Com a tabela de faixas (1-20, 21-40...), cada faixa tem minérios próprios.
        TabelaMinerios tabela = TabelaMinerios.Carregar();
        if (tabela != null && tabela.FaixaDoAndar(andar) != null)
        {
            CriarMineriosDaFaixa(tabela, andar);
            return;
        }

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

    private void CriarMineriosDaFaixa(TabelaMinerios tabela, int andar)
    {
        for (int id = 0; id < mapa.Minerios.Count; id++)
        {
            TabelaMinerios.Minerio tipo = tabela.Sortear(andar);
            if (tipo == null || tipo.sprites == null || tipo.sprites.Length == 0 || prefabMinerio == null) continue;
            Sprite sprite = tipo.sprites[Random.Range(0, tipo.sprites.Length)];
            if (dadosAndar.mineriosRemovidos.Contains(id)) continue;

            GameObject minerio = Instantiate(prefabMinerio, PosicaoNoChao(mapa.Minerios[id]), Quaternion.identity, raizObjetos);
            minerio.name = tipo.nome;
            PrepararMinerio(minerio, sprite);
            minerio.AddComponent<MinerioMasmorra>().Id = id;

            Stone pedra = minerio.GetComponent<Stone>();
            if (pedra != null && tipo.drop != null) pedra.DefinirDrop(tipo.drop);
            // Mais fundo, minério mais duro: 3 golpes na faixa 1-20, +1 por faixa de 20.
            if (pedra != null) pedra.DefinirResistencia(3 + (andar - 1) / 20);
            if (tipo.brilha) AdicionarLuz(minerio.transform, tipo.luz, 2.5f, 0.6f);
        }
    }

    // Sem a TabelaMinerios (antes de rodar o menu): sorteio antigo por profundidade.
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
        if (nome.Contains("Carvao")) return Resources.Load<GameObject>("Drops/Carvao");
        if (nome.Contains("Veio_Azul")) return Resources.Load<GameObject>("Drops/Cobre_Azul");
        return null;   // sem drop próprio: pedra comum
    }

    // Cada faixa de 10 andares tem bichos próprios (não repetem):
    //   andares 1-10:  javali sozinho (60%) ou bando de 3 morcegos (4 a partir do 5);
    //   andares 11+:   slime de sangue sozinho (50%) ou matilha de 2 lobos da
    //                  névoa (3 a partir do 15).
    // O sorteio usa a seed do andar. Os do bando têm ids próprios
    // (3000 + ponto*4 + n) para os derrotados ficarem salvos um a um.
    private void CriarInimigos()
    {
        int andar = AndarAtual;
        int intervalo = PersistenciaMasmorra.IntervaloDesafio;
        // Faixa de 10 andares: 1-10 javali/morcego, 11-20 slime/lobo, 21-30
        // golem/lesma, 31-40 louva-a-deus/vespa, 41-50 salamandra/rato de brasa,
        // 51-60 caranguejo de obsidiana/espírito de chama, 61-70 sapo venenoso/
        // aranha do pântano, 71-80 afogado/fogo-fátuo, 81-90 raposa ilusória/
        // pardal do trovão, 91+ grou celeste/jiangshi. No máximo 4 por bando
        // (os ids do bando usam 4 vagas).
        int faixa = Mathf.Clamp((andar - 1) / intervalo, 0, 9);
        string[] sozinhos = { "Javali", "Slime", "Golem", "LouvaDeus", "Salamandra", "Caranguejo", "Sapo", "Afogado", "Raposa", "Grou" };
        string[] bandos = { "Morcego", "Lobo", "Lesma", "Vespa", "RatoBrasa", "EspiritoChama", "Aranha", "FogoFatuo", "Pardal", "Jiangshi" };
        string nomeSozinho = sozinhos[faixa];
        string nomeBando = bandos[faixa];
        GameObject sozinho = PrefabInimigo(nomeSozinho);
        GameObject doBando = PrefabInimigo(nomeBando);
        double chanceBando = faixa == 0 ? 0.4 : 0.5;
        int tamanho = faixa >= 3 ? (andar % intervalo >= 5 || andar % intervalo == 0 ? 4 : 3) : faixa == 2 ? (andar >= 25 ? 4 : 3) : faixa == 1 ? (andar >= 15 ? 3 : 2) : (andar >= 5 ? 4 : 3);
        if (sozinho == null)
        {
            return;
        }

        var rnd = new System.Random(dadosAndar.seed + 4242);
        for (int id = 0; id < mapa.Inimigos.Count; id++)
        {
            Vector2Int c = mapa.Inimigos[id];
            Vector3 centro = new Vector3(c.x + 0.5f, c.y + 0.5f, 0f);
            bool bando = doBando != null && doBando != sozinho && rnd.NextDouble() < chanceBando;

            if (!bando)
            {
                if (dadosAndar.inimigosDerrotados.Contains(id)) continue;
                GameObject inimigo = CriarInimigo(sozinho, centro, andar);
                inimigo.name = nomeSozinho + " " + id;
                inimigosVivos.Add((id, inimigo.GetComponent<EnemyHealth>()));
                continue;
            }

            for (int n = 0; n < tamanho; n++)
            {
                int idBando = IdMorcegos + id * 4 + n;
                if (dadosAndar.inimigosDerrotados.Contains(idBando)) continue;
                float angulo = n * Mathf.PI * 2f / tamanho;
                Vector3 pos = centro + new Vector3(Mathf.Cos(angulo), Mathf.Sin(angulo), 0f) * 1.2f;
                GameObject inimigo = CriarInimigo(doBando, pos, andar);
                inimigo.name = $"{nomeBando} {id}-{n}";
                inimigosVivos.Add((idBando, inimigo.GetComponent<EnemyHealth>()));
            }
        }
    }

    private void CriarCaixas()
    {
        for (int id = 0; id < mapa.Baus.Count; id++)
        {
            bool aberta = dadosAndar.bausAbertos.Contains(id);
            GameObject caixa = CriarObjeto("Caixa de Suprimentos " + id, spriteCaixaFechada, mapa.Baus[id], 5, true);
            Tingir(caixa);
            AdicionarLuz(caixa.transform, Color.Lerp(new Color(1f, 0.85f, 0.4f), BiomaMasmorra.CorLuz(bioma), 0.5f), 2.5f, 0.7f);
            BauMasmorra bau = caixa.AddComponent<BauMasmorra>();
            bau.Configurar(id, recompensasBau, aberta, spriteCaixaAberta);
            if (!aberta) PremiosRompimento.CaixaDeSuprimento(bau, AndarAtual);
        }

        // Último estágio antes do guardião: às vezes uma caixa guarda o
        // pergaminho da receita suprema (ela brilha em roxo).
        ItemPergaminho suprema = PremiosRompimento.SortearReceitaSuprema(AndarAtual);
        if (suprema != null)
        {
            int id = mapa.Baus.Count > 0 ? Random.Range(0, mapa.Baus.Count) : -1;
            BauMasmorra alvo = null;
            foreach (BauMasmorra b in raizObjetos.GetComponentsInChildren<BauMasmorra>()) if (b.Id == id) alvo = b;
            if (alvo != null)
            {
                alvo.Garantidos.Add((suprema, 1));
                AdicionarLuz(alvo.transform, new Color(0.75f, 0.45f, 1f), 4f, 1.4f);
                AvisoTela.Mostrar("Um brilho estranho...", "Uma das caixas deste andar guarda algo raro.", new Color(0.75f, 0.45f, 1f), 3f);
            }
            else
            {
                ItemNoChao(suprema, new Vector3(mapa.Saida.x + 0.5f, mapa.Saida.y - 1.5f, 0f), new Color(0.75f, 0.45f, 1f), raizObjetos, materialSprites);
            }
        }
    }

    // Luz natural da caverna: só cogumelos brilhantes. Os cristais de enfeite
    // pareciam minério para quebrar (e não quebravam), então ficam de fora.
    private void CriarLuzes()
    {
        Sprite[] cogumelos = System.Array.FindAll(luzesNaturais ?? new Sprite[0], s => s != null && !s.name.Contains("Cristal"));
        if (cogumelos.Length == 0) cogumelos = luzesNaturais;
        foreach (Vector2Int c in mapa.Luzes)
        {
            Sprite sprite = Sortear(cogumelos);
            if (sprite == null)
            {
                continue;
            }

            GameObject luz = CriarObjeto(sprite.name, sprite, c, 5, true);
            AdicionarLuz(luz.transform, Color.Lerp(CorDoSprite(sprite.name), BiomaMasmorra.CorLuz(bioma), 0.4f), 4.5f, 1f);
        }
    }

    // Cada ponto de decoração vira um "canto" coerente: rocha encostada na
    // parede, uma pequena ruína (2-3 peças juntas) ou um tufo de cogumelos.
    private void CriarDecoracao()
    {
        if (bioma > 0)
        {
            CriarDecoracaoDoBioma();
            return;
        }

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

    // Biomas 21–100: os mesmos pontos de decoração do gerador, com os enfeites
    // do bioma (BiomaMasmorra) no lugar das rochas e ruínas marrons da caverna.
    // Mais alguns enfeites rasos (poças, fendas, constelações, névoa) espalhados
    // pelo chão, que não bloqueiam a passagem.
    private void CriarDecoracaoDoBioma()
    {
        foreach (Vector2Int c in mapa.Decoracoes)
        {
            if (ocupado.Contains(c)) continue;
            float s = Random.value;
            switch (bioma)
            {
                case 1: ColocarEnfeite(BiomaMasmorra.Tipo.Cristais, c); break;
                case 2:
                    if (s < 0.5f) ColocarEnfeite(BiomaMasmorra.Tipo.Cristais, c);
                    else if (s < 0.75f) ColocarEnfeite(BiomaMasmorra.Tipo.PocaLava, c);
                    else ColocarEnfeite(BiomaMasmorra.Tipo.FendaLava, c);
                    break;
                case 3:
                    ColocarEnfeite(s < 0.5f ? BiomaMasmorra.Tipo.PocaToxica : BiomaMasmorra.Tipo.Cogumelos, c);
                    break;
                case 4:
                    if (s < 0.55f) CriarCristalDoCeu(c);
                    else ColocarEnfeite(BiomaMasmorra.Tipo.Constelacao, c);
                    break;
            }
        }

        // Enfeites rasos extras pelo chão.
        int extras = mapa.Decoracoes.Count;
        for (int i = 0, tentativas = 0; i < extras && tentativas < extras * 20; tentativas++)
        {
            var c = new Vector2Int(Random.Range(0, mapa.Largura), Random.Range(0, mapa.Altura));
            if (!mapa.EhChao(c) || ocupado.Contains(c)) continue;
            BiomaMasmorra.Tipo tipo = bioma switch
            {
                1 => BiomaMasmorra.Tipo.Cristais,
                2 => BiomaMasmorra.Tipo.FendaLava,
                3 => BiomaMasmorra.Tipo.PocaToxica,
                _ => BiomaMasmorra.Tipo.Constelacao,
            };
            if (bioma == 1 && (mapa.Caminho.Contains(c) || ParedesProximas(c) < 2)) continue;   // cristais encostados nas paredes
            if (ColocarEnfeite(tipo, c) != null) i++;
        }

        // Névoa do pântano: manchas grandes e transparentes, por cima de tudo.
        if (bioma == 3)
        {
            int manchas = Mathf.Max(6, mapa.Largura * mapa.Altura / 220);
            for (int i = 0; i < manchas; i++)
            {
                var c = new Vector2Int(Random.Range(0, mapa.Largura), Random.Range(0, mapa.Altura));
                if (mapa.EhChao(c)) ColocarEnfeite(BiomaMasmorra.Tipo.Nevoa, c, false);
            }
        }
    }

    // Coloca um enfeite do bioma na célula. Os sólidos seguem as regras das
    // rochas (fora do caminho principal, sem encostar em outro objeto); os
    // rasos só precisam de chão livre.
    private GameObject ColocarEnfeite(BiomaMasmorra.Tipo tipo, Vector2Int c, bool reservar = true)
    {
        BiomaMasmorra.Enfeite e = BiomaMasmorra.Achar(bioma, tipo, Random.Range(0, 100));
        if (e == null || e.sprite == null) return null;
        if (e.solido)
        {
            if (!ConstrutorAndar.Cabe(mapa, c) || mapa.Caminho.Contains(c) || OcupadoAoRedor(c)) return null;
        }
        else if (reservar && (!mapa.EhChao(c) || ocupado.Contains(c)))
        {
            return null;
        }

        GameObject go = CriarObjeto(e.sprite.name, e.sprite, c, e.ordem, e.solido);
        if (!e.solido && e.sprite.pivot.y >= e.sprite.rect.height * 0.4f)
        {
            go.transform.position = new Vector3(c.x + 0.5f, c.y + 0.5f, 0f);   // peça rasa: centro da célula
        }
        if (e.temLuz) AdicionarLuz(go.transform, e.luz, e.raioLuz, e.intensidadeLuz);
        if (tipo == BiomaMasmorra.Tipo.Nevoa)
        {
            go.AddComponent<EnfeiteBioma>().modo = EnfeiteBioma.Modo.Derivar;
            go.AddComponent<NevoaToxica>();   // respirar a névoa soma toxina (metade a partir do reino 4)
        }
        else if (tipo == BiomaMasmorra.Tipo.PocaLava || tipo == BiomaMasmorra.Tipo.FendaLava)
        {
            PerigoBioma perigo = go.AddComponent<PerigoBioma>();   // a lava da Obsidiana queima
            perigo.tipo = PerigoBioma.Tipo.Lava;
            perigo.dano = Mathf.RoundToInt(4f + AndarAtual * 0.1f);
        }
        else if (tipo == BiomaMasmorra.Tipo.PocaToxica)
        {
            PerigoBioma perigo = go.AddComponent<PerigoBioma>();   // a poça do Pântano envenena
            perigo.tipo = PerigoBioma.Tipo.PocaToxica;
            perigo.dano = Mathf.RoundToInt(3f + AndarAtual * 0.06f);
        }
        if (reservar)
        {
            if (e.solido) Reservar(c, 1);
            else ocupado.Add(c);
        }
        return go;
    }

    // Cristal do céu: a sombra fica no chão e o cristal flutua por cima dela.
    private void CriarCristalDoCeu(Vector2Int c)
    {
        GameObject cristal = ColocarEnfeite(BiomaMasmorra.Tipo.CristalFlutuante, c);
        if (cristal == null) return;
        BiomaMasmorra.Enfeite sombra = BiomaMasmorra.Achar(bioma, BiomaMasmorra.Tipo.SombraCristal);
        if (sombra != null)
        {
            GameObject s = CriarObjeto(sombra.sprite.name, sombra.sprite, c, 3, false);
            s.transform.position = new Vector3(c.x + 0.5f, c.y + 0.15f, 0f);
        }
        cristal.AddComponent<EnfeiteBioma>().modo = EnfeiteBioma.Modo.Flutuar;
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

    // ------------------------------------------------------------------
    // Sala de obsidiana (reino 3): andares 41-60 sempre, 61-100 com 25%.
    // Esculpida no mapa depois do gerador (o ConstrutorAndar não muda), atrás
    // de uma parede com rocha maciça: corredor de 2 células lacrado pela
    // ObsidianaSelada e uma salinha 3x3 com o baú selado.
    // ------------------------------------------------------------------

    private const int IdBauSelado = 2000;
    private const float ChanceObsidianaFundo = 0.25f;
    public static bool NascerNaObsidiana;   // atalho F10
    private Vector2Int? entradaObsidiana;
    private Vector2Int centroSalaObsidiana;

    private void EsculpirSalaObsidiana(int andar)
    {
        entradaObsidiana = null;
        if (andar < 41 || PersistenciaMasmorra.EhDesafio(andar)) return;
        if (andar > 60 && Random.value >= ChanceObsidianaFundo && !NascerNaObsidiana) return;

        var candidatos = new List<Vector2Int>();
        for (int x = 4; x < mapa.Largura - 4; x++)
        {
            for (int y = 2; y < mapa.Altura - 10; y++)
            {
                var c = new Vector2Int(x, y);
                if (!mapa.EhChao(c) || !mapa.EhChao(x - 1, y) || !mapa.EhChao(x + 1, y)) continue;
                if (Vector2Int.Distance(c, mapa.Entrada) < 6f || Vector2Int.Distance(c, mapa.Saida) < 6f) continue;
                if (RochaMacica(x - 2, y + 1, x + 2, y + 7)) candidatos.Add(c);
            }
        }
        Debug.Log($"[Masmorra] Sala de obsidiana no andar {andar}: {candidatos.Count} lugares possíveis.");
        if (candidatos.Count == 0) return;

        Vector2Int frente = candidatos[Random.Range(0, candidatos.Count)];
        mapa.Escavar(frente.x, frente.y + 1);
        mapa.Escavar(frente.x, frente.y + 2);
        for (int dx = -1; dx <= 1; dx++)
            for (int dy = 3; dy <= 5; dy++)
                mapa.Escavar(frente.x + dx, frente.y + dy);

        entradaObsidiana = new Vector2Int(frente.x, frente.y + 1);
        centroSalaObsidiana = new Vector2Int(frente.x, frente.y + 4);
    }

    private bool RochaMacica(int x0, int y0, int x1, int y1)
    {
        for (int x = x0; x <= x1; x++)
            for (int y = y0; y <= y1; y++)
                if (!mapa.Dentro(x, y) || mapa.EhChao(x, y)) return false;
        return true;
    }

    private void CriarSalaObsidiana(int andar)
    {
        if (!entradaObsidiana.HasValue) return;
        Vector2Int entrada = entradaObsidiana.Value;
        Reservar(entrada, 1);
        Reservar(centroSalaObsidiana, 1);

        // Bloco que lacra o corredor (a picareta só acerta a camada "Stone").
        var bloco = new GameObject("Obsidiana Selada");
        bloco.transform.SetParent(raizObjetos, false);
        bloco.transform.position = PosicaoNoChao(entrada);
        SpriteRenderer sr = bloco.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 5;
        if (materialSprites != null) sr.sharedMaterial = materialSprites;
        BoxCollider2D caixa = bloco.AddComponent<BoxCollider2D>();
        caixa.size = new Vector2(1f, 1.1f);
        caixa.offset = new Vector2(0f, 0.55f);
        bloco.AddComponent<ObsidianaSelada>();
        int camadaPedra = LayerMask.NameToLayer("Stone");
        if (camadaPedra >= 0) bloco.layer = camadaPedra;
        AdicionarLuz(bloco.transform, new Color(0.7f, 0.45f, 1f), 2f, 0.6f);

        // Baú selado: 2 sorteios de suprimento (pergaminho em dobro) e 6 a 10 minérios da faixa.
        GameObject bauGo = CriarObjeto("Bau Selado", spriteCaixaFechada, centroSalaObsidiana, 5, true);
        AdicionarLuz(bauGo.transform, new Color(0.75f, 0.5f, 1f), 2.5f, 0.9f);
        BauMasmorra bau = bauGo.AddComponent<BauMasmorra>();
        bau.Configurar(IdBauSelado, recompensasBau, false, spriteCaixaAberta);
        PremiosRompimento.CaixaDeSuprimento(bau, andar);
        PremiosRompimento.CaixaDeSuprimento(bau, andar);

        TabelaMinerios tabela = TabelaMinerios.Carregar();
        if (tabela == null || tabela.FaixaDoAndar(andar) == null) return;
        var contagem = new Dictionary<ItemData, int>();
        int total = Random.Range(6, 11);
        for (int i = 0; i < total; i++)
        {
            TabelaMinerios.Minerio tipo = tabela.Sortear(andar);
            CollectibleItem coletavel = tipo != null && tipo.drop != null ? tipo.drop.GetComponent<CollectibleItem>() : null;
            if (coletavel == null || coletavel.Item == null) continue;
            contagem.TryGetValue(coletavel.Item, out int n);
            contagem[coletavel.Item] = n + 1;
        }
        foreach (KeyValuePair<ItemData, int> par in contagem) bau.Garantidos.Add((par.Key, par.Value));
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
        // Atalho F10 "Sala de obsidiana": nasce em frente ao bloco.
        if (NascerNaObsidiana && entradaObsidiana.HasValue) nascimento = entradaObsidiana.Value + Vector2Int.down;
        NascerNaObsidiana = false;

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
            // Minério é um bloco de rocha (2x2): a colisão cobre quase o corpo
            // todo. Só a base deixava a jogadora "entrar" na parte de cima e a
            // picareta, batendo de cima, não achava a pedra.
            Bounds b = sr.sprite.bounds;
            float largura = b.size.x * 0.85f;
            float altura = b.size.y * 0.75f;
            caixa.size = new Vector2(largura, altura);
            caixa.offset = new Vector2(b.center.x, b.min.y + altura / 2f);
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

    // Baús e lanternas ganham a tinta do bioma (BiomaMasmorra.TintaObjetos).
    private void Tingir(GameObject go)
    {
        var sr = go.GetComponent<SpriteRenderer>();
        if (sr != null) sr.color = BiomaMasmorra.TintaObjetos(bioma);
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
