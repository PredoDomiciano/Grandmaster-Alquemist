using UnityEngine;

// Coisas que os bichos da masmorra atiram:
//  - Reto: voa em linha (lascas da lesma) e machuca a jogadora ao encostar;
//    some ao bater numa parede ou no fim do alcance.
//  - Arco: sobe e desce até um ponto marcado (rocha do golem); ao cair
//    chama "aoPousar", que decide o dano (quem atira já marcou o chão).
public class ProjetilMasmorra : MonoBehaviour
{
    private bool emArco;
    private Vector2 inicio, fim, direcao;
    private float velocidade, alcance, altura, duracao, raio, tempo;
    private int dano;
    private Transform desenho;
    private System.Action<Vector2> aoPousar;
    private System.Action aoAcertar;

    private static Transform jogador;
    private static PlayerHealth vidaJogador;

    // "aoAcertar" (opcional) roda quando acerta a jogadora: a bola de teia
    // da aranha prende, por exemplo.
    public static void Reto(Vector2 de, Vector2 dir, float velocidade, float alcance, Sprite sprite, Material material,
        int dano, float raio, System.Action aoAcertar = null)
    {
        var p = Criar("Lasca", de, sprite, material, 5);
        p.aoAcertar = aoAcertar;
        p.direcao = dir.normalized;
        p.velocidade = velocidade;
        p.alcance = alcance;
        p.dano = dano;
        p.raio = raio;
        p.inicio = de;
        p.desenho.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(p.direcao.y, p.direcao.x) * Mathf.Rad2Deg);
    }

    public static void Arco(Vector2 de, Vector2 ate, float altura, float duracao, Sprite sprite, Material material,
        System.Action<Vector2> aoPousar)
    {
        // No ar fica por cima de tudo; a sombra corre pelo chão.
        var p = Criar("Rocha", de, sprite, material, 30);
        p.emArco = true;
        p.inicio = de;
        p.fim = ate;
        p.altura = altura;
        p.duracao = duracao;
        p.aoPousar = aoPousar;

        var sombra = new GameObject("Sombra").AddComponent<SpriteRenderer>();
        sombra.transform.SetParent(p.transform, false);
        sombra.transform.localScale = new Vector3(0.4f, 0.22f, 1f);
        sombra.sprite = EfeitoMasmorra.DiscoBranco;
        sombra.color = new Color(0f, 0f, 0f, 0.35f);
        sombra.sortingOrder = 0;
    }

    private static ProjetilMasmorra Criar(string nome, Vector2 de, Sprite sprite, Material material, int ordem)
    {
        var go = new GameObject(nome);
        go.transform.position = de;
        var p = go.AddComponent<ProjetilMasmorra>();
        var sr = new GameObject("Desenho").AddComponent<SpriteRenderer>();
        sr.transform.SetParent(go.transform, false);
        sr.sprite = sprite;
        sr.sortingOrder = ordem;
        if (material != null) sr.sharedMaterial = material;
        if (ordem == 5) OrdenarPelaBase.Ajustar(go);
        p.desenho = sr.transform;
        return p;
    }

    private void Update()
    {
        tempo += Time.deltaTime;
        if (emArco)
        {
            float t = Mathf.Clamp01(tempo / duracao);
            transform.position = Vector2.Lerp(inicio, fim, t);
            desenho.localPosition = new Vector3(0f, altura * 4f * t * (1f - t), 0f);
            desenho.Rotate(0f, 0f, -360f * Time.deltaTime);
            if (t >= 1f)
            {
                aoPousar?.Invoke(fim);
                Destroy(gameObject);
            }
            return;
        }

        Vector2 pos = (Vector2)transform.position + direcao * velocidade * Time.deltaTime;
        transform.position = pos;
        if (AcertouJogadora(pos))
        {
            if (dano > 0) Ferir(dano);
            aoAcertar?.Invoke();
            Destroy(gameObject);
            return;
        }
        if (Vector2.Distance(inicio, pos) > alcance || BateuNaParede(pos))
        {
            EfeitoMasmorra.Anel(pos, new Color(0.8f, 1f, 0.95f, 0.8f), 0.35f, 0.25f);
            Destroy(gameObject);
        }
    }

    private bool AcertouJogadora(Vector2 pos)
    {
        if (!AcharJogadora()) return false;
        if (vidaJogador.IsDead) return false;
        return Vector2.Distance(pos, (Vector2)jogador.position + new Vector2(0f, -0.5f)) <= raio;
    }

    public static bool AcharJogadora()
    {
        if (jogador != null && vidaJogador != null) return true;
        GameObject go = GameObject.FindGameObjectWithTag("Player");
        if (go == null) return false;
        jogador = go.transform;
        vidaJogador = go.GetComponent<PlayerHealth>();
        return vidaJogador != null;
    }

    // Lascas e lâminas de vários bichos podem chegar juntas; a vida não tem
    // tempo de invencibilidade, então os acertos de projétil/zona dividem uma
    // folga curta (o que chega dentro dela some sem machucar).
    private const float FolgaEntreAcertos = 0.4f;
    private static float ultimoAcerto = -99f;

    public static void Ferir(int dano)
    {
        if (!AcharJogadora() || vidaJogador.IsDead) return;
        if (Time.time - ultimoAcerto < FolgaEntreAcertos) return;
        ultimoAcerto = Time.time;
        vidaJogador.TakeDamage(dano);
    }

    public static Transform Jogadora => AcharJogadora() ? jogador : null;
    public static PlayerHealth VidaJogadora => AcharJogadora() ? vidaJogador : null;

    // Parede = colisor sólido parado (as paredes do andar). Bichos e a
    // jogadora têm Rigidbody que se mexe e não contam.
    private static bool BateuNaParede(Vector2 pos)
    {
        foreach (Collider2D c in Physics2D.OverlapPointAll(pos))
        {
            if (c.isTrigger) continue;
            Rigidbody2D rb = c.attachedRigidbody;
            if (rb == null || rb.bodyType == RigidbodyType2D.Static) return true;
        }
        return false;
    }
}
