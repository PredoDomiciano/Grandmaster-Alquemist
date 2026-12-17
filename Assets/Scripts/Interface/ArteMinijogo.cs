using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Peças de pixel art dos minijogos (pesca e alquimia), em Resources/Minijogos, gravadas por
// "node Docs/Minijogos/gerador/minijogos.js --assets". Usa a mesma régua do menu novo
// (ArteMenu: 1 pixel da arte = 4 unidades do Canvas de 1920x1080).
// Animações são tiras horizontais: Quadros("Alq_Fogo_1", 4) corta a tira em 4.
public static class ArteMinijogo
{
    public const float E = ArteMenu.E;

    private static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
    private static readonly Dictionary<string, Sprite[]> tiras = new Dictionary<string, Sprite[]>();

    public static Sprite S(string nome)
    {
        if (cache.TryGetValue(nome, out Sprite s) && s != null) return s;
        s = Resources.Load<Sprite>("Minijogos/" + nome);
        if (s == null) Debug.LogWarning("[Minijogos] Falta a peça " + nome + " em Resources/Minijogos (rode node Docs/Minijogos/gerador/minijogos.js --assets).");
        cache[nome] = s;
        return s;
    }

    public static Sprite[] Quadros(string nome, int n)
    {
        if (tiras.TryGetValue(nome, out Sprite[] q) && q.Length == n && q[0] != null) return q;
        q = new Sprite[n];
        Sprite tira = S(nome);
        if (tira != null)
        {
            Texture2D t = tira.texture;
            int larg = t.width / n;
            for (int i = 0; i < n; i++)
                q[i] = Sprite.Create(t, new Rect(i * larg, 0, larg, t.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }
        tiras[nome] = q;
        return q;
    }

    // Animação comprida guardada em linhas e colunas (a primeira linha é a de cima).
    public static Sprite[] Grade(string nome, int colunas, int linhas)
    {
        if (tiras.TryGetValue(nome, out Sprite[] q) && q.Length == colunas * linhas && q[0] != null) return q;
        q = new Sprite[colunas * linhas];
        Sprite folha = S(nome);
        if (folha != null)
        {
            Texture2D t = folha.texture;
            int larg = t.width / colunas, alto = t.height / linhas;
            for (int i = 0; i < q.Length; i++)
                q[i] = Sprite.Create(t, new Rect(i % colunas * larg, t.height - (i / colunas + 1) * alto, larg, alto), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }
        tiras[nome] = q;
        return q;
    }

    // Peça parada com o canto de cima à esquerda em (x, y), como no ArteMenu.
    public static Image Imagem(string nome, Transform pai, Sprite s, float x, float y)
    {
        Image img = Nova(nome, pai, s);
        ArteMenu.Por(img.rectTransform, x, y, s != null ? s.rect.width : 8f, s != null ? s.rect.height : 8f);
        return img;
    }

    // Peça que se mexe: posição pelo meio dela, contada do canto de BAIXO à esquerda do pai (y para cima).
    public static Image Solta(string nome, Transform pai, Sprite s, float x, float y)
    {
        Image img = Nova(nome, pai, s);
        RectTransform rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = Vector2.zero;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = s != null ? s.rect.size * E : new Vector2(8f, 8f) * E;
        rt.anchoredPosition = new Vector2(x, y) * E;
        return img;
    }

    private static Image Nova(string nome, Transform pai, Sprite s)
    {
        var img = new GameObject(nome, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        img.transform.SetParent(pai, false);
        img.sprite = s;
        img.raycastTarget = false;
        if (s == null) img.color = new Color(0f, 0f, 0f, 0f);   // sem a peça: nada na tela em vez de um quadrado branco
        return img;
    }

    // Área recortada (o que passar da borda some), com o canto de cima à esquerda em (x, y).
    public static RectTransform Janela(string nome, Transform pai, float x, float y, float w, float h)
    {
        var rt = new GameObject(nome, typeof(RectTransform), typeof(RectMask2D)).GetComponent<RectTransform>();
        rt.SetParent(pai, false);
        ArteMenu.Por(rt, x, y, w, h);
        return rt;
    }

    // O texto do menu novo, sempre em negrito (a fonte fina some em cima da madeira).
    public static TextMeshProUGUI Texto(string nome, Transform pai, string texto, float x, float y, float w, float h,
        float tamanho, Color cor, TextAlignmentOptions alinhar = TextAlignmentOptions.Center, bool contorno = true, Color? corContorno = null)
    {
        TextMeshProUGUI t = ArteMenu.Texto(nome, pai, texto, x, y, w, h, tamanho, cor, alinhar, contorno, corContorno);
        if (!t.font.name.Contains("Bold")) t.fontStyle = FontStyles.Bold;
        return t;
    }

    public static void Alfa(Graphic g, float a)
    {
        Color c = g.color;
        c.a = a;
        g.color = c;
    }

    // Botão clicado fica "escolhido" e o Espaço (que o minijogo usa) poderia apertá-lo de novo: solta sempre.
    public static void SoltarFoco()
    {
        if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null)
            EventSystem.current.SetSelectedGameObject(null);
    }

    // Passa a crescer a partir do meio, sem sair do lugar (o ArteMenu.Por prende pelo canto).
    public static void PeloMeio(RectTransform rt)
    {
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition += new Vector2(rt.sizeDelta.x * 0.5f, -rt.sizeDelta.y * 0.5f);
    }

    // Tamanho que passa um pouco do ponto e volta (para algo "saltar" na tela). t de 0 a 1.
    public static float Salto(float t)
    {
        t = Mathf.Clamp01(t) - 1f;
        return 1f + 2.7f * t * t * t + 1.7f * t * t;
    }
}

// Partículas de interface (bolhas, vapor, faíscas, gotas). Contam o tempo real, porque os minijogos
// pausam o jogo. Posição e velocidade em pixels da arte, a partir do canto de baixo à esquerda do pai.
public class ParticulasUI
{
    private class Grao
    {
        public Image img;
        public Vector2 pos, vel;
        public float gravidade, vida, total, alfa, balanco, fase, cresce;
    }

    private readonly Transform pai;
    private readonly List<Grao> graos = new List<Grao>();
    private readonly Stack<Image> guardadas = new Stack<Image>();

    public ParticulasUI(Transform pai) { this.pai = pai; }

    public void Soltar(Sprite s, Vector2 pos, Vector2 vel, float vida, float gravidade = 0f, float alfa = 1f, Color? cor = null, float balanco = 0f, float cresce = 0f)
    {
        if (s == null || graos.Count > 90) return;
        Image img;
        if (guardadas.Count > 0)
        {
            img = guardadas.Pop();
            img.gameObject.SetActive(true);
            img.sprite = s;
            img.rectTransform.sizeDelta = s.rect.size * ArteMinijogo.E;
            img.transform.SetAsLastSibling();
        }
        else img = ArteMinijogo.Solta("Grao", pai, s, pos.x, pos.y);
        img.transform.localScale = Vector3.one;
        img.color = cor ?? Color.white;
        graos.Add(new Grao { img = img, pos = pos, vel = vel, gravidade = gravidade, vida = vida, total = vida, alfa = alfa, balanco = balanco, fase = Random.value * 6.28f, cresce = cresce });
        Pintar(graos[graos.Count - 1]);
    }

    public void Atualizar(float dt)
    {
        for (int i = graos.Count - 1; i >= 0; i--)
        {
            Grao g = graos[i];
            g.vida -= dt;
            if (g.vida <= 0f)
            {
                g.img.gameObject.SetActive(false);
                guardadas.Push(g.img);
                graos.RemoveAt(i);
                continue;
            }
            g.vel.y -= g.gravidade * dt;
            g.pos += g.vel * dt;
            Pintar(g);
        }
    }

    private static void Pintar(Grao g)
    {
        float idade = g.total - g.vida;
        // inteiro em pixels da arte, para o desenho não tremer fora da grade
        Vector2 p = g.pos + new Vector2(g.balanco * Mathf.Sin(idade * 3f + g.fase), 0f);
        g.img.rectTransform.anchoredPosition = new Vector2(Mathf.Round(p.x * 2f) / 2f, Mathf.Round(p.y * 2f) / 2f) * ArteMinijogo.E;
        if (g.cresce != 0f) g.img.transform.localScale = Vector3.one * (1f + g.cresce * idade / g.total);
        ArteMinijogo.Alfa(g.img, g.alfa * Mathf.Clamp01(g.vida / g.total * 2.2f));
    }
}
