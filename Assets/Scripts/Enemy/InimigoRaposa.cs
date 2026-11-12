using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Raposa Ilusória (andares 81-89, sozinha). Rápida e enganadora:
//  - Ilusões: some numa nuvem de fumaça e reaparece com 2 cópias em volta da
//    jogadora. Só a verdadeira tem o olho roxo brilhando. Bater numa cópia
//    a desfaz em fumaça; bater na verdadeira desfaz todas.
//  - Fogo-de-Raposa: 3 chamas roxas giram em volta dela e são lançadas, uma
//    a uma (a faixa no chão avisa). A última persegue a jogadora por um tempo.
public class InimigoRaposa : InimigoBase
{
    private enum Estado { Andando, Conjurando, Lancando, Sumindo, Recuperando }

    private const float RaioIlusao = 3f;
    private const float DuracaoCopias = 5f;
    private static readonly Color CorAviso = new Color(0.75f, 0.45f, 1f);
    private static readonly Color CorFumaca = new Color(0.85f, 0.8f, 0.95f, 0.9f);

    [Header("Movimento")]
    public float velocidade = 3.2f;

    [Header("Animações (desenhadas pelo ArteInimigos)")]
    public Sprite[] andando;
    public Sprite[] conjurando;
    public Sprite[] copiaAndando;
    public Sprite[] copiaConjurando;
    public Sprite chamaRoxa;

    private class Copia
    {
        public GameObject go;
        public SpriteRenderer sr;
        public float angulo;
    }

    private Estado estado = Estado.Andando;
    private float timer, recargaFogo, recargaIlusao, anguloRoda, sentido, fimCopias, tempoAnim;
    private int lancadas;
    private readonly List<Copia> copias = new List<Copia>();
    private readonly List<Transform> chamas = new List<Transform>();

    private Vector2 Pes => PosicaoJogador - new Vector2(0f, 0.4f);
    private bool ComCopias => copias.Count > 0;

    protected override void Awake()
    {
        base.Awake();
        recargaFogo = Random.Range(2f, 3.5f);
        recargaIlusao = Random.Range(3f, 5f);
        sentido = Random.value < 0.5f ? -1f : 1f;
    }

    protected override void Pensar()
    {
        timer -= Time.deltaTime;
        recargaFogo -= Time.deltaTime;
        recargaIlusao -= Time.deltaTime;
        tempoAnim += Time.deltaTime;

        if (ComCopias && Time.time >= fimCopias) DesfazerCopias();

        switch (estado)
        {
            case Estado.Andando:
                Tocar(andando, 7f);
                if (!JogadorVivo || DistanciaJogador > raioDeteccao) { VelocidadeDesejada = Vector2.zero; break; }
                // Roda em volta dela, a meia distância (com as cópias, na mesma roda).
                anguloRoda += sentido * (ComCopias ? 30f : 45f) * Time.deltaTime;
                Vector2 ponto = Pes + Circulo(anguloRoda) * RaioIlusao;
                Vector2 ir = ponto - (Vector2)transform.position;
                VelocidadeDesejada = ir.sqrMagnitude > 0.05f ? ir.normalized * velocidade : Vector2.zero;
                Olhar(DirecaoJogador);

                if (recargaIlusao <= 0f && !ComCopias)
                {
                    estado = Estado.Sumindo;
                    timer = 0.35f;
                    vida.Invulneravel = true;
                    VelocidadeDesejada = Vector2.zero;
                    EfeitoMasmorra.Anel(transform.position + new Vector3(0f, 0.6f, 0f), CorFumaca, 1.1f, 0.35f);
                }
                else if (recargaFogo <= 0f && DistanciaJogador < 7f)
                {
                    estado = Estado.Conjurando;
                    timer = 1f;
                    VelocidadeDesejada = Vector2.zero;
                    CriarChamas();
                }
                break;

            case Estado.Conjurando:
                // As 3 chamas giram em volta dela.
                Tocar(conjurando, 1f);
                VelocidadeDesejada = Vector2.zero;
                if (JogadorVivo) Olhar(DirecaoJogador);
                GirarChamas(400f);
                if (timer <= 0f)
                {
                    estado = Estado.Lancando;
                    timer = 0f;
                    lancadas = 0;
                }
                break;

            case Estado.Lancando:
                Tocar(conjurando, 1f);
                VelocidadeDesejada = Vector2.zero;
                GirarChamas(250f);
                if (timer <= 0f)
                {
                    LancarProxima();
                    timer = 0.45f;
                    if (lancadas >= 3)
                    {
                        recargaFogo = Random.Range(4f, 5.5f);
                        Recuperar(0.6f);
                    }
                }
                break;

            case Estado.Sumindo:
                VelocidadeDesejada = Vector2.zero;
                corBase = new Color(1f, 1f, 1f, Mathf.Clamp01(timer / 0.35f));
                if (timer <= 0f) Reaparecer();
                break;

            case Estado.Recuperando:
                Tocar(andando, 4f);
                VelocidadeDesejada = Vector2.zero;
                if (timer <= 0f) estado = Estado.Andando;
                break;
        }

        AtualizarCopias();
    }

