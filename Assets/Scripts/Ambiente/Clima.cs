using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Dias de chuva. Cada dia sorteia (pela semente guardada no save) se chove:
// mais ou menos 1 dia em 4, nunca nos dois primeiros dias do jogo. Com chuva:
//  - nas cenas ao ar livre (fazenda, vila, floresta, pedreira) cai chuva na
//    tela, com respingos no chão, e a luz fica cinza-azulada (TimeManager);
//    dentro das casas (interiores, longe do mapa) e na masmorra não chove;
//  - a terra arada da fazenda amanhece molhada: não precisa regar;
//  - os peixes mordem mais rápido (Pescaria) e os moradores comentam (FalasContexto);
//  - o tutorial explica tudo isso no primeiro dia de chuva.
// F10 → "Clima" força chuva ou sol no dia de hoje (teste e apresentação).
// A chuva é desenhada numa tela por baixo da HUD (sem arte nova no projeto).
public class Clima : MonoBehaviour
{
    public const int ChancePorCento = 25;
    private const int MaxGotas = 170, MaxRespingos = 48;
    private static readonly string[] CenasAoArLivre = { "MainFarm", "MainVillage", "Floresta", "Mines", "MontanhaFerro", "LagoLuaAzul" };

    private static Clima instancia;

    // 0 a 1: sobe e desce devagar quando a chuva começa, para ou a jogadora entra em casa.
    public static float Intensidade { get; private set; }

    public static bool ChoveHoje => ChoveNoDia(EstadoMundo.DiaAtual);

    // Está chovendo onde a jogadora está agora?
    public static bool Chovendo => ChoveHoje && AoArLivre();

    public static Color TintaLuz => Color.Lerp(Color.white, new Color(0.68f, 0.74f, 0.88f, 1f), Intensidade);

    public static bool ChoveNoDia(int dia)
    {
        DadosJogo d = EstadoMundo.Atual;
        if (d != null && dia > 0 && d.diaClimaForcado == dia) return d.climaForcadoChuva;
        if (dia <= 2) return false;
        // Mistura de bits (dia + semente): o mesmo dia sempre dá o mesmo clima.
        uint x = (uint)dia * 0x9E3779B1u ^ (uint)Semente();
        x ^= x >> 16; x *= 0x7FEB352Du; x ^= x >> 15; x *= 0x846CA68Bu; x ^= x >> 16;
        return x % 100u < ChancePorCento;
    }

    private static int Semente()
    {
        DadosJogo d = EstadoMundo.Atual;
        if (d == null) return 977;
        if (d.sementeClima == 0) d.sementeClima = Random.Range(1, int.MaxValue);
        return d.sementeClima;
    }

    // F10: chuva ou sol no dia de hoje.
    public static void Forcar(bool chuva)
    {
        DadosJogo d = EstadoMundo.Atual;
        if (d == null) return;
        d.diaClimaForcado = EstadoMundo.DiaAtual;
        d.climaForcadoChuva = chuva;
        if (chuva) RegarFazenda();
    }

    // Ao ar livre: cena de fora e câmera fora dos interiores (que ficam em
    // coordenadas distantes, como a casa em (300,300) e a loja em (400,300)).
    public static bool AoArLivre()
    {
        string cena = SceneManager.GetActiveScene().name;
        if (System.Array.IndexOf(CenasAoArLivre, cena) < 0) return false;
        Camera cam = Camera.main;
        if (cam == null) return true;
        Vector3 p = cam.transform.position;
        return !(p.x > 200f && p.y > 200f);
    }

    private static void RegarFazenda()
    {
        FarmManager fazenda = FindAnyObjectByType<FarmManager>();
        if (fazenda != null && fazenda.gameObject.scene.name == "MainFarm") fazenda.RegarTudoPelaChuva();
    }

    // ------------------------------------------------------------------

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Criar()
    {
        if (instancia != null) return;
        Canvas canvas = TemaUI.CriarCanvas("~Chuva", -20);   // por baixo de toda a interface
        Object.Destroy(canvas.GetComponent<GraphicRaycaster>());   // a chuva não pega cliques
        instancia = canvas.gameObject.AddComponent<Clima>();
        DontDestroyOnLoad(canvas.gameObject);

        // Toda manhã (depois de a terra secar), a chuva molha de novo.
        FarmManager.OnAmanheceu += fazenda =>
        {
            if (ChoveHoje && fazenda != null && fazenda.gameObject.scene.name == "MainFarm") fazenda.RegarTudoPelaChuva();
        };
        SceneManager.sceneLoaded += (cena, modo) => instancia?.AoCarregarCena(cena);
    }

