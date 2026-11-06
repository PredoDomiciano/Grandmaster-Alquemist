using System.Collections;
using UnityEngine;

// Efeitos de impacto das ferramentas: lascas que voam e caem no chão, folhas
// que descem balançando, poeira que sobe, e um tremor curtinho no objeto.
// Tudo feito com pixels soltos (1 px = 1/16 de unidade), sem ParticleSystem.
public static class EfeitoImpacto
{
    private static Sprite pixel;
    private static Player jogadora;

    public static readonly Color[] CoresMadeira =
    {
        new Color32(222, 190, 140, 255), new Color32(186, 140, 92, 255),
        new Color32(152, 106, 66, 255), new Color32(96, 62, 40, 255),
    };
    public static readonly Color[] CoresFolha =
    {
        new Color32(62, 118, 72, 255), new Color32(98, 154, 88, 255), new Color32(146, 192, 116, 255),
    };
    public static readonly Color[] CoresPedra =
    {
        new Color32(198, 200, 202, 255), new Color32(162, 166, 170, 255),
        new Color32(126, 130, 136, 255), new Color32(90, 94, 102, 255),
    };

    // Lado da jogadora em relação ao objeto (+1 direita, -1 esquerda): as
    // lascas saem do lado em que a ferramenta bateu.
    public static float LadoDaJogadora(Vector3 posicao)
    {
        if (jogadora == null)
        {
            jogadora = Object.FindAnyObjectByType<Player>();
        }
        if (jogadora == null)
        {
            return Random.value < 0.5f ? -1f : 1f;
        }
        float dx = jogadora.transform.position.x - posicao.x;
        return Mathf.Abs(dx) < 0.2f ? (Random.value < 0.5f ? -1f : 1f) : Mathf.Sign(dx);
    }

    // Lascas: saltam em arco para o lado indicado, quicam no chão e somem.
    public static void Lascas(Vector3 origem, Color[] cores, int quantidade, float lado, Material material)
    {
        for (int i = 0; i < quantidade; i++)
        {
            Vector2 velocidade = new Vector2(lado * Random.Range(0.6f, 2.2f) + Random.Range(-0.4f, 0.4f), Random.Range(1.6f, 3.2f));
            float chao = origem.y - Random.Range(0.15f, 0.45f);
            int tamanho = Random.value < 0.35f ? 2 : 1;
            CriarPedaco(origem + (Vector3)Random.insideUnitCircle * 0.1f, cores[Random.Range(0, cores.Length)], tamanho, material)
                .Iniciar(velocidade, -9f, chao, Random.Range(0.6f, 0.9f), false);
        }
    }

    // Folhas: caem devagar da copa, balançando de um lado para o outro.
    public static void Folhas(Vector3 origem, int quantidade, Material material)
    {
        for (int i = 0; i < quantidade; i++)
        {
            Vector3 inicio = origem + new Vector3(Random.Range(-0.8f, 0.8f), Random.Range(-0.3f, 0.3f), 0f);
            CriarPedaco(inicio, CoresFolha[Random.Range(0, CoresFolha.Length)], 2, material)
                .Iniciar(new Vector2(0f, -0.6f), 0f, inicio.y - Random.Range(1.6f, 2.6f), Random.Range(1.2f, 1.8f), true);
        }
    }

