using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

// Morador da vila com rotina diária numa Máquina de Estados Finitos:
//
//   Dormindo ──(hora de sair)──> Andando ──(chegou)──> Trabalhando / Passeando
//      ^                            |                         |
//      └──────(chegou em casa)──────┘<──(mudou a hora)────────┘
//   qualquer estado ──(jogador aperta E)──> Conversando ──(fim)──> estado anterior
//
// A rotina (BancoNpcs) diz o que fazer em cada hora do relógio do jogo: ficar
// em casa, trabalhar no seu ponto ou passear pelas ruas. Para ir de um lugar a
// outro, segue as ruas (CaminhosVila). Em casa (à noite) fica escondido.
[RequireComponent(typeof(Rigidbody2D))]
public class NpcVila : MonoBehaviour
{
    public enum Estado { Dormindo, Andando, Trabalhando, Passeando, Conversando }

    private const float Velocidade = 1.7f;
    private const float AlcanceConversa = 1.7f;
    private const float AlcanceBalcao = 3.8f;   // o lojista atende por cima do balcão

    public DadosNpc Dados { get; private set; }
    public Estado EstadoAtual => estado;

    private static NpcVila maisPerto;
    private static float distanciaMaisPerto;

    // O E da fazenda (plantar/colher) não deve disparar ao lado de um morador.
    public static bool InteracaoDisponivel => maisPerto != null;

    private CaminhosVila caminhos;
    private Vector2 casa;
    private Rigidbody2D rb;
    private SpriteRenderer desenho;
    private Collider2D colisor;
    private Sprite[][] quadros;
    private TextMeshPro aviso;
    private Transform jogador;

    private Estado estado;
    private Estado estadoAntesDeConversar;
    private Atividade atividade = (Atividade)(-1);
    private List<Vector2> rota;
    private int indiceRota;
    private Vector2 olhar = Vector2.down;
    private Vector2 velocidade;
    private float tempoAnimacao;
    private float esperaPasseio;

    public void Iniciar(DadosNpc dados, CaminhosVila ruas, Vector2 portaDeCasa, Material material)
    {
        Dados = dados;
        caminhos = ruas;
        casa = portaDeCasa;
        quadros = ArteNpc.Quadros(dados);
        name = "NPC " + dados.Nome;

        rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        var circulo = gameObject.AddComponent<CircleCollider2D>();
        circulo.radius = 0.3f;
        circulo.offset = new Vector2(0f, 0.25f);
        colisor = circulo;

        desenho = gameObject.AddComponent<SpriteRenderer>();
        desenho.sortingOrder = 5;
        if (material != null) desenho.sharedMaterial = material;
        desenho.sprite = quadros[0][0];

        aviso = CriarAviso();

        // Ao carregar a cena, já aparece onde a rotina manda (sem atravessar a vila).
        atividade = AtividadeAgora();
        switch (atividade)
        {
            case Atividade.Casa: Posicionar(casa); Esconder(true); estado = Estado.Dormindo; break;
            case Atividade.Trabalhar: Posicionar(dados.PontoTrabalho); estado = Estado.Trabalhando; olhar = dados.OlharTrabalho; break;
            default: Posicionar(caminhos.Valido ? caminhos.PontoAleatorio() : dados.PontoTrabalho); estado = Estado.Passeando; esperaPasseio = Random.Range(1f, 4f); break;
        }
    }

    private void Posicionar(Vector2 p)
    {
        transform.position = p;
        rb.position = p;
    }

    private void Update()
    {
        if (Dados == null) return;
        if (jogador == null)
        {
            GameObject go = GameObject.FindGameObjectWithTag("Player");
            if (go != null) jogador = go.transform;
        }

        if (estado != Estado.Conversando)
        {
            Atividade agora = AtividadeAgora();
            if (agora != atividade)
            {
                atividade = agora;
                IrParaAtividade();
            }
            Pensar();
        }

        Animar();
        VerificarConversa();
    }