    private struct Gota
    {
        public RectTransform rt;
        public Image img;
        public Vector2 pos;
        public float velocidade, chao;
    }

    private struct Respingo
    {
        public RectTransform rt;
        public Image img;
        public float vida;
    }

    private RectTransform area;
    private Image tinta;
    private Gota[] gotas;
    private Respingo[] respingos;
    private int proximoRespingo;
    private float ultimaIntensidadeLuz = -1f;
    private Vector3 ultimaCamera;
    private bool temCamera;

    private static readonly Vector2 Vento = new Vector2(-240f, 0f);

    private void Awake()
    {
        area = (RectTransform)transform;
        Sprite gota = CriarSpriteGota(), respingo = CriarSpriteRespingo();

        tinta = TemaUI.CriarImagem("Tinta", transform, null, new Color(0.16f, 0.2f, 0.3f, 0f), Vector2.zero, false);
        TemaUI.Esticar((RectTransform)tinta.transform);
        tinta.raycastTarget = false;

        respingos = new Respingo[MaxRespingos];
        for (int i = 0; i < MaxRespingos; i++)
        {
            Image img = TemaUI.CriarImagem("Respingo", transform, respingo, new Color(0.82f, 0.88f, 1f, 0f), new Vector2(30f, 15f), false);
            img.raycastTarget = false;
            respingos[i] = new Respingo { rt = (RectTransform)img.transform, img = img, vida = 0f };
        }

        gotas = new Gota[MaxGotas];
        for (int i = 0; i < MaxGotas; i++)
        {
            Image img = TemaUI.CriarImagem("Gota", transform, gota, new Color(0.8f, 0.86f, 1f, 0f), new Vector2(4f, 38f), false);
            img.raycastTarget = false;
            gotas[i] = new Gota { rt = (RectTransform)img.transform, img = img };
            Sortear(ref gotas[i], true);
        }
        Intensidade = Chovendo ? 1f : 0f;
    }

    // Ao trocar de cena a chuva já começa no ponto certo (sem ir sumindo/aparecendo).
    private void AoCarregarCena(Scene cena)
    {
        Intensidade = Chovendo ? 1f : 0f;
        ultimaIntensidadeLuz = -1f;
        temCamera = false;
        if (cena.name == "MainFarm") StartCoroutine(RegarDepoisDeCarregar());
    }

    // Espera o EstadoMundo devolver a terra arada da fazenda e então molha tudo.
    private IEnumerator RegarDepoisDeCarregar()
    {
        yield return null;
        yield return new WaitForSecondsRealtime(0.3f);
        if (ChoveHoje) RegarFazenda();
    }

    private void Sortear(ref Gota g, bool emQualquerAltura)
    {
        Rect r = area.rect;
        g.velocidade = Random.Range(1150f, 1550f);
        g.chao = Random.Range(r.yMin, r.yMax * 0.9f);   // onde ela bate no chão (vista de cima)
        float y = emQualquerAltura ? Random.Range(g.chao, r.yMax + 60f) : r.yMax + Random.Range(20f, 160f);
        g.pos = new Vector2(Random.Range(r.xMin, r.xMax + 300f), y);
        g.rt.anchoredPosition = g.pos;
        float angulo = Mathf.Atan2(Vento.x, g.velocidade) * Mathf.Rad2Deg;
        g.rt.localEulerAngles = new Vector3(0f, 0f, angulo);
        g.rt.localScale = Vector3.one * Random.Range(0.75f, 1.15f);
    }

    private void Respingar(Vector2 onde)
    {
        int i = proximoRespingo;
        proximoRespingo = (i + 1) % respingos.Length;
        respingos[i].vida = 1f;
        respingos[i].rt.anchoredPosition = onde;
    }