    // Poeira: nuvenzinha clara que sobe um pouco e desaparece.
    public static void Poeira(Vector3 origem, int quantidade, Material material)
    {
        for (int i = 0; i < quantidade; i++)
        {
            var cor = new Color(0.85f, 0.83f, 0.78f, 0.7f);
            CriarPedaco(origem + new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(-0.1f, 0.1f), 0f), cor, 2, material)
                .Iniciar(new Vector2(Random.Range(-0.3f, 0.3f), Random.Range(0.3f, 0.6f)), 0f, -9999f, Random.Range(0.35f, 0.55f), false);
        }
    }

    // Brilho: pontinhos dourados que sobem e somem (item parado ou coletado).
    public static void Brilho(Vector3 origem, int quantidade, Material material)
    {
        for (int i = 0; i < quantidade; i++)
        {
            Color cor = Random.value < 0.5f ? new Color(1f, 0.95f, 0.7f) : new Color(1f, 0.8f, 0.35f);
            CriarPedaco(origem + (Vector3)Random.insideUnitCircle * 0.3f, cor, 1, material)
                .Iniciar(new Vector2(Random.Range(-0.3f, 0.3f), Random.Range(0.5f, 1.1f)), 0f, -9999f, Random.Range(0.3f, 0.5f), false);
        }
    }

    // Tremor curto: desloca o desenho 1 px para os lados, cada vez menos.
    public static IEnumerator Tremer(Transform alvo, float pixels, float duracao)
    {
        Vector3 original = alvo.localPosition;
        for (float t = 0f; t < duracao; t += Time.deltaTime)
        {
            float k = 1f - t / duracao;
            float dx = Mathf.Sign(Mathf.Sin(t * 90f)) * pixels / 16f * k;
            alvo.localPosition = original + new Vector3(dx, 0f, 0f);
            yield return null;
        }
        alvo.localPosition = original;
    }

    // Balanço bem leve da copa (poucos graus), girando pela base do tronco.
    public static IEnumerator Balancar(Transform alvo, float graus, float duracao, float lado)
    {
        for (float t = 0f; t < duracao; t += Time.deltaTime)
        {
            float k = t / duracao;
            alvo.localRotation = Quaternion.Euler(0f, 0f, graus * lado * Mathf.Sin(k * Mathf.PI * 2f) * (1f - k));
            yield return null;
        }
        alvo.localRotation = Quaternion.identity;
    }

    private static Pedaco CriarPedaco(Vector3 posicao, Color cor, int tamanho, Material material)
    {
        if (pixel == null)
        {
            var tex = new Texture2D(1, 1) { filterMode = FilterMode.Point };
            tex.SetPixel(0, 0, Color.white);
            tex.Apply();
            pixel = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 16f);
        }

        var go = new GameObject("Lasca");
        go.transform.position = posicao;
        go.transform.localScale = Vector3.one * tamanho;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = pixel;
        sr.color = cor;
        sr.sortingOrder = 6;                       // por cima do objeto e da jogadora
        if (material != null)
        {
            sr.sharedMaterial = material;
        }
        return go.AddComponent<Pedaco>();
    }

    // Um pixel solto com física simples: gravidade, quique no "chão" e fade.
    private class Pedaco : MonoBehaviour
    {
        private Vector2 velocidade;
        private float gravidade, chao, vida, idade;
        private bool balancando;
        private SpriteRenderer sr;
        private float alfaInicial, fase;

        public void Iniciar(Vector2 v, float g, float yChao, float duracao, bool balancar)
        {
            velocidade = v;
            gravidade = g;
            chao = yChao;
            vida = duracao;
            balancando = balancar;
            sr = GetComponent<SpriteRenderer>();
            alfaInicial = sr.color.a;
            fase = Random.value * 6f;
        }

        private void Update()
        {
            idade += Time.deltaTime;
            velocidade.y += gravidade * Time.deltaTime;
            Vector3 p = transform.position + (Vector3)(velocidade * Time.deltaTime);
            if (balancando)
            {
                p.x += Mathf.Sin(idade * 6f + fase) * 0.6f * Time.deltaTime;
            }

            if (p.y < chao)
            {
                // Bateu no chão: quica uma vez, fraco, e para.
                p.y = chao;
                velocidade = Mathf.Abs(velocidade.y) > 1f ? new Vector2(velocidade.x * 0.4f, -velocidade.y * 0.3f) : Vector2.zero;
                gravidade = velocidade == Vector2.zero ? 0f : gravidade;
            }
            transform.position = p;

            // Some só no final da vida.
            float k = idade / vida;
            if (k > 0.65f)
            {
                Color c = sr.color;
                c.a = alfaInicial * (1f - (k - 0.65f) / 0.35f);
                sr.color = c;
            }
            if (idade >= vida)
            {
                Destroy(gameObject);
            }
        }
    }
}