    private static Vector2 Circulo(float graus)
    {
        float a = graus * Mathf.Deg2Rad;
        return new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.75f);
    }

    // ------------------------------------------------------------ Ilusões

    // Reaparece num ponto da roda em volta dela, com 2 cópias nos outros terços.
    private void Reaparecer()
    {
        anguloRoda = Random.Range(0f, 360f);
        Vector2 pos = Pes + Circulo(anguloRoda) * RaioIlusao;
        rb.position = pos;
        transform.position = pos;
        vida.Invulneravel = false;
        corBase = Color.white;
        EfeitoMasmorra.Anel(pos + new Vector2(0f, 0.6f), CorFumaca, 0.9f, 0.3f);
        for (int i = 1; i <= 2; i++) CriarCopia(anguloRoda + i * 120f);
        fimCopias = Time.time + DuracaoCopias;
        recargaIlusao = Random.Range(8f, 10f);
        Recuperar(0.3f);
    }

    // A cópia é só um desenho com área de acerto: bater nela a desfaz.
    private void CriarCopia(float angulo)
    {
        var go = new GameObject("Copia da Raposa") { layer = gameObject.layer };
        Vector2 pos = Pes + Circulo(angulo) * RaioIlusao;
        go.transform.position = pos;
        var corpo = go.AddComponent<Rigidbody2D>();
        corpo.bodyType = RigidbodyType2D.Kinematic;
        var saude = go.AddComponent<EnemyHealth>();
        saude.Invulneravel = true;

        var desenho = new GameObject("Visual") { layer = gameObject.layer };
        desenho.transform.SetParent(go.transform, false);
        var sr = desenho.AddComponent<SpriteRenderer>();
        sr.sprite = copiaAndando[0];
        sr.sortingOrder = visual.sortingOrder;
        sr.sharedMaterial = visual.sharedMaterial;
        sr.spriteSortPoint = SpriteSortPoint.Pivot;
        var minhaCaixa = visual.GetComponent<BoxCollider2D>();
        var caixa = desenho.AddComponent<BoxCollider2D>();
        caixa.isTrigger = true;
        if (minhaCaixa != null) { caixa.size = minhaCaixa.size; caixa.offset = minhaCaixa.offset; }

        var c = new Copia { go = go, sr = sr, angulo = angulo };
        copias.Add(c);
        saude.OnBloqueado += _ => DesfazerCopia(c);
        EfeitoMasmorra.Anel(pos + new Vector2(0f, 0.6f), CorFumaca, 0.9f, 0.3f);
    }

    // As cópias rodam junto, olham para ela e imitam a pose da verdadeira.
    private void AtualizarCopias()
    {
        if (!ComCopias) return;
        bool conjura = estado == Estado.Conjurando || estado == Estado.Lancando;
        Sprite[] quadros = conjura ? copiaConjurando : copiaAndando;
        Sprite quadro = quadros[Mathf.FloorToInt(tempoAnim * 7f) % quadros.Length];
        for (int i = copias.Count - 1; i >= 0; i--)
        {
            Copia c = copias[i];
            if (c.go == null) { copias.RemoveAt(i); continue; }
            if (!conjura) c.angulo += sentido * 30f * Time.deltaTime;
            Vector2 alvo = Pes + Circulo(c.angulo) * RaioIlusao;
            c.go.transform.position = Vector2.MoveTowards(c.go.transform.position, alvo, velocidade * Time.deltaTime);
            c.sr.sprite = quadro;
            c.sr.flipX = PosicaoJogador.x < c.go.transform.position.x;
            c.sr.color = corBase;
        }
    }

    private void DesfazerCopia(Copia c)
    {
        if (c.go == null) return;
        EfeitoMasmorra.Anel(c.go.transform.position + new Vector3(0f, 0.6f, 0f), CorFumaca, 1f, 0.35f);
        EfeitoMasmorra.Anel(c.go.transform.position + new Vector3(0f, 0.6f, 0f), new Color(0.6f, 0.55f, 0.7f, 0.8f), 0.6f, 0.3f);
        Destroy(c.go);
        copias.Remove(c);
    }

    private void DesfazerCopias()
    {
        for (int i = copias.Count - 1; i >= 0; i--) DesfazerCopia(copias[i]);
        copias.Clear();
    }

    // ------------------------------------------------------- Fogo-de-Raposa

    private void CriarChamas()
    {
        LimparChamas();
        for (int i = 0; i < 3; i++)
        {
            var go = new GameObject("Fogo de Raposa");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = chamaRoxa;
            sr.sortingOrder = 30;
            sr.sharedMaterial = visual.sharedMaterial;
            Destroy(go, 6f);   // some mesmo se a raposa morrer no meio
            chamas.Add(go.transform);
        }
        GirarChamas(0f);
    }

    private void GirarChamas(float grausPorSegundo)
    {
        anguloChamas += grausPorSegundo * Time.deltaTime;
        int n = 0;
        foreach (Transform t in chamas)
        {
            if (t == null) continue;
            float a = (anguloChamas + n * 120f) * Mathf.Deg2Rad;
            t.position = (Vector2)transform.position + new Vector2(0f, 0.8f) + new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.6f) * 1.1f;
            n++;
        }
    }
    private float anguloChamas;

    // As duas primeiras vão retas (com faixa de aviso); a última persegue.
    private void LancarProxima()
    {
        if (lancadas >= chamas.Count) { lancadas = 3; return; }
        Transform t = chamas[lancadas];
        chamas[lancadas] = null;
        lancadas++;
        if (t == null || !JogadorVivo) { if (t != null) Destroy(t.gameObject); return; }
        Vector2 de = t.position;
        Vector2 alvo = PosicaoJogador;
        if (lancadas < 3)
        {
            Destroy(t.gameObject);
            Vector2 dir = (alvo - de).normalized;
            EfeitoMasmorra.Faixa(de, de + dir * 9f, 0.7f, CorAviso, 0.3f);
            StartCoroutine(LancarReta(de, dir));
        }
        else StartCoroutine(Perseguir(t));
    }

    private IEnumerator LancarReta(Vector2 de, Vector2 dir)
    {
        yield return new WaitForSeconds(0.3f);
        ProjetilMasmorra.Reto(de, dir, 8f, 9f, chamaRoxa, visual.sharedMaterial, Mathf.RoundToInt(dano * 0.8f), 0.45f);
    }

    // Chama que vira devagar atrás dela (dá para despistar correndo de lado).
    private IEnumerator Perseguir(Transform t)
    {
        Vector2 dir = ((Vector2)PosicaoJogador - (Vector2)t.position).normalized;
        for (float passou = 0f; passou < 2.6f; passou += Time.deltaTime)
        {
            if (t == null) yield break;
            if (JogadorVivo)
            {
                Vector2 quer = ((Vector2)jogador.position - new Vector2(0f, 0.3f) - (Vector2)t.position).normalized;
                dir = Vector3.RotateTowards(dir, quer, 2.2f * Time.deltaTime, 0f);
                if (Vector2.Distance(t.position, (Vector2)jogador.position - new Vector2(0f, 0.3f)) < 0.5f)
                {
                    ProjetilMasmorra.Ferir(dano);
                    EfeitoMasmorra.Anel(t.position, CorAviso, 0.7f, 0.25f);
                    Destroy(t.gameObject);
                    yield break;
                }
            }
            t.position = (Vector2)t.position + dir * 4.6f * Time.deltaTime;
            yield return null;
        }
        if (t != null)
        {
            EfeitoMasmorra.Anel(t.position, CorAviso, 0.5f, 0.2f);
            Destroy(t.gameObject);
        }
    }

    private void LimparChamas()
    {
        foreach (Transform t in chamas) if (t != null) Destroy(t.gameObject);
        chamas.Clear();
    }

    private void Recuperar(float tempo)
    {
        estado = Estado.Recuperando;
        timer = tempo;
    }

    protected override void AoSerFerido(int quanto)
    {
        base.AoSerFerido(quanto);
        // Achou a verdadeira: as cópias se desfazem.
        if (ComCopias) DesfazerCopias();
    }

    protected override void AoMorrer()
    {
        vida.Invulneravel = false;
        corBase = Color.white;
        DesfazerCopias();
        LimparChamas();
        base.AoMorrer();
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        foreach (Copia c in copias) if (c.go != null) Destroy(c.go);
        foreach (Transform t in chamas) if (t != null) Destroy(t.gameObject);
    }
}
