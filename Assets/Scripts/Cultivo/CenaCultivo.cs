using UnityEngine;
using UnityEngine.UI;

// A cena do cultivo por dentro: o corpo em lótus com os meridianos, a flor que o sustenta, o brilho do reino e
// (no rompimento) o portão de trigramas que racha. Usada pelo rompimento, pela janela dele e pelo minijogo do tomo.
// Arte: Docs/Minijogos/gerador/rompimento.js. Medidas em pixels da arte; "centro" conta do canto de baixo à esquerda.
public class CenaCultivo
{
    public const float RaioPortao = 67f;      // borda de dentro do portão: onde a onda de Qi bate
    private const int Rachaduras = 5;

    // Pontos do corpo que acendem, na ordem, em pixels da peça Romp_Corpo (96x92, a partir do canto de cima).
    private static readonly Vector2[] Nos =
    {
        new Vector2(33f, 69f), new Vector2(61f, 69f), new Vector2(14f, 76f), new Vector2(80f, 76f),
        new Vector2(47f, 42f), new Vector2(32f, 37f), new Vector2(62f, 37f), new Vector2(25f, 51f), new Vector2(69f, 51f),
        new Vector2(20f, 64f), new Vector2(74f, 64f), new Vector2(47f, 29f), new Vector2(47f, 17f), new Vector2(47f, 3f),
    };

    private readonly Transform pai;
    private readonly RectTransform palco;      // treme inteiro com os golpes
    private readonly RectTransform flutua;     // corpo e flor sobem e descem com a respiração
    private readonly Image aura, portao, rachadura, luz, meridianos, dantian, flor, florTras, coluna;
    private readonly Image[] pontos = new Image[Nos.Length];
    private readonly Sprite[] giro, quebras, pulsar;
    private readonly Vector2 centro;

    private float tempo, tremor, golpe, quebrou = -1f, progressoVisto;

    public Color Cor;
    public float Progresso;                    // 0 a 1: acende os meridianos e racha o portão
    public bool Apagada;                       // o Qi se dispersou: tudo perde a cor
    public float VelocidadeGiro = 5f;          // quadros por segundo do portão
    public ParticulasUI Graos { get; }
    public Transform CamadaOndas { get; }      // atrás do corpo, na frente do portão

    public CenaCultivo(Transform pai, Vector2 centro, Color cor, bool comPortao)
    {
        this.pai = pai;
        this.centro = centro;
        Cor = cor;

        palco = Camada("Cena", pai);
        aura = Peca("Aura", palco, "Romp_Aura", 0f, 0f);
        if (comPortao)
        {
            giro = ArteMinijogo.Grade("Romp_Portao", 8, 6);
            quebras = ArteMinijogo.Quadros("Romp_Rachaduras", Rachaduras);
            portao = ArteMinijogo.Solta("Portao", palco, giro[0], centro.x, centro.y);
            rachadura = ArteMinijogo.Solta("Rachadura", palco, quebras[0], centro.x, centro.y);
            rachadura.enabled = false;
        }
        CamadaOndas = Camada("Ondas", palco);

        flutua = Camada("Corpo", palco);
        florTras = Peca("Flor tras", flutua, "Romp_Lotus_Tras", 0f, -30f);
        Peca("Corpo", flutua, "Romp_Corpo", 0f, 8f);
        meridianos = Peca("Meridianos", flutua, "Romp_Meridianos", 0f, 8f);
        luz = Peca("Contorno", flutua, "Romp_Corpo_Luz", 0f, 8f);
        for (int i = 0; i < Nos.Length; i++)
        {
            pontos[i] = Peca("No " + (i + 1), flutua, "Romp_No", Nos[i].x - 47.5f, 53.5f - Nos[i].y);
            ArteMinijogo.Alfa(pontos[i], 0f);
        }
        pulsar = ArteMinijogo.Quadros("Romp_Dantian", 3);
        dantian = ArteMinijogo.Solta("Dantian", flutua, pulsar[0], centro.x - 0.5f, centro.y - 4.5f);
        flor = Peca("Flor", flutua, "Romp_Lotus_Frente", 0f, -32f);

        Graos = new ParticulasUI(Camada("Graos", palco));
        coluna = ArteMinijogo.Solta("Coluna", palco, ArteMinijogo.S("Romp_Coluna"), centro.x, 135f);
        coluna.enabled = false;
        Atualizar(0f);
    }

    private Image Peca(string nome, Transform onde, string peca, float dx, float dy) =>
        ArteMinijogo.Solta(nome, onde, ArteMinijogo.S(peca), centro.x + dx, centro.y + dy);

