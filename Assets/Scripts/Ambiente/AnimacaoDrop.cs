using System.Collections.Generic;
using UnityEngine;

// Animação de todo item coletável (o CollectibleItem adiciona sozinho):
//  - ao cair, salta em arco, quica duas vezes e amassa um pouco ao tocar o chão;
//  - parado, flutua de pixel em pixel, com sombra embaixo e um brilho de vez em quando;
//  - com a jogadora por perto, voa até ela, como um ímã, e entra na mochila.
// Enquanto está no ar não pode ser pego. Mochila cheia: o item desiste e fica.
public class AnimacaoDrop : MonoBehaviour
{
    private enum Estado { Voando, Parado, Atraido }

    private const float RaioIma = 1.7f;
    private const float DistanciaColeta = 0.3f;
    private const float EsperaAposPousar = 0.25f;
    private const float EsperaMochilaCheia = 4f;
    private const float AlturaSombra = 0.3f;

    private static readonly float[] DuracaoPulos = { 0.42f, 0.2f, 0.12f };
    private static readonly float[] AlturaPulos = { 1f, 0.28f, 0.09f };
    private static readonly Collider2D[] encontrados = new Collider2D[8];
    private static Sprite sombraSprite;

    private CollectibleItem coletavel;
    private SpriteRenderer desenho;
    private Collider2D[] colisores;
    private Transform sombra;
    private SpriteRenderer sombraDesenho;
    private Transform jogador;
    private InventoryManager mochila;

    private Estado estado = Estado.Parado;
    private Vector3 escala;
    private Vector3 inicio;
    private Vector3 chao;
    private float tempo;
    private float amassar;
    private float espera;
    private float proximoBrilho;
    private float velocidade;
    private float fase;

    // Cria o item de um prefab e o lança a partir de "origem".
    public static GameObject Soltar(GameObject prefab, Vector3 origem)
    {
        GameObject item = Instantiate(prefab, origem, Quaternion.identity);
        OrdenarPelaBase.Ajustar(item);
        AnimacaoDrop animacao = item.GetComponent<AnimacaoDrop>();
        if (animacao != null) animacao.Lancar(origem);
        return item;
    }

    // Lugar sem parede, rocha ou água? (a jogadora e os bichos não contam)
    public static bool Livre(Vector2 ponto)
    {
        var filtro = new ContactFilter2D { useTriggers = false };
        filtro.NoFilter();
        filtro.useTriggers = false;
        int total = Physics2D.OverlapCircle(ponto, 0.25f, filtro, encontrados);
        for (int i = 0; i < total; i++)
        {
            Collider2D c = encontrados[i];
            if (c.GetComponentInParent<Player>() == null && c.GetComponentInParent<EnemyHealth>() == null) return false;
        }
        return true;
    }

    private void Awake()
    {
        coletavel = GetComponent<CollectibleItem>();
        desenho = GetComponentInChildren<SpriteRenderer>();
        colisores = GetComponents<Collider2D>();
        escala = transform.localScale;
        chao = transform.position;
        fase = Random.value * 6f;
        proximoBrilho = Time.time + Random.Range(1f, 4f);
        CriarSombra();
    }

    public void Lancar(Vector3 origem)
    {
        inicio = origem;
        chao = EscolherPouso(origem);
        tempo = 0f;
        estado = Estado.Voando;
        LigarColisores(false);
    }

    // Mochila cheia: fica onde está e só tenta de novo depois de um tempo.
    public void Recusado()
    {
        chao = transform.position;
        estado = Estado.Parado;
        espera = EsperaMochilaCheia;
        velocidade = 0f;
        transform.localScale = escala;
    }

    private Vector3 EscolherPouso(Vector3 origem)
    {
        for (int i = 0; i < 8; i++)
        {
            Vector2 desvio = Random.insideUnitCircle.normalized * Random.Range(0.6f, 1.2f);
            Vector3 ponto = origem + new Vector3(desvio.x, desvio.y * 0.7f, 0f);
            if (Livre(ponto)) return ponto;
        }
        return origem;
    }

    private void LigarColisores(bool ligado)
    {
        foreach (Collider2D c in colisores) c.enabled = ligado;
    }

    private void Update()
    {
        switch (estado)
        {
            case Estado.Voando: Voar(); break;
            case Estado.Parado: Flutuar(); break;
            case Estado.Atraido: IrAteJogadora(); break;
        }

        amassar = Mathf.MoveTowards(amassar, 0f, Time.deltaTime * 6f);
        if (estado != Estado.Atraido)
        {
            transform.localScale = new Vector3(escala.x * (1f + amassar * 0.3f), escala.y * (1f - amassar * 0.3f), escala.z);
        }
        AtualizarSombra();
    }