    private void FixedUpdate()
    {
        if (velocidade.sqrMagnitude > 0f) rb.MovePosition(rb.position + velocidade * Time.fixedDeltaTime);
    }

    private void OnDestroy()
    {
        if (maisPerto == this) maisPerto = null;
    }

    // ------------------------------------------------------------------
    // Máquina de estados
    // ------------------------------------------------------------------

    private Atividade AtividadeAgora()
    {
        int hora = TimeManager.Instance != null ? TimeManager.Instance.hour : 12;
        Atividade escolhida = Atividade.Casa;
        foreach (Rotina r in Dados.Rotina)
        {
            if (hora >= r.Hora) escolhida = r.Atividade;
        }
        return escolhida;
    }

    private void IrParaAtividade()
    {
        if (estado == Estado.Dormindo)
        {
            // Saindo de casa: aparece na porta.
            Posicionar(casa);
            Esconder(false);
        }
        else if (Dados.PontoEntrada.HasValue && estado == Estado.Trabalhando)
        {
            // Fim do expediente: sai pela porta do interior onde trabalha.
            Posicionar(Dados.PontoEntrada.Value);
        }

        Vector2 destino = atividade == Atividade.Casa ? casa
            : atividade == Atividade.Trabalhar ? Dados.PontoEntrada ?? Dados.PontoTrabalho
            : (caminhos.Valido ? caminhos.PontoAleatorio() : Dados.PontoTrabalho);
        Caminhar(destino);
    }

    private void Caminhar(Vector2 destino)
    {
        rota = caminhos.Caminho(transform.position, destino);
        indiceRota = 0;
        estado = Estado.Andando;
    }

    private void Pensar()
    {
        velocidade = Vector2.zero;
        switch (estado)
        {
            case Estado.Andando:
                if (rota == null || indiceRota >= rota.Count)
                {
                    Chegou();
                    break;
                }
                Vector2 alvo = rota[indiceRota];
                Vector2 delta = alvo - rb.position;
                if (delta.magnitude < 0.08f)
                {
                    indiceRota++;
                    break;
                }
                velocidade = delta.normalized * Velocidade;
                olhar = delta.normalized;
                break;

            case Estado.Trabalhando:
                olhar = Dados.OlharTrabalho;
                break;

            case Estado.Passeando:
                esperaPasseio -= Time.deltaTime;
                if (esperaPasseio <= 0f) Caminhar(caminhos.PontoAleatorio());
                break;
        }
    }

    private void Chegou()
    {
        switch (atividade)
        {
            case Atividade.Casa:
                estado = Estado.Dormindo;
                Esconder(true);
                break;
            case Atividade.Trabalhar:
                if (Dados.PontoEntrada.HasValue) Posicionar(Dados.PontoTrabalho);   // entrou pela porta
                estado = Estado.Trabalhando;
                break;
            default:
                estado = Estado.Passeando;
                esperaPasseio = Random.Range(2f, 6f);
                break;
        }
    }

    private void Esconder(bool escondido)
    {
        desenho.enabled = !escondido;
        colisor.enabled = !escondido;
        if (escondido && aviso != null) aviso.gameObject.SetActive(false);
    }

    // ------------------------------------------------------------------
    // Animação
    // ------------------------------------------------------------------

    private void Animar()
    {
        if (!desenho.enabled) return;
        int dir;
        if (Mathf.Abs(olhar.x) > Mathf.Abs(olhar.y)) { dir = 2; desenho.flipX = olhar.x < 0f; }
        else { dir = olhar.y > 0f ? 1 : 0; desenho.flipX = false; }

        bool andando = velocidade.sqrMagnitude > 0.01f;
        tempoAnimacao = andando ? tempoAnimacao + Time.deltaTime : 0f;
        int quadro = andando ? Mathf.FloorToInt(tempoAnimacao * 7f) % 4 : 0;
        desenho.sprite = quadros[dir][quadro];
    }