    // Grupo do tamanho do pai, para as medidas continuarem contando do mesmo canto.
    private static RectTransform Camada(string nome, Transform onde)
    {
        var rt = new GameObject(nome, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(onde, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return rt;
    }

    // Um golpe certo: clarão, tremida e lascas saindo do portão.
    public void Golpe(float forca)
    {
        golpe = Mathf.Max(golpe, forca);
        tremor = Mathf.Max(tremor, forca * 2.4f);
        if (portao == null) return;
        int n = Mathf.RoundToInt(3f + forca * 5f);
        for (int i = 0; i < n; i++) Caco(Random.Range(30f, 70f), 0.8f);
    }

    public void Tremer(float pixels) => tremor = Mathf.Max(tremor, pixels);

    // O portão cai: some em cacos e a coluna de luz sobe.
    public void Quebrar()
    {
        quebrou = 0f;
        Progresso = 1f;
        golpe = 1.6f;
        tremor = 5f;
        if (portao != null) { portao.enabled = false; rachadura.enabled = false; }
        for (int i = 0; i < 64; i++) Caco(Random.Range(50f, 170f), Random.Range(1.2f, 2f));
        coluna.enabled = true;
    }

    private void Caco(float velocidade, float vida)
    {
        Vector2 d = Random.insideUnitCircle.normalized;
        Sprite s = ArteMinijogo.S("Romp_Caco_" + Random.Range(0, 3));
        Graos.Soltar(s, centro + d * (RaioPortao + 10f), d * velocidade + new Vector2(0f, 20f), vida, 120f, 1f, Color.Lerp(Cor, Color.white, Random.value * 0.6f));
    }

    public void Atualizar(float dt)
    {
        tempo += dt;
        golpe = Mathf.MoveTowards(golpe, 0f, dt * 3.2f);
        tremor = Mathf.MoveTowards(tremor, 0f, dt * 9f);
        progressoVisto = Mathf.MoveTowards(progressoVisto, Progresso, dt * 0.9f);

        Vector2 sacode = tremor > 0.4f ? new Vector2(Mathf.Round(Random.Range(-tremor, tremor)), Mathf.Round(Random.Range(-tremor, tremor))) : Vector2.zero;
        palco.anchoredPosition = sacode * ArteMinijogo.E;
        flutua.anchoredPosition = new Vector2(0f, Mathf.Round(1.5f * Mathf.Sin(tempo * 1.7f))) * ArteMinijogo.E;

        Color viva = Apagada ? Color.Lerp(Cor, new Color(0.35f, 0.33f, 0.4f), 0.75f) : Cor;
        Color clara = Color.Lerp(viva, Color.white, 0.45f + 0.4f * Mathf.Clamp01(golpe));
        float pulso = 0.5f + 0.5f * Mathf.Sin(tempo * 2.4f);

        aura.color = Com(viva, Apagada ? 0.25f : 0.5f + 0.15f * pulso + 0.35f * Mathf.Clamp01(golpe) + 0.2f * progressoVisto);
        luz.color = Com(clara, Apagada ? 0.35f : 0.6f + 0.4f * progressoVisto);
        meridianos.color = Com(clara, Apagada ? 0.12f : 0.14f + 0.86f * progressoVisto);
        dantian.sprite = pulsar[Mathf.Clamp(Mathf.RoundToInt(pulso + golpe * 2f + (progressoVisto > 0.6f ? 0.6f : 0f)), 0, 2)];
        dantian.color = Com(clara, Apagada ? 0.4f : 1f);
        Color petala = Apagada ? new Color(0.5f, 0.45f, 0.5f) : Color.Lerp(new Color(1f, 0.76f, 0.86f), Color.white, golpe * 0.4f);
        flor.color = florTras.color = petala;

        for (int i = 0; i < pontos.Length; i++)
        {
            float acende = Mathf.Clamp01(progressoVisto * pontos.Length - i);
            pontos[i].color = Com(Color.Lerp(viva, Color.white, 0.6f + 0.4f * Mathf.Sin(tempo * 5f + i)), Apagada ? acende * 0.2f : acende);
        }

        if (portao != null && quebrou < 0f)
        {
            portao.sprite = giro[(int)(tempo * VelocidadeGiro) % giro.Length];
            portao.color = Color.Lerp(viva, Color.white, golpe * 0.5f);
            int fase = Mathf.FloorToInt(Progresso * (Rachaduras + 0.99f));
            rachadura.enabled = fase > 0;
            if (fase > 0) rachadura.sprite = quebras[Mathf.Min(fase, Rachaduras) - 1];
            rachadura.color = Com(Color.Lerp(clara, Color.white, 0.5f), 0.75f + 0.25f * pulso);
        }
        if (quebrou >= 0f)
        {
            quebrou += dt;
            float abre = Mathf.Clamp01(quebrou / 0.3f), some = Mathf.Clamp01((quebrou - 1.3f) / 0.8f);
            coluna.rectTransform.localScale = new Vector3(0.2f + 0.8f * ArteMinijogo.Salto(abre), 1f, 1f);
            coluna.color = Com(Color.Lerp(Cor, Color.white, 0.5f), 0.9f * abre * (1f - some));
            if (Random.value < dt * 40f)
                Graos.Soltar(ArteMinijogo.S("Faisca"), centro + new Vector2(Random.Range(-30f, 30f), Random.Range(-50f, 0f)), new Vector2(0f, Random.Range(40f, 110f)), 1.1f, 0f, 1f, clara);
        }
        Graos.Atualizar(dt);
    }

    private static Color Com(Color c, float a) => new Color(c.r, c.g, c.b, Mathf.Clamp01(a));
}
