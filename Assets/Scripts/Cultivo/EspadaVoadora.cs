using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

// Espada voadora (Z da Escola da Espada, Escolas/TecnicasJogador): a espada sai da mão e
// segue o cursor do mouse, como telecinese, cortando inimigos e mato por onde
// passa. Z de novo (ou o Qi acabar) e ela volta, e o golpe normal da espada
// volta a funcionar. Só para quem já cultiva; gasta Qi de uso enquanto voa.
// Adicionada sozinha ao jogador pelo Cultivo.
[RequireComponent(typeof(Player))]
public class EspadaVoadora : MonoBehaviour
{
    private const float VelocidadeMaxima = 14f;
    private const float Alcance = 7.5f;        // distância máxima do jogador
    private const float RaioCorte = 0.6f;
    private const float RecargaPorInimigo = 0.35f;
    private const float QiPorSegundo = 4f;
    private const float FracaoDano = 0.8f;      // do dano da espada na mão

    private enum Estado { NaMao, Voando, Voltando }

    private Estado estado = Estado.NaMao;
    private PlayerHealth vida;
    private PlayerCombat combate;
    private Transform espada;
    private SpriteRenderer desenho;
    private TrailRenderer rastro;
    private Vector2 velocidade;
    private float qiAcumulado;
    private readonly Dictionary<EnemyHealth, float> proximoCorte = new Dictionary<EnemyHealth, float>();

    // O PlayerCombat pergunta isto: com a espada voando, não há golpe normal.
    public static bool Fora(GameObject jogador)
    {
        var e = jogador.GetComponent<EspadaVoadora>();
        return e != null && e.estado != Estado.NaMao;
    }

    private void Awake()
    {
        vida = GetComponent<PlayerHealth>();
        combate = GetComponent<PlayerCombat>();
    }

    private void OnDisable()
    {
        if (espada != null) Destroy(espada.gameObject);
        estado = Estado.NaMao;
    }

    private void Update()
    {
        if (estado == Estado.NaMao || espada == null) return;
        if (vida != null && vida.IsDead)
        {
            Recolher();
            return;
        }

        Vector2 origem = (Vector2)transform.position + new Vector2(0f, -0.2f);
        Vector2 alvo = estado == Estado.Voltando ? origem : AlvoDoMouse(origem);
        Mover(alvo);

        if (estado == Estado.Voando)
        {
            Cortar();
            GastarQi();
        }
        else if (Vector2.Distance(espada.position, origem) < 0.5f)
        {
            Recolher();
        }
    }

    // Z da Escola da Espada (TecnicasJogador): lança ou chama de volta.
    // Devolve true se a espada saiu agora (aí conta a recarga).
    public bool Alternar()
    {
        if (estado == Estado.NaMao) return Lancar();
        if (estado == Estado.Voando) estado = Estado.Voltando;
        return false;
    }

    private bool Lancar()
    {
        if (!Cultivo.Cultivador)
        {
            AvisoTela.Mostrar("Espada voadora", "Só quem cultiva o Qi consegue guiar a espada com a mente.", TemaUI.CremeApagado, 2.4f);
            return false;
        }
        if (vida != null && vida.CurrentQi < 5)
        {
            AvisoTela.Mostrar("Qi insuficiente", "Medite para recuperar o Qi.", TemaUI.VermelhoAviso, 2f);
            return false;
        }

        estado = Estado.Voando;
        velocidade = Vector2.zero;
        proximoCorte.Clear();
        CriarEspada();
        return true;
    }

    private void Recolher()
    {
        estado = Estado.NaMao;
        if (espada != null) Destroy(espada.gameObject);
        espada = null;
    }

    private Vector2 AlvoDoMouse(Vector2 origem)
    {
        if (TecnicasJogador.MiraTeste.HasValue) return origem + Vector2.ClampMagnitude(TecnicasJogador.MiraTeste.Value - origem, Alcance);
        Camera cam = Camera.main;
        if (cam == null || Mouse.current == null) return origem;
        Vector3 tela = Mouse.current.position.ReadValue();
        tela.z = -cam.transform.position.z;
        Vector2 mundo = cam.ScreenToWorldPoint(tela);
        return origem + Vector2.ClampMagnitude(mundo - origem, Alcance);
    }