    private void Voar()
    {
        tempo += Time.deltaTime;
        float total = DuracaoPulos[0] + DuracaoPulos[1] + DuracaoPulos[2];
        if (tempo >= total)
        {
            Pousar();
            return;
        }

        float restante = tempo;
        int pulo = 0;
        while (restante > DuracaoPulos[pulo])
        {
            restante -= DuracaoPulos[pulo];
            pulo++;
            if (pulo == 1 || pulo == 2) amassar = Mathf.Max(amassar, 1f / pulo);
        }

        float k = restante / DuracaoPulos[pulo];
        float altura = AlturaPulos[pulo] * 4f * k * (1f - k);
        float avanco = 1f - Mathf.Pow(1f - tempo / total, 3f);
        transform.position = Vector3.Lerp(inicio, chao, avanco) + new Vector3(0f, altura, 0f);
    }

    private void Pousar()
    {
        transform.position = chao;
        estado = Estado.Parado;
        espera = EsperaAposPousar;
        amassar = 0.4f;
        LigarColisores(true);
    }

    private void Flutuar()
    {
        espera -= Time.deltaTime;
        float y = Mathf.Round((0.1f + Mathf.Sin(Time.time * 2.5f + fase) * 0.07f) * 16f) / 16f;
        transform.position = chao + new Vector3(0f, y, 0f);

        if (Time.time >= proximoBrilho)
        {
            proximoBrilho = Time.time + Random.Range(2.5f, 5f);
            if (desenho != null && desenho.isVisible) EfeitoImpacto.Brilho(transform.position, 1, desenho.sharedMaterial);
        }

        if (espera <= 0f && AcharJogadora() && Vector2.Distance(chao, Alvo) < RaioIma)
        {
            estado = Estado.Atraido;
        }
    }

    private void IrAteJogadora()
    {
        if (!AcharJogadora())
        {
            Recusado();
            return;
        }

        velocidade += 28f * Time.deltaTime;
        transform.position = Vector3.MoveTowards(transform.position, Alvo, velocidade * Time.deltaTime);
        float perto = Mathf.Clamp01(Vector2.Distance(transform.position, Alvo) / RaioIma);
        transform.localScale = escala * Mathf.Lerp(0.6f, 1f, perto);
        chao = transform.position + Vector3.down * 0.1f;

        // Coleta direto, sem depender do gatilho: a jogadora parada pode estar
        // com o corpo físico "dormindo", e aí o encontro não seria avisado.
        if (Vector2.Distance(transform.position, Alvo) < DistanciaColeta && !coletavel.TentarColetar(mochila))
        {
            Recusado();
        }
    }

    private Vector3 Alvo => jogador.position + new Vector3(0f, -0.5f, 0f);

    private bool AcharJogadora()
    {
        if (jogador == null)
        {
            GameObject go = GameObject.FindGameObjectWithTag("Player");
            if (go == null) return false;
            jogador = go.transform;
            mochila = go.GetComponent<InventoryManager>();
        }
        return mochila != null;
    }

    private void CriarSombra()
    {
        if (sombraSprite == null)
        {
            const int L = 10, A = 4;
            var tex = new Texture2D(L, A) { filterMode = FilterMode.Point };
            var px = new List<Color32>();
            for (int y = 0; y < A; y++)
            {
                for (int x = 0; x < L; x++)
                {
                    float nx = (x + 0.5f - L / 2f) / (L / 2f), ny = (y + 0.5f - A / 2f) / (A / 2f);
                    px.Add(nx * nx + ny * ny <= 1f ? new Color32(0, 0, 0, 255) : new Color32(0, 0, 0, 0));
                }
            }
            tex.SetPixels32(px.ToArray());
            tex.Apply();
            sombraSprite = Sprite.Create(tex, new Rect(0, 0, L, A), new Vector2(0.5f, 0.5f), 16f);
        }

        var go = new GameObject("Sombra");
        sombra = go.transform;
        sombra.SetParent(transform, false);
        sombraDesenho = go.AddComponent<SpriteRenderer>();
        sombraDesenho.sprite = sombraSprite;
        if (desenho != null)
        {
            sombraDesenho.sortingOrder = desenho.sortingOrder - 1;
            sombraDesenho.sharedMaterial = desenho.sharedMaterial;
        }
    }

    // Fica no chão e diminui conforme o item sobe.
    private void AtualizarSombra()
    {
        float altura = Mathf.Max(0f, transform.position.y - chao.y);
        sombra.position = chao + new Vector3(0f, -AlturaSombra, 0f);
        float k = Mathf.Lerp(1f, 0.5f, altura);
        Vector3 pai = transform.lossyScale;
        sombra.localScale = new Vector3(k / pai.x, k / pai.y, 1f);
        sombraDesenho.color = new Color(1f, 1f, 1f, estado == Estado.Atraido ? 0f : 0.3f * k);
    }
}
