using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// Técnicas das escolas nas teclas Z X C V B (Escolas.cs tem os dados) e o
// ataque básico com a arma da escola na mão (clique):
//  - Corpo: soco, soco, chute (combo de 3), no lado para onde ela olha;
//  - Cinco Elementos: tirinho de Qi do cajado na direção do mouse;
//  - Espada: a espada de sempre (PlayerCombat).
// As técnicas valem com qualquer item na mão, mas só as aprendidas com o
// mestre. Cada uma tem a sua recarga (a HudTecnicas mostra). Corpo gasta
// estamina; Espada e Elementos gastam Qi. O dano parte do dano da espada
// (PlayerCombat.DanoAtual, que já tem o cultivo e o bônus da escola).
// Adicionada sozinha à jogadora pelo Cultivo.PrepararCena.
[RequireComponent(typeof(Player))]
public class TecnicasJogador : MonoBehaviour
{
    private static readonly Color CorChama = new Color(1f, 0.55f, 0.15f);
    private static readonly Color CorAgua = new Color(0.45f, 0.75f, 1f);
    private static readonly Color CorMadeira = new Color(0.45f, 0.85f, 0.4f);
    private static readonly Color CorTerra = new Color(0.8f, 0.6f, 0.35f);

    private Player jogadora;
    private PlayerHealth vida;
    private PlayerCombat combate;
    private PoseJogador pose;
    private Animator animador;
    private Rigidbody2D rb;
    private InventoryManager inventario;
    private EspadaVoadora espadaVoadora;

    private readonly float[] prontaEm = new float[Escolas.Quantidade];
    private int passoCombo;
    private float comboAte, proximoBasico;
    private int ordemElementos;      // quantas técnicas dos elementos vieram na ordem (Z, X, C, V)
    private float ordemDesde;
    private float ferroAte;
    private Color corAntesDoFerro = Color.white;

    public static TecnicasJogador Instancia { get; private set; }

    // Para a HudTecnicas: segundos que faltam e fração da recarga (1 = acabou de usar).
    public float Restante(int i) => Mathf.Max(0f, prontaEm[i] - Time.time);
    public float FracaoRecarga(int i)
    {
        TecnicaInfo t = Escolas.Tecnica(i);
        return t == null || t.Recarga <= 0f ? 0f : Mathf.Clamp01(Restante(i) / t.Recarga);
    }
    public bool OrdemCompleta => ordemElementos >= 4 && Time.time - ordemDesde <= 10f;
    public int OrdemElementos => Time.time - ordemDesde <= 10f ? ordemElementos : 0;

    private void Awake()
    {
        jogadora = GetComponent<Player>();
        vida = GetComponent<PlayerHealth>();
        combate = GetComponent<PlayerCombat>();
        animador = GetComponent<Animator>();
        rb = GetComponent<Rigidbody2D>();
        inventario = GetComponent<InventoryManager>();
        pose = GetComponent<PoseJogador>();
        if (pose == null) pose = gameObject.AddComponent<PoseJogador>();
        if (vida != null) vida.OnGolpeRecebido += DevolverGolpe;
    }

    private void OnEnable() => Instancia = this;

    private void OnDestroy()
    {
        if (vida != null) vida.OnGolpeRecebido -= DevolverGolpe;
        if (Instancia == this) Instancia = null;
    }

    // Para os testes (F10 / Editor/TesteEscolasAoVivo): zera as recargas.
    public void ZerarRecargas()
    {
        for (int i = 0; i < prontaEm.Length; i++) prontaEm[i] = 0f;
    }

    private void Update()
    {
        if (Time.timeScale == 0f || !Escolas.TemEscola) return;
        if (DialogoNpc.Aberto || JanelaEscola.Aberta) return;

        Keyboard k = Keyboard.current;
        if (k != null)
        {
            if (k.zKey.wasPressedThisFrame) Usar(0);
            else if (k.xKey.wasPressedThisFrame) Usar(1);
            else if (k.cKey.wasPressedThisFrame) Usar(2);
            else if (k.vKey.wasPressedThisFrame) Usar(3);
            else if (k.bKey.wasPressedThisFrame) Usar(4);
        }

        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame &&
            (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject()) &&
            inventario != null && inventario.SelectedItem is ItemFerramenta f)
        {
            if (f.tipo == TipoFerramenta.Punhos) Basico(true);
            else if (f.tipo == TipoFerramenta.Cajado) Basico(false);
        }