    // Persegue o alvo com aceleração (dá aquela curva de espada voando) e
    // aponta a lâmina para onde está indo.
    private void Mover(Vector2 alvo)
    {
        Vector2 pos = espada.position;
        Vector2 desejada = Vector2.ClampMagnitude((alvo - pos) * 8f, VelocidadeMaxima * (estado == Estado.Voltando ? 1.4f : 1f));
        velocidade = Vector2.MoveTowards(velocidade, desejada, 60f * Time.deltaTime);
        pos += velocidade * Time.deltaTime;
        espada.position = new Vector3(pos.x, pos.y, 0f);

        if (velocidade.sqrMagnitude > 0.5f)
        {
            // O desenho da espada aponta para cima-direita (45°).
            float angulo = Mathf.Atan2(velocidade.y, velocidade.x) * Mathf.Rad2Deg - 45f;
            espada.rotation = Quaternion.Lerp(espada.rotation, Quaternion.Euler(0f, 0f, angulo), 20f * Time.deltaTime);
        }
        if (desenho != null) desenho.color = Color.Lerp(Color.white, Cultivo.CorReino, 0.25f);
    }

    private void Cortar()
    {
        int dano = Mathf.Max(1, Mathf.RoundToInt((combate != null ? combate.DanoAtual : 40) * FracaoDano));
        foreach (Collider2D c in Physics2D.OverlapCircleAll(espada.position, RaioCorte))
        {
            EnemyHealth inimigo = c.GetComponentInParent<EnemyHealth>();
            if (inimigo != null && !inimigo.IsDead)
            {
                if (proximoCorte.TryGetValue(inimigo, out float quando) && Time.time < quando) continue;
                proximoCorte[inimigo] = Time.time + RecargaPorInimigo;
                inimigo.TakeDamage(dano);
                continue;
            }
            MatoCortavel mato = c.GetComponentInParent<MatoCortavel>();
            if (mato != null) mato.Cortar();
        }
    }

    private void GastarQi()
    {
        if (vida == null) return;
        qiAcumulado += QiPorSegundo * Time.deltaTime;
        int inteiro = Mathf.FloorToInt(qiAcumulado);
        if (inteiro <= 0) return;
        qiAcumulado -= inteiro;
        if (!vida.UseQi(inteiro))
        {
            estado = Estado.Voltando;   // Qi acabou: a espada volta sozinha
            AvisoTela.Mostrar("Qi esgotado", "A espada volta para a sua mão.", TemaUI.CremeApagado, 1.8f);
        }
    }

    private void CriarEspada()
    {
        var go = new GameObject("Espada Voadora");
        go.transform.position = transform.position + new Vector3(0.4f, 0.2f, 0f);
        espada = go.transform;

        desenho = go.AddComponent<SpriteRenderer>();
        desenho.sprite = SpriteDaEspada();
        desenho.sortingOrder = 30;

        rastro = go.AddComponent<TrailRenderer>();
        rastro.time = 0.22f;
        rastro.startWidth = 0.28f;
        rastro.endWidth = 0f;
        rastro.minVertexDistance = 0.05f;
        rastro.sortingOrder = 29;
        rastro.material = new Material(Shader.Find("Sprites/Default"));
        Color cor = Cultivo.CorReino;
        rastro.startColor = new Color(cor.r, cor.g, cor.b, 0.8f);
        rastro.endColor = new Color(cor.r, cor.g, cor.b, 0f);

        var luz = new GameObject("Luz").AddComponent<Light2D>();
        luz.transform.SetParent(go.transform, false);
        luz.lightType = Light2D.LightType.Point;
        luz.color = cor;
        luz.pointLightOuterRadius = 2.2f;
        luz.pointLightInnerRadius = 0.3f;
        luz.intensity = 0.9f;
    }

    // O mesmo desenho do ícone da espada na hotbar.
    private static Sprite SpriteDaEspada()
    {
        foreach (ItemFerramenta f in Resources.LoadAll<ItemFerramenta>("Ferramentas"))
        {
            if (f.tipo == TipoFerramenta.Espada && f.icon != null) return f.icon;
        }
        return ArteCultivo.Faisca;
    }
}