    private void Update()
    {
        float alvo = Chovendo ? 1f : 0f;
        Intensidade = Mathf.MoveTowards(Intensidade, alvo, Time.unscaledDeltaTime / 2.5f);

        if (Mathf.Abs(Intensidade - ultimaIntensidadeLuz) > 0.02f || (Intensidade == 0f && ultimaIntensidadeLuz != 0f))
        {
            ultimaIntensidadeLuz = Intensidade;
            if (TimeManager.Instance != null) TimeManager.Instance.AtualizarLuzAgora();
        }

        bool visivel = Intensidade > 0.001f;
        tinta.enabled = visivel;
        if (!visivel)
        {
            for (int i = 0; i < gotas.Length; i++) gotas[i].img.enabled = false;
            for (int i = 0; i < respingos.Length; i++) respingos[i].img.enabled = false;
            return;
        }
        tinta.color = new Color(0.16f, 0.2f, 0.3f, 0.17f * Intensidade);

        float dt = Time.deltaTime;   // pausado (tutorial, menu): a chuva congela junto
        Vector2 desvio = DesvioDaCamera();
        Rect r = area.rect;
        int ativas = Mathf.RoundToInt(MaxGotas * Intensidade);
        for (int i = 0; i < gotas.Length; i++)
        {
            Gota g = gotas[i];
            g.img.enabled = i < ativas;
            // a gota cai num ponto do chão: quando a câmera anda, ela fica para trás junto com o chão
            g.pos += desvio;
            g.chao += desvio.y;
            if (g.pos.x < r.xMin - 150f) g.pos.x += r.width + 450f;
            else if (g.pos.x > r.xMax + 300f) g.pos.x -= r.width + 450f;
            if (g.chao < r.yMin - 40f || g.chao > r.yMax) Sortear(ref g, true);
            if (i >= ativas) { gotas[i] = g; continue; }
            g.pos += new Vector2(Vento.x, -g.velocidade) * dt;
            if (g.pos.y <= g.chao)
            {
                Respingar(new Vector2(g.pos.x, g.chao));
                Sortear(ref g, false);
            }
            g.rt.anchoredPosition = g.pos;
            g.img.color = new Color(0.8f, 0.86f, 1f, 0.42f * Intensidade);
            gotas[i] = g;
        }

        for (int i = 0; i < respingos.Length; i++)
        {
            Respingo rs = respingos[i];
            rs.vida = Mathf.Max(0f, rs.vida - dt / 0.32f);
            rs.img.enabled = rs.vida > 0f;
            if (rs.vida > 0f)
            {
                float t = 1f - rs.vida;
                rs.rt.anchoredPosition += desvio;   // o respingo fica no lugar do chão onde caiu
                rs.rt.localScale = Vector3.one * (0.45f + 0.9f * t);
                rs.img.color = new Color(0.82f, 0.88f, 1f, 0.55f * rs.vida * Intensidade);
            }
            respingos[i] = rs;
        }
    }

    // A chuva é desenhada na tela; sem isto, pingos e respingos ficavam parados na tela enquanto
    // o chão passava por baixo, e parecia que a chuva seguia a jogadora. Devolve quanto (em
    // unidades da tela da chuva) o mundo andou desde o último quadro: o contrário do que a câmera andou.
    private Vector2 DesvioDaCamera()
    {
        Camera cam = Camera.main;
        if (cam == null) { temCamera = false; return Vector2.zero; }
        Vector3 agora = cam.transform.position;
        if (!temCamera) { ultimaCamera = agora; temCamera = true; return Vector2.zero; }
        Vector3 andou = agora - ultimaCamera;
        ultimaCamera = agora;
        if (andou.sqrMagnitude > 9f) return Vector2.zero;   // porta ou teleporte: não arrasta a chuva
        float porUnidade = area.rect.height / (2f * Mathf.Max(0.01f, cam.orthographicSize));
        return -(Vector2)andou * porUnidade;
    }

    // Risco de chuva: 2×12 px, mais forte embaixo (a ponta da gota).
    private static Sprite CriarSpriteGota()
    {
        var tex = new Texture2D(2, 12, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < 12; y++)
        {
            float a = Mathf.Lerp(1f, 0.15f, y / 11f);
            tex.SetPixel(0, y, new Color(1f, 1f, 1f, a));
            tex.SetPixel(1, y, new Color(1f, 1f, 1f, a * 0.55f));
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 2, 12), new Vector2(0.5f, 0f), 1f);
    }

    // Respingo: anel achatado de 12×6 px (o chão visto de cima).
    private static Sprite CriarSpriteRespingo()
    {
        const int L = 12, A = 6;
        var tex = new Texture2D(L, A, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < A; y++)
        {
            for (int x = 0; x < L; x++)
            {
                float dx = (x + 0.5f - L / 2f) / (L / 2f), dy = (y + 0.5f - A / 2f) / (A / 2f);
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = d > 0.62f && d <= 1f ? 1f : 0f;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, L, A), new Vector2(0.5f, 0.5f), 1f);
    }
}
