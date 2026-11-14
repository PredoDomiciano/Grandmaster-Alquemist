using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

// Peças dos efeitos das técnicas: desenho que aparece e some, projétil que
// fere os bichos (uma vez cada) e a queimadura nos bichos (Fênix).
public class EfeitosTecnica : MonoBehaviour
{
    public const int OrdemEfeito = 30;

    // Sprite que fica "duracao" segundos, crescendo de escalaIni a escalaFim e
    // apagando no fim. Andar = deslocamento total no tempo todo (onda que avança).
    public static SpriteRenderer Mostrar(Vector2 pos, Sprite sprite, Color cor, float duracao,
        float escalaIni = 1f, float escalaFim = 1f, float angulo = 0f, int ordem = OrdemEfeito, Vector2 andar = default)
    {
        if (sprite == null) return null;
        var go = new GameObject("Efeito Tecnica");
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0f, 0f, angulo);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = cor;
        sr.sortingOrder = ordem;
        go.AddComponent<EfeitosTecnica>().StartCoroutine(Sumir(go, sr, cor, duracao, escalaIni, escalaFim, pos, andar));
        return sr;
    }

    private static IEnumerator Sumir(GameObject go, SpriteRenderer sr, Color cor, float duracao, float e0, float e1, Vector2 de, Vector2 andar)
    {
        for (float t = 0f; t < 1f; t += Time.deltaTime / duracao)
        {
            float e = Mathf.Lerp(e0, e1, 1f - (1f - t) * (1f - t));
            go.transform.localScale = new Vector3(e, e, 1f);
            go.transform.position = de + andar * t;
            float alfa = t < 0.6f ? 1f : 1f - (t - 0.6f) / 0.4f;
            sr.color = new Color(cor.r, cor.g, cor.b, cor.a * alfa);
            yield return null;
        }
        Destroy(go);
    }

    // Lâmina de luz em linha (Passo Relâmpago, Corte do Céu): cresce de 0 ao
    // comprimento no primeiro quarto do tempo, fica e afina até sumir.
    public static void Lamina(Vector2 de, Vector2 dir, float comprimento, float largura, Color cor, float duracao)
    {
        var go = new GameObject("Lamina de Luz");
        go.transform.position = de;
        go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = ArteTecnicas.LaminaCeu;   // 2 x 0,56 unidades, pivô na ponta esquerda
        sr.color = cor;
        sr.sortingOrder = OrdemEfeito;
        go.AddComponent<EfeitosTecnica>().StartCoroutine(Esticar(go, sr, cor, comprimento / 2f, largura / 0.5625f, duracao));
    }

    private static IEnumerator Esticar(GameObject go, SpriteRenderer sr, Color cor, float x, float y, float duracao)
    {
        for (float t = 0f; t < 1f; t += Time.deltaTime / duracao)
        {
            float comp = t < 0.25f ? t / 0.25f : 1f;
            float larg = t < 0.5f ? 1f : 1f - (t - 0.5f) / 0.5f;
            go.transform.localScale = new Vector3(x * comp, y * Mathf.Max(0.05f, larg), 1f);
            sr.color = new Color(cor.r, cor.g, cor.b, cor.a * (t < 0.6f ? 1f : 1f - (t - 0.6f) / 0.4f));
            yield return null;
        }
        Destroy(go);
    }

    // Bichos vivos a até "raio" do ponto (um por bicho, mesmo com vários colisores).
    // Os invulneráveis entram também: o golpe neles mostra o bloqueio (carapaça, cópias da raposa).
    public static List<EnemyHealth> Inimigos(Vector2 centro, float raio)
    {
        var lista = new List<EnemyHealth>();
        foreach (Collider2D c in Physics2D.OverlapCircleAll(centro, raio))
        {
            EnemyHealth e = c.GetComponentInParent<EnemyHealth>();
            if (e != null && !e.IsDead && !lista.Contains(e)) lista.Add(e);
        }
        return lista;
    }

    // Parede do mapa (Tilemap com colisor sólido)? Projétil para nela.
    public static bool EhParede(Collider2D c) =>
        c != null && !c.isTrigger && c.GetComponentInParent<EnemyHealth>() == null && !c.CompareTag("Player") &&
        (c.GetComponent<Tilemap>() != null || c is CompositeCollider2D);
}