    // ------------------------------------------------------------------
    // Conversa
    // ------------------------------------------------------------------

    private void VerificarConversa()
    {
        bool visivel = desenho.enabled;
        float dist = jogador != null && visivel ? Vector2.Distance(jogador.position + new Vector3(0f, -0.9f, 0f), transform.position) : float.MaxValue;
        float alcance = estado == Estado.Trabalhando && Dados.PontoEntrada.HasValue ? AlcanceBalcao : AlcanceConversa;

        if (dist < alcance && (maisPerto == null || maisPerto == this || dist < distanciaMaisPerto))
        {
            maisPerto = this;
            distanciaMaisPerto = dist;
        }
        else if (maisPerto == this && dist >= alcance)
        {
            maisPerto = null;
        }

        bool podeFalar = maisPerto == this && !DialogoNpc.Aberto && !LojaUI.Aberta;
        if (aviso != null) aviso.gameObject.SetActive(podeFalar && estado != Estado.Conversando);

        if (podeFalar && Time.timeScale > 0f && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            Conversar();
        }
    }

    private void Conversar()
    {
        estadoAntesDeConversar = estado;
        estado = Estado.Conversando;
        velocidade = Vector2.zero;
        if (jogador != null) olhar = ((Vector2)jogador.position - (Vector2)transform.position).normalized;

        int diasAntes = MemoriaNpcs.DiasConversados(Dados.Id);
        bool primeiraHoje = MemoriaNpcs.RegistrarConversa(Dados.Id);

        List<string> falas = FalasDeHoje(diasAntes, primeiraHoje);
        bool abreLoja = Dados.Papel == PapelNpc.Lojista && estadoAntesDeConversar == Estado.Trabalhando;
        DialogoNpc.Abrir(Dados.Nome, Dados.Titulo, falas, () =>
        {
            estado = estadoAntesDeConversar;
            if (abreLoja) LojaUI.Abrir(Dados.Nome);
        });
    }

    private List<string> FalasDeHoje(int diasConversados, bool primeiraHoje)
    {
        var falas = new List<string>();
        if (Dados.Papel == PapelNpc.Mestre)
        {
            falas.AddRange(DicasMestre.Falas(diasConversados));
        }
        else if (diasConversados == 0 && primeiraHoje && Dados.Apresentacao != null)
        {
            falas.AddRange(Dados.Apresentacao);
        }
        else if (Dados.Papel == PapelNpc.Lojista && estadoAntesDeConversar != Estado.Trabalhando)
        {
            falas.Add("A loja abre às 7 e fecha às 19. Fica ao norte da praça, passe lá nesse horário!");
        }
        else
        {
            falas.Add(Dados.Falas[diasConversados % Dados.Falas.Length]);
        }

        // Segredos: com 3, 5 e 7 dias de conversa, um novo é contado (só na
        // primeira conversa do dia, baixinho).
        int liberados = diasConversados >= 7 ? 3 : diasConversados >= 5 ? 2 : diasConversados >= 3 ? 1 : 0;
        if (primeiraHoje && liberados > 0 && Dados.Segredos != null && Dados.Segredos.Length >= liberados)
        {
            falas.Add("(baixinho) " + Dados.Segredos[liberados - 1]);
        }
        return falas;
    }

    private TextMeshPro CriarAviso()
    {
        var go = new GameObject("Aviso E");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, 2.55f, 0f);
        var t = go.AddComponent<TextMeshPro>();
        t.font = TemaUI.Fonte;
        t.text = "E";
        t.fontSize = 4f;
        t.fontStyle = FontStyles.Bold;
        t.alignment = TextAlignmentOptions.Center;
        t.color = TemaUI.Ouro;
        t.outlineWidth = 0.3f;
        t.outlineColor = new Color32(24, 10, 8, 255);
        t.rectTransform.sizeDelta = new Vector2(2f, 1f);
        t.sortingOrder = 40;
        go.SetActive(false);
        return t;
    }
}