        // Fim do Corpo de Ferro: volta a cor normal.
        if (ferroAte > 0f && Time.time >= ferroAte)
        {
            ferroAte = 0f;
            if (jogadora.Corpo != null) jogadora.Corpo.color = corAntesDoFerro;
        }
    }

    // ------------------------------------------------------------------
    // Usar uma técnica
    // ------------------------------------------------------------------

    public void Usar(int i)
    {
        TecnicaInfo t = Escolas.Tecnica(i);
        if (t == null) return;
        if (!Escolas.Aprendeu(i))
        {
            Dica($"{t.Tecla}: técnica ainda não aprendida");
            return;
        }

        // Espada Voadora: Z de novo chama a espada de volta (sem gastar nem recarregar).
        bool espadaZ = Escolas.Atual == EscolaMarcial.Espada && i == 0;
        if (espadaZ && EspadaVoadora.Fora(gameObject))
        {
            EspadaVoadoraComp().Alternar();
            return;
        }

        if (Time.time < prontaEm[i])
        {
            Dica($"{t.Nome}: {Restante(i):0.0} s");
            return;
        }
        if (!jogadora.CanAct) return;

        if (espadaZ)
        {
            if (EspadaVoadoraComp().Alternar()) prontaEm[i] = Time.time + t.Recarga;   // o Qi vai saindo enquanto voa
            return;
        }

        if (!Pagar(t.Custo))
        {
            Dica(Escolas.GastaEstamina ? "Estamina insuficiente" : "Qi insuficiente");
            return;
        }
        prontaEm[i] = Time.time + t.Recarga;
        Cultivo.ZerarFadiga();

        switch (Escolas.Atual)
        {
            case EscolaMarcial.Corpo:
                if (i == 0) StartCoroutine(PunhoTrovejante());
                else if (i == 1) StartCoroutine(ChuteGiratorio());
                else if (i == 2) StartCoroutine(PalmaDaMontanha());
                else if (i == 3) StartCoroutine(CorpoDeFerro());
                else StartCoroutine(CemPunhos());
                break;
            case EscolaMarcial.Espada:
                if (i == 1) StartCoroutine(LuaCrescente());
                else if (i == 2) PassoRelampago();
                else if (i == 3) StartCoroutine(ChuvaDeEspadas());
                else if (i == 4) StartCoroutine(CorteDoCeu());
                break;
            case EscolaMarcial.Elementos:
                AnotarOrdem(i);
                if (i == 0) StartCoroutine(Espinhos());
                else if (i == 1) StartCoroutine(Laminas());
                else if (i == 2) StartCoroutine(Onda());
                else if (i == 3) StartCoroutine(Raizes());
                else StartCoroutine(Fenix());
                break;
        }
    }

    private bool Pagar(int custo)
    {
        if (vida == null) return true;
        return Escolas.GastaEstamina ? vida.UseToolStamina(custo) : vida.UseQi(custo);
    }

    private EspadaVoadora EspadaVoadoraComp()
    {
        if (espadaVoadora == null) espadaVoadora = GetComponent<EspadaVoadora>();
        if (espadaVoadora == null) espadaVoadora = gameObject.AddComponent<EspadaVoadora>();
        return espadaVoadora;
    }

    // Z, X, C, V na ordem deixam a Fênix (B) mais forte.
    private void AnotarOrdem(int i)
    {
        if (i == 4) return;
        if (i == 0) { ordemElementos = 1; ordemDesde = Time.time; }
        else if (ordemElementos == i && Time.time - ordemDesde <= 10f) { ordemElementos = i + 1; ordemDesde = Time.time; }
        else ordemElementos = 0;
        if (ordemElementos >= 2)
            NumeroDano.MostrarTexto(Centro + new Vector2(0f, 1.3f), $"Ciclo {ordemElementos}/4", CorDoElemento(i), 1f);
    }

    private static Color CorDoElemento(int i) => i switch
    {
        0 => CorTerra,
        1 => new Color(0.85f, 0.88f, 0.95f),
        2 => CorAgua,
        3 => CorMadeira,
        _ => CorChama,
    };

    // ------------------------------------------------------------------
    // Ajudantes
    // ------------------------------------------------------------------

    // Centro do corpo (o pivô dela fica no meio do corpo; os pés 1 unidade abaixo).
    private Vector2 Centro => (Vector2)transform.position + new Vector2(0f, -0.5f);

    private Vector2 Frente
    {
        get
        {
            jogadora.RefreshFacingFromCurrentInput();
            Vector2 d = jogadora.LastFacingVector;
            return d.sqrMagnitude > 0.01f ? d.normalized : Vector2.down;
        }
    }

    // Mira fixa para os testes automáticos (Editor/TesteEscolasAoVivo); null = mouse.
    public static Vector2? MiraTeste;

    private Vector2 PosicaoMouse
    {
        get
        {
            if (MiraTeste.HasValue) return MiraTeste.Value;
            Camera cam = Camera.main;
            if (cam == null || Mouse.current == null) return Centro + Frente;
            Vector3 tela = Mouse.current.position.ReadValue();
            tela.z = -cam.transform.position.z;
            return cam.ScreenToWorldPoint(tela);
        }
    }

    // Direção do corpo até o mouse (e ela vira para lá).
    private Vector2 MirarNoMouse()
    {
        Vector2 d = PosicaoMouse - Centro;
        d = d.sqrMagnitude > 0.01f ? d.normalized : Frente;
        jogadora.Olhar(d);
        return d;
    }

    // Ponto no mouse, no máximo a "alcance" do corpo.
    private Vector2 AlvoNoMouse(float alcance) => Centro + Vector2.ClampMagnitude(PosicaoMouse - Centro, alcance);

    private int Dano(float fracao) => Mathf.Max(1, Mathf.RoundToInt((combate != null ? combate.DanoAtual : 40) * fracao));

    private Color CorArma => Escolas.CorArma;

    private void Dica(string frase) => NumeroDano.DicaJogadora(frase, TemaUI.CremeApagado);

    // Quanto dá para andar na direção sem atravessar parede (usa os colisores dela).
    private float DistanciaLivre(Vector2 dir, float distancia)
    {
        if (rb == null) return distancia;
        ContactFilter2D filtro = ContactFilter2D.noFilter;
        filtro.useTriggers = false;
        var acertos = new List<RaycastHit2D>();
        rb.Cast(dir, filtro, acertos, distancia);
        float livre = distancia;
        foreach (RaycastHit2D h in acertos)
        {
            if (h.collider == null || h.collider.isTrigger) continue;
            if (h.collider.GetComponentInParent<EnemyHealth>() != null) continue;   // passa pelos bichos
            livre = Mathf.Min(livre, Mathf.Max(0f, h.distance - 0.05f));
        }
        return livre;
    }

    // Ocupa a jogadora (não anda) por alguns segundos.
    private IEnumerator Ocupada(float segundos)
    {
        if (!jogadora.TryBeginAction()) yield break;
        yield return new WaitForSeconds(segundos);
        jogadora.EndAction();
    }

    private void CortarMato(Vector2 centro, float raio)
    {
        foreach (Collider2D c in Physics2D.OverlapCircleAll(centro, raio))
        {
            MatoCortavel mato = c.GetComponentInParent<MatoCortavel>();
            if (mato != null) mato.Cortar();
        }
    }

    // Golpe em área: fere todos no círculo e devolve quem foi pego.
    private List<EnemyHealth> GolpeEmArea(Vector2 centro, float raio, float fracao)
    {
        List<EnemyHealth> pegos = EfeitosTecnica.Inimigos(centro, raio);
        int dano = Dano(fracao);
        foreach (EnemyHealth e in pegos) e.TakeDamage(dano);
        CortarMato(centro, raio);
        return pegos;
    }

    private static InimigoBase Bicho(EnemyHealth e) => e != null ? e.GetComponent<InimigoBase>() : null;

    private static Vector2 PosBicho(EnemyHealth e) => e.transform.position;

    // ------------------------------------------------------------------
    // Ataque básico (clique com a arma da escola)
    // ------------------------------------------------------------------

    private void Basico(bool punhos)
    {
        if (Time.time < proximoBasico || !jogadora.CanAct) return;
        if (punhos && Escolas.Atual != EscolaMarcial.Corpo) { Dica("Só a Escola do Corpo luta com as faixas"); proximoBasico = Time.time + 1f; return; }
        if (!punhos && Escolas.Atual != EscolaMarcial.Elementos) { Dica("Só a Escola dos Cinco Elementos usa o cajado"); proximoBasico = Time.time + 1f; return; }
        if (punhos) StartCoroutine(Soco());
        else StartCoroutine(TiroDoCajado());
    }

    // Soco, soco, chute: o 3º golpe é mais forte e empurra.
    private IEnumerator Soco()
    {
        passoCombo = Time.time < comboAte ? (passoCombo + 1) % 3 : 0;
        comboAte = Time.time + 0.9f;
        bool chute = passoCombo == 2;
        proximoBasico = Time.time + (chute ? 0.42f : 0.28f);

        Vector2 dir = Frente;
        if (!jogadora.TryBeginAction()) yield break;
        pose.Mostrar(chute ? PoseJogador.Chute : passoCombo == 0 ? PoseJogador.Soco1 : PoseJogador.Soco2, dir, chute ? 0.32f : 0.22f);
        yield return new WaitForSeconds(0.07f);

        Vector2 ponto = Centro + dir * 0.75f;
        List<EnemyHealth> pegos = GolpeEmArea(ponto, 0.7f, chute ? 1.3f : 1f);
        if (pegos.Count > 0)
        {
            EfeitosTecnica.Mostrar(ponto, ArteTecnicas.Estouro, CorArma, 0.18f, 0.5f, chute ? 1.2f : 0.9f);
            if (chute) foreach (EnemyHealth e in pegos) Bicho(e)?.Empurrar(dir * 8f);
        }
        yield return new WaitForSeconds(chute ? 0.22f : 0.13f);
        jogadora.EndAction();
    }

    private IEnumerator TiroDoCajado()
    {
        proximoBasico = Time.time + 0.35f;
        Vector2 dir = MirarNoMouse();
        if (!jogadora.TryBeginAction()) yield break;
        pose.Mostrar(PoseJogador.Cajado, dir, 0.22f);
        yield return new WaitForSeconds(0.06f);
        ProjetilTecnica.Disparar(Centro + dir * 0.7f + new Vector2(0f, 0.25f), dir, 12f, 7f, 0.35f, Dano(0.6f), false,
            ArteTecnicas.Bola, Color.Lerp(CorArma, CorAgua, 0.3f));
        yield return new WaitForSeconds(0.16f);
        jogadora.EndAction();
    }

    // ------------------------------------------------------------------
    // Escola do Corpo (estamina)
    // ------------------------------------------------------------------

    // Z — Punho Trovejante: prepara, avança 2 passos e soca; o soco estoura.
    private IEnumerator PunhoTrovejante()
    {
        Vector2 dir = Frente;
        if (!jogadora.TryBeginAction()) yield break;
        pose.Mostrar(PoseJogador.Palma, dir, 0.12f);
        yield return new WaitForSeconds(0.12f);

        float dist = DistanciaLivre(dir, 2f);
        if (dist > 0.1f) jogadora.Arrastar(dir * (dist / 0.15f), 0.15f);
        pose.Mostrar(PoseJogador.Soco1, dir, 0.4f);
        for (int k = 0; k < 3; k++)
        {
            EfeitosTecnica.Mostrar(Centro, ArteCultivo.Faisca, CorArma, 0.25f, 1f, 0.4f);
            yield return new WaitForSeconds(0.05f);
        }

        Vector2 ponto = Centro + dir * 0.85f;
        foreach (EnemyHealth e in GolpeEmArea(ponto, 0.95f, 1.8f)) Bicho(e)?.Empurrar(dir * 6f);
        EfeitosTecnica.Mostrar(ponto, ArteTecnicas.Estouro, CorArma, 0.3f, 0.8f, 2f);
        EfeitoMasmorra.Anel(ponto, CorArma, 1.1f, 0.3f);
        yield return new WaitForSeconds(0.2f);
        jogadora.EndAction();
    }

    // X — Chute Giratório: gira com a perna esticada; acerta todos em volta e empurra.
    private IEnumerator ChuteGiratorio()
    {
        if (!jogadora.TryBeginAction()) yield break;
        Vector2[] voltas = { Vector2.down, Vector2.right, Vector2.up, Vector2.left, Vector2.down };
        EfeitoMasmorra.Anel(Centro, CorArma, 1.8f, 0.4f);
        for (int k = 0; k < voltas.Length; k++)
        {
            pose.Mostrar(PoseJogador.Chute, voltas[k], 0.12f);
            if (k == 2)
            {
                Vector2 c = Centro;
                foreach (EnemyHealth e in GolpeEmArea(c, 1.8f, 1.5f))
                {
                    Vector2 fora = (PosBicho(e) - c).sqrMagnitude > 0.01f ? (PosBicho(e) - c).normalized : Frente;
                    Bicho(e)?.Empurrar(fora * 10f);
                    EfeitosTecnica.Mostrar(Vector2.Lerp(c, PosBicho(e), 0.6f), ArteTecnicas.Estouro, CorArma, 0.2f, 0.5f, 1f);
                }
            }
            yield return new WaitForSeconds(0.09f);
        }
        jogadora.Olhar(Vector2.down);
        jogadora.EndAction();
    }

    // C — Palma da Montanha: onda de choque em cone; quem for pego fica tonto 1 s.
    private IEnumerator PalmaDaMontanha()
    {
        Vector2 dir = Frente;
        if (!jogadora.TryBeginAction()) yield break;
        pose.Mostrar(PoseJogador.Palma, dir, 0.45f);
        Vector2 c = Centro;
        EfeitoMasmorra.Cone(c, dir, 3f, 60f, CorArma, 0.22f);
        for (int k = 1; k <= 3; k++)
            EfeitosTecnica.Mostrar(c + dir * 0.6f, ArteTecnicas.Onda, new Color(CorArma.r, CorArma.g, CorArma.b, 0.9f), 0.3f + 0.05f * k,
                0.7f, 1.2f + 0.2f * k, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg, EfeitosTecnica.OrdemEfeito, dir * (0.8f * k));
        yield return new WaitForSeconds(0.1f);

        int dano = Dano(2.2f);
        foreach (EnemyHealth e in EfeitosTecnica.Inimigos(c, 3.3f))
        {
            if (!EfeitoMasmorra.NoCone(PosBicho(e), c, dir, 3.3f, 66f)) continue;
            e.TakeDamage(dano);
            InimigoBase b = Bicho(e);
            if (b != null) { b.Atordoar(1f); b.Empurrar(dir * 4f); }
            EfeitosTecnica.Mostrar(PosBicho(e) + new Vector2(0f, 0.8f), ArteCultivo.Faisca, new Color(1f, 0.95f, 0.5f), 1f, 0.8f, 0.8f);
        }
        yield return new WaitForSeconds(0.3f);
        jogadora.EndAction();
    }

    // V — Corpo de Ferro: 4 s de metade do dano, sem ser interrompida, 30% volta.
    private IEnumerator CorpoDeFerro()
    {
        const float duracao = 4f;
        if (vida != null) vida.AtivarCorpoDeFerro(duracao);
        SpriteRenderer corpo = jogadora.Corpo;
        if (corpo != null)
        {
            if (ferroAte <= 0f) corAntesDoFerro = corpo.color;
            corpo.color = new Color(0.58f, 0.66f, 0.8f);   // pele de ferro azulada
        }
        ferroAte = Time.time + duracao;
        EfeitoMasmorra.Anel(Centro, new Color(0.8f, 0.85f, 0.95f), 1.2f, 0.4f);
        StartCoroutine(Ocupada(0.3f));
        pose.Mostrar(PoseJogador.Palma, Vector2.down, 0.3f);

        // Brilho de metal subindo enquanto dura.
        while (Time.time < ferroAte)
        {
            EfeitosTecnica.Mostrar(Centro + new Vector2(Random.Range(-0.4f, 0.4f), Random.Range(-0.6f, 0.4f)),
                ArteCultivo.Faisca, new Color(0.85f, 0.9f, 1f), 0.45f, 1.1f, 0.4f, 0f, EfeitosTecnica.OrdemEfeito, new Vector2(0f, 0.6f));
            yield return new WaitForSeconds(0.15f);
        }
    }

    // Golpe recebido durante o Corpo de Ferro: 30% volta para o bicho mais perto.
    private void DevolverGolpe(int dano)
    {
        EnemyHealth perto = null;
        float melhor = 2.5f;
        foreach (EnemyHealth e in EfeitosTecnica.Inimigos(Centro, 2.5f))
        {
            float d = Vector2.Distance(PosBicho(e), Centro);
            if (d <= melhor) { melhor = d; perto = e; }
        }
        if (perto == null) return;
        perto.TakeDamage(Mathf.Max(1, Mathf.RoundToInt(dano * 0.3f)));
        EfeitosTecnica.Mostrar(Vector2.Lerp(Centro, PosBicho(perto), 0.5f), ArteTecnicas.Estouro, new Color(0.85f, 0.9f, 1f), 0.2f, 0.5f, 1f);
    }

    // B — Cem Punhos do Dragão: 2,5 s de socos e um chute final que lança.
    private IEnumerator CemPunhos()
    {
        Vector2 dir = Frente;
        if (!jogadora.TryBeginAction()) yield break;
        bool alterna = false;
        for (float t = 0f; t < 2.5f; t += 0.15f)
        {
            if (!jogadora.IsBusy && (vida == null || !vida.CorpoDeFerro)) yield break;   // levou golpe: para
            alterna = !alterna;
            pose.Mostrar(alterna ? PoseJogador.Soco1 : PoseJogador.Soco2, dir, 0.2f);
            Vector2 ponto = Centro + dir * 0.8f;
            if (GolpeEmArea(ponto, 1f, 0.4f).Count > 0 || alterna)
                EfeitosTecnica.Mostrar(ponto + Random.insideUnitCircle * 0.35f, ArteTecnicas.Estouro, CorArma, 0.14f, 0.4f, 0.8f);
            yield return new WaitForSeconds(0.15f);
        }

        pose.Mostrar(PoseJogador.Chute, dir, 0.45f);
        Vector2 fim = Centro + dir * 0.9f;
        foreach (EnemyHealth e in GolpeEmArea(fim, 1.1f, 2.6f)) Bicho(e)?.Empurrar(dir * 16f);
        EfeitosTecnica.Mostrar(fim, ArteTecnicas.Estouro, CorArma, 0.35f, 1f, 2.6f);
        EfeitoMasmorra.Anel(fim, CorArma, 1.6f, 0.4f);
        yield return new WaitForSeconds(0.4f);
        jogadora.EndAction();
    }

    // ------------------------------------------------------------------
    // Escola da Espada (Qi) — o Z é a EspadaVoadora
    // ------------------------------------------------------------------

    // Golpe de espada animado (o clipe de ataque libera a jogadora sozinho).
    private bool GolpeDeEspada(Vector2 dir)
    {
        jogadora.Olhar(dir);
        if (!jogadora.TryBeginAction()) return false;
        if (animador != null) animador.SetTrigger("Attack");
        StartCoroutine(LiberarDepois(0.7f));   // garantia, se o clipe não chamar o fim
        return true;
    }

    private IEnumerator LiberarDepois(float segundos)
    {
        yield return new WaitForSeconds(segundos);
        if (jogadora.IsBusy && !jogadora.IsDead && (pose == null || !pose.Ativa)) jogadora.EndAction();
    }

    // X — Corte Lua Crescente: uma lua de Qi atravessa todos em 6 passos.
    private IEnumerator LuaCrescente()
    {
        Vector2 dir = MirarNoMouse();
        GolpeDeEspada(dir);
        yield return new WaitForSeconds(0.18f);
        ProjetilTecnica.Disparar(Centro + dir * 0.6f, dir, 11f, 6f, 0.75f, Dano(2f), true, ArteTecnicas.Lua, CorArma, 1.3f);
    }

    // C — Passo Relâmpago: some e aparece 4 passos à frente, cortando o caminho.
    private void PassoRelampago()
    {
        Vector2 dir = MirarNoMouse();
        float dist = DistanciaLivre(dir, 4f);
        Vector2 de = Centro, ate = de + dir * dist;
        if (vida != null) vida.Invulneravel(0.35f);

        // Rastro: uma "sombra" dela no lugar de onde saiu e a faixa de luz.
        SpriteRenderer corpo = jogadora.Corpo;
        if (corpo != null)
        {
            SpriteRenderer sombra = EfeitosTecnica.Mostrar(corpo.transform.position, corpo.sprite, new Color(CorArma.r, CorArma.g, CorArma.b, 0.6f), 0.35f);
            if (sombra != null) { sombra.flipX = corpo.flipX; sombra.sortingOrder = 4; }
        }
        Vector2 meio = (de + ate) * 0.5f;
        float angulo = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        if (dist > 0.2f) EfeitosTecnica.Lamina(de, dir, dist, 0.35f, new Color(CorArma.r, CorArma.g, CorArma.b, 0.85f), 0.3f);
        EfeitoMasmorra.Anel(de, CorArma, 0.8f, 0.25f);

        if (rb != null) rb.position += dir * dist;
        transform.position += (Vector3)(dir * dist);
        EfeitoMasmorra.Anel(ate, CorArma, 0.9f, 0.3f);

        int dano = Dano(2.5f);
        foreach (EnemyHealth e in EfeitosTecnica.Inimigos(meio, dist * 0.5f + 1f))
        {
            if (!EfeitoMasmorra.NaFaixa(PosBicho(e), de, ate, 1.4f)) continue;
            e.TakeDamage(dano);
            EfeitosTecnica.Mostrar(PosBicho(e) + new Vector2(0f, 0.4f), ArteTecnicas.Estouro, CorArma, 0.2f, 0.5f, 1.1f, angulo);
        }
    }

    // V — Chuva de Espadas: marca no mouse; depois de 0,6 s caem 12 espadas.
    private IEnumerator ChuvaDeEspadas()
    {
        Vector2 alvo = AlvoNoMouse(7f);
        jogadora.Olhar(alvo - Centro);
        const float raio = 2f;
        EfeitoMasmorra.Marca(alvo, CorArma, raio, 0.6f);
        yield return new WaitForSeconds(0.6f);

        Sprite espada = SpriteDaEspada();
        int dano = Dano(0.5f);
        for (int k = 0; k < 12; k++)
        {
            Vector2 p = alvo + new Vector2(Random.Range(-raio, raio), Random.Range(-raio, raio) * 0.6f);
            if ((p - alvo).magnitude > raio) p = alvo + (p - alvo).normalized * raio * 0.9f;
            StartCoroutine(EspadaCaindo(espada, p, dano));
            yield return new WaitForSeconds(0.06f);
        }
    }

    private IEnumerator EspadaCaindo(Sprite sprite, Vector2 chao, int dano)
    {
        var go = new GameObject("Espada Caindo");
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = Color.Lerp(Color.white, CorArma, 0.5f);
        sr.sortingOrder = EfeitosTecnica.OrdemEfeito;
        go.transform.rotation = Quaternion.Euler(0f, 0f, -135f);   // o desenho aponta para cima-direita: assim aponta para baixo
        Vector2 alto = chao + new Vector2(0f, 4f);
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.16f)
        {
            go.transform.position = Vector2.Lerp(alto, chao + new Vector2(0f, 0.4f), t);
            yield return null;
        }
        foreach (EnemyHealth e in EfeitosTecnica.Inimigos(chao, 0.8f)) e.TakeDamage(dano);
        CortarMato(chao, 0.8f);
        EfeitoMasmorra.Anel(chao, CorArma, 0.6f, 0.2f);
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.3f)
        {
            sr.color = new Color(sr.color.r, sr.color.g, sr.color.b, 1f - t);
            yield return null;
        }
        Destroy(go);
    }

    // B — Espada que Corta o Céu: carrega 1,2 s parada e corta 10 passos em linha.
    private IEnumerator CorteDoCeu()
    {
        Vector2 dir = MirarNoMouse();
        if (!jogadora.TryBeginAction()) yield break;
        Vector2 de = Centro, ate = de + dir * 10f;
        EfeitoMasmorra.Faixa(de, ate, 1.2f, CorArma, 1.2f);
        for (float t = 0f; t < 1.2f; t += 0.2f)
        {
            EfeitoMasmorra.Anel(Centro, CorArma, 1.4f - t, 0.25f);
            EfeitosTecnica.Mostrar(Centro + Random.insideUnitCircle * 0.6f, ArteCultivo.Faisca, CorArma, 0.3f, 0.6f, 0.2f);
            yield return new WaitForSeconds(0.2f);
            if (jogadora.IsDead) yield break;
        }

        // Golpe: a animação da espada e a lâmina comprida.
        jogadora.EndAction();
        GolpeDeEspada(dir);
        float angulo = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        EfeitosTecnica.Lamina(de, dir, 10f, 1.2f, CorArma, 0.5f);
        EfeitosTecnica.Lamina(de, dir, 10f, 0.4f, Color.white, 0.4f);

        int dano = Dano(15f);
        foreach (EnemyHealth e in EfeitosTecnica.Inimigos((de + ate) * 0.5f, 5.8f))
        {
            if (!EfeitoMasmorra.NaFaixa(PosBicho(e), de, ate, 1.5f)) continue;
            e.TakeDamage(dano);
            EfeitosTecnica.Mostrar(PosBicho(e) + new Vector2(0f, 0.5f), ArteTecnicas.Estouro, CorArma, 0.3f, 0.8f, 2f, angulo);
        }
        for (float d = 1f; d <= 10f; d += 1.5f) CortarMato(de + dir * d, 0.7f);
    }

    private static Sprite espadaIcone;
    private static Sprite SpriteDaEspada()
    {
        if (espadaIcone != null) return espadaIcone;
        foreach (ItemFerramenta f in Resources.LoadAll<ItemFerramenta>("Ferramentas"))
            if (f.tipo == TipoFerramenta.Espada && f.icon != null) return espadaIcone = f.icon;
        return ArteTecnicas.Lamina;
    }

    // ------------------------------------------------------------------
    // Escola dos Cinco Elementos (Qi)
    // ------------------------------------------------------------------

    // Z — Terra: espinhos brotam em linha até o mouse; quem for furado fica lento.
    private IEnumerator Espinhos()
    {
        Vector2 dir = MirarNoMouse();
        float dist = Mathf.Clamp(Vector2.Distance(PosicaoMouse, Centro), 2f, 6f);
        StartCoroutine(Ocupada(0.3f));
        pose.Mostrar(PoseJogador.Cajado, dir, 0.3f);

        var feridos = new HashSet<EnemyHealth>();
        int dano = Dano(1.6f);
        for (float d = 0.6f; d <= dist + 0.01f; d += 0.65f)
        {
            Vector2 p = Centro + dir * d;
            EfeitoMasmorra.Brotar(p + new Vector2(Random.Range(-0.15f, 0.15f), -0.25f), ArteTecnicas.Espinho, 0.7f, null);
            foreach (EnemyHealth e in EfeitosTecnica.Inimigos(p, 0.7f))
            {
                if (!feridos.Add(e)) continue;
                e.TakeDamage(dano);
                Bicho(e)?.Lentidao(0.5f, 2.5f);
            }
            yield return new WaitForSeconds(0.035f);
        }
    }

    // X — Metal: 5 lâminas em leque na direção do mouse.
    private IEnumerator Laminas()
    {
        Vector2 dir = MirarNoMouse();
        if (!jogadora.TryBeginAction()) yield break;
        pose.Mostrar(PoseJogador.Cajado, dir, 0.3f);
        yield return new WaitForSeconds(0.06f);
        int dano = Dano(0.6f);
        float baseAng = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        for (int k = -2; k <= 2; k++)
        {
            float a = (baseAng + k * 14f) * Mathf.Deg2Rad;
            var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            ProjetilTecnica.Disparar(Centro + d * 0.6f, d, 13f, 6f, 0.35f, dano, false, ArteTecnicas.Lamina, new Color(0.92f, 0.94f, 1f), 1.1f);
        }
        yield return new WaitForSeconds(0.24f);
        jogadora.EndAction();
    }

    // C — Água: onda em cone que empurra, deixa lento e apaga a queimadura dela.
    private IEnumerator Onda()
    {
        Vector2 dir = MirarNoMouse();
        if (!jogadora.TryBeginAction()) yield break;
        pose.Mostrar(PoseJogador.Cajado, dir, 0.4f);
        Vector2 c = Centro;
        float angulo = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        EfeitoMasmorra.Cone(c, dir, 3.5f, 70f, CorAgua, 0.25f);
        for (int k = 0; k < 3; k++)
            EfeitosTecnica.Mostrar(c + dir * 0.5f, ArteTecnicas.Onda, new Color(1f, 1f, 1f, 0.95f), 0.4f + 0.06f * k, 0.8f, 1.5f + 0.25f * k, angulo,
                EfeitosTecnica.OrdemEfeito, dir * (2.4f + 0.3f * k));
        QueimaduraMasmorra.Apagar();
        yield return new WaitForSeconds(0.12f);

        int dano = Dano(1.4f);
        foreach (EnemyHealth e in EfeitosTecnica.Inimigos(c, 3.6f))
        {
            if (!EfeitoMasmorra.NoCone(PosBicho(e), c, dir, 3.6f, 76f)) continue;
            e.TakeDamage(dano);
            InimigoBase b = Bicho(e);
            if (b != null) { b.Empurrar(dir * 10f); b.Lentidao(0.5f, 2f); }
        }
        yield return new WaitForSeconds(0.25f);
        jogadora.EndAction();
    }

    // V — Madeira: raízes prendem 2,5 s quem estiver no círculo e curam você.
    private IEnumerator Raizes()
    {
        Vector2 alvo = AlvoNoMouse(6f);
        Vector2 dir = MirarNoMouse();
        const float raio = 1.8f, duracao = 2.5f;
        StartCoroutine(Ocupada(0.3f));
        pose.Mostrar(PoseJogador.Cajado, dir, 0.3f);
        EfeitoMasmorra.Marca(alvo, CorMadeira, raio, duracao);
        for (int k = 0; k < 7; k++)
        {
            Vector2 p = alvo + Random.insideUnitCircle * raio * 0.85f;
            p.y = alvo.y + (p.y - alvo.y) * 0.6f;
            EfeitoMasmorra.Brotar(p, ArteTecnicas.Raiz, duracao, null);
        }

        int dano = Dano(0.25f);   // 2 tiques por segundo = 50%/s
        for (float t = 0f; t < duracao; t += 0.5f)
        {
            foreach (EnemyHealth e in EfeitosTecnica.Inimigos(alvo, raio))
            {
                e.TakeDamage(dano);
                Bicho(e)?.Lentidao(0f, 0.6f);
            }
            if (vida != null && !vida.IsDead)
            {
                vida.Heal(Mathf.Max(1, Mathf.RoundToInt(vida.MaxHealth * 0.015f)));
                EfeitosTecnica.Mostrar(Centro + new Vector2(Random.Range(-0.3f, 0.3f), 0.2f), ArteCultivo.Faisca, CorMadeira, 0.5f, 0.6f, 0.3f,
                    0f, EfeitosTecnica.OrdemEfeito, new Vector2(0f, 0.6f));
            }
            yield return new WaitForSeconds(0.5f);
        }
    }

    // B — Fogo: a fênix cai na marca e explode. Depois de Z, X, C, V na ordem: x1,6.
    private IEnumerator Fenix()
    {
        bool ciclo = OrdemCompleta;
        ordemElementos = 0;
        Vector2 alvo = AlvoNoMouse(7f);
        Vector2 dir = MirarNoMouse();
        const float raio = 2.5f, queda = 0.8f;
        StartCoroutine(Ocupada(0.35f));
        pose.Mostrar(PoseJogador.Cajado, dir, 0.35f);
        if (ciclo) NumeroDano.MostrarTexto(Centro + new Vector2(0f, 1.4f), "Grande Ciclo!", new Color(1f, 0.8f, 0.3f), 1.4f);
        EfeitoMasmorra.Marca(alvo, CorChama, raio, queda);

        var go = new GameObject("Fenix");
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sortingOrder = EfeitosTecnica.OrdemEfeito + 1;
        Sprite[] asas = ArteTecnicas.Fenix;
        Vector2 de = alvo + new Vector2(-5f, 6f);
        go.transform.localScale = Vector3.one * (ciclo ? 2f : 1.5f);
        go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(alvo.y - de.y, alvo.x - de.x) * Mathf.Rad2Deg + 35f);
        for (float t = 0f; t < 1f; t += Time.deltaTime / queda)
        {
            go.transform.position = Vector2.Lerp(de, alvo, t * t);
            sr.sprite = asas[Mathf.FloorToInt(t * 10f) % 2];
            if (Random.value < 0.4f) EfeitosTecnica.Mostrar(go.transform.position, ArteCultivo.Faisca, CorChama, 0.3f, 1f, 0.3f);
            yield return null;
        }
        Destroy(go);

        int dano = Dano(ciclo ? 9f * 1.6f : 9f);
        EfeitosTecnica.Mostrar(alvo, ArteTecnicas.Estouro, CorChama, 0.45f, 1f, raio * 1.6f);
        EfeitoMasmorra.Anel(alvo, CorChama, raio, 0.45f);
        EfeitoMasmorra.Anel(alvo, new Color(1f, 0.85f, 0.4f), raio * 0.6f, 0.3f);
        CortarMato(alvo, raio);
        foreach (EnemyHealth e in EfeitosTecnica.Inimigos(alvo, raio))
        {
            e.TakeDamage(dano);
            QueimaduraInimigo.Aplicar(e, Dano(ciclo ? 0.25f : 0.15f), 3f);
        }
    }
}