// Projétil das técnicas (tirinho do cajado, lua crescente, lâminas de metal):
// voa reto, fere cada bicho uma vez e para na parede ou no primeiro bicho (se
// não atravessar).
public class ProjetilTecnica : MonoBehaviour
{
    private Vector2 dir;
    private float velocidade, alcance, raio, andado;
    private int dano;
    private bool atravessa;
    private Action<EnemyHealth> aoAcertar;
    private SpriteRenderer sr;
    private readonly HashSet<EnemyHealth> feridos = new HashSet<EnemyHealth>();

    public static ProjetilTecnica Disparar(Vector2 de, Vector2 direcao, float velocidade, float alcance, float raio,
        int dano, bool atravessa, Sprite sprite, Color cor, float escala = 1f, Action<EnemyHealth> aoAcertar = null)
    {
        var go = new GameObject("Projetil Tecnica");
        go.transform.position = de;
        go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direcao.y, direcao.x) * Mathf.Rad2Deg);
        go.transform.localScale = new Vector3(escala, escala, 1f);
        var p = go.AddComponent<ProjetilTecnica>();
        p.dir = direcao.normalized;
        p.velocidade = velocidade;
        p.alcance = alcance;
        p.raio = raio;
        p.dano = dano;
        p.atravessa = atravessa;
        p.aoAcertar = aoAcertar;
        p.sr = go.AddComponent<SpriteRenderer>();
        p.sr.sprite = sprite;
        p.sr.color = cor;
        p.sr.sortingOrder = EfeitosTecnica.OrdemEfeito;
        return p;
    }

    private void Update()
    {
        float passo = velocidade * Time.deltaTime;
        transform.position += (Vector3)(dir * passo);
        andado += passo;

        foreach (Collider2D c in Physics2D.OverlapCircleAll(transform.position, raio))
        {
            EnemyHealth e = c.GetComponentInParent<EnemyHealth>();
            if (e != null)
            {
                if (e.IsDead || !feridos.Add(e)) continue;
                e.TakeDamage(dano);
                aoAcertar?.Invoke(e);
                if (!atravessa) { Acabar(); return; }
                continue;
            }
            MatoCortavel mato = c.GetComponentInParent<MatoCortavel>();
            if (mato != null) { mato.Cortar(); continue; }
            if (EfeitosTecnica.EhParede(c)) { Acabar(); return; }
        }

        // Some devagar no último quarto do alcance.
        float resto = 1f - andado / alcance;
        if (resto < 0.25f && sr != null) { Color cor = sr.color; sr.color = new Color(cor.r, cor.g, cor.b, Mathf.Max(0f, resto / 0.25f)); }
        if (andado >= alcance) Destroy(gameObject);
    }

    private void Acabar()
    {
        if (sr != null) EfeitosTecnica.Mostrar(transform.position, ArteTecnicas.Estouro, sr.color, 0.18f, 0.4f, 0.8f);
        Destroy(gameObject);
    }
}

// Queimadura nos bichos (Fênix do Grande Ciclo): dano a cada 0,5 s por alguns segundos.
public class QueimaduraInimigo : MonoBehaviour
{
    private EnemyHealth vida;
    private int porTique;
    private float ate, proximo;

    public static void Aplicar(EnemyHealth e, int danoPorTique, float segundos)
    {
        if (e == null || e.IsDead || danoPorTique <= 0) return;
        QueimaduraInimigo q = e.GetComponent<QueimaduraInimigo>();
        if (q == null) q = e.gameObject.AddComponent<QueimaduraInimigo>();
        q.vida = e;
        q.porTique = Mathf.Max(danoPorTique, Time.time < q.ate ? q.porTique : 0);
        q.ate = Mathf.Max(q.ate, Time.time + segundos);
        q.proximo = Time.time + 0.5f;
    }

    private void Update()
    {
        if (vida == null || vida.IsDead || Time.time >= ate) { Destroy(this); return; }
        if (Time.time < proximo) return;
        proximo = Time.time + 0.5f;
        vida.TakeDamage(porTique);
        EfeitosTecnica.Mostrar((Vector2)transform.position + new Vector2(UnityEngine.Random.Range(-0.3f, 0.3f), 0.4f),
            ArteCultivo.Faisca, new Color(1f, 0.55f, 0.15f), 0.35f, 0.6f, 1f);
    }
}
