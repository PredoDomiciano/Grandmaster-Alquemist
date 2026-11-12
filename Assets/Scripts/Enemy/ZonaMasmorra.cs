using UnityEngine;

// Mancha que fica um tempo no chão e age em quem pisa nela:
//  - Poça grudenta (rastro da Lesma de Cristal): deixa a jogadora lenta;
//  - Lâmina de vento (fúria do Tigre Branco): corta quem encostar;
//  - Brasa e poça de lava (faixa 41-50): queimam quem pisa;
//  - Poça tóxica (cusparada do sapo, chuva da serpente): envenena e soma toxina;
//  - Névoa tóxica (sopro da serpente): só soma toxina, por cima de tudo.
// Some aos poucos no último terço da vida.
public class ZonaMasmorra : MonoBehaviour
{
    private float duracao, tempo, raioX, raioY, lentidao, toxina;
    private int dano, queima, veneno;
    private bool deuDano;
    private SpriteRenderer sr;
    private Color cor;

    public static void PocaGrudenta(Vector2 pos, Sprite sprite, Material material, float duracao, float fatorLentidao)
    {
        var z = Criar("Poca Grudenta", pos, sprite, material, 0, duracao, 0.6f, 0.3f);
        z.lentidao = fatorLentidao;
    }

    public static void LaminaVento(Vector2 pos, Sprite sprite, Material material, float duracao, int dano, Vector2 direcao)
    {
        var z = Criar("Lamina de Vento", pos, sprite, material, 5, duracao, 0.5f, 0.35f);
        z.dano = dano;
        z.sr.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direcao.y, direcao.x) * Mathf.Rad2Deg + 90f);
        OrdenarPelaBase.Ajustar(z.gameObject);
    }

    // Brasa no chão (rastro da salamandra, bola de fogo, estouro do rato) e
    // poça de lava (cuspe do Taotie): queima enquanto a jogadora pisa nela e
    // mais um pouco depois de sair. O raio (em unidades) acompanha o desenho:
    // brasa pequena 0,55 × 0,3; poça de lava do Taotie 0,95 × 0,5.
    public static void Brasa(Vector2 pos, Sprite sprite, Material material, float duracao, int danoPorTique,
        float raioX = 0.55f, float raioY = 0.3f)
    {
        var z = Criar("Brasa", pos, sprite, material, 0, duracao, raioX, raioY);
        z.queima = Mathf.Max(1, danoPorTique);
    }

    // Poça tóxica: envenena quem pisa (VenenoMasmorra) e soma um pouco de
    // toxina. Sem sprite, usa a poça verde da ArteEfeitos (1,75 × 0,8 unidade).
    public static void PocaToxica(Vector2 pos, float duracao, int venenoPorTique, float toxinaPorSegundo = 1f,
        Sprite sprite = null, Material material = null, float raioX = 0.8f, float raioY = 0.38f)
    {
        var z = Criar("Poca Toxica", pos, sprite != null ? sprite : ArteEfeitos.PocaToxica, material, 0, duracao, raioX, raioY);
        z.veneno = Mathf.Max(0, venenoPorTique);
        z.toxina = toxinaPorSegundo;
    }

    // Nuvem de névoa tóxica (a mesma do pântano), por cima de tudo: quem
    // está dentro soma toxina. Raio em unidades (a névoa do bioma tem ~1,6).
    public static void NevoaToxica(Vector2 pos, float duracao, float toxinaPorSegundo, float raio = 1.3f)
    {
        BiomaMasmorra.Enfeite nevoa = BiomaMasmorra.Achar(3, BiomaMasmorra.Tipo.Nevoa);
        var z = Criar("Nevoa Toxica", pos, nevoa != null ? nevoa.sprite : EfeitoMasmorra.DiscoBranco, null, 40, duracao, raio, raio);
        if (nevoa == null) z.sr.color = z.cor = new Color(0.65f, 0.9f, 0.3f, 0.3f);
        z.sr.transform.localScale = Vector3.one * (raio / 1.3f);
        z.toxina = toxinaPorSegundo;
    }

    private static ZonaMasmorra Criar(string nome, Vector2 pos, Sprite sprite, Material material, int ordem,
        float duracao, float raioX, float raioY)
    {
        var go = new GameObject(nome);
        go.transform.position = pos;
        var z = go.AddComponent<ZonaMasmorra>();
        z.sr = new GameObject("Desenho").AddComponent<SpriteRenderer>();
        z.sr.transform.SetParent(go.transform, false);
        z.sr.sprite = sprite;
        z.sr.sortingOrder = ordem;
        if (material != null) z.sr.sharedMaterial = material;
        z.cor = z.sr.color;
        z.duracao = duracao;
        z.raioX = raioX;
        z.raioY = raioY;
        return z;
    }

    private void Update()
    {
        tempo += Time.deltaTime;
        float resta = 1f - tempo / duracao;
        if (resta <= 0f)
        {
            Destroy(gameObject);
            return;
        }
        sr.color = new Color(cor.r, cor.g, cor.b, cor.a * Mathf.Clamp01(resta * 3f));
        if (dano > 0) sr.transform.localScale = Vector3.one * (1f + 0.08f * Mathf.Sin(tempo * 20f));   // a lâmina vibra
        if (queima > 0)
        {
            // A brasa pulsa (fica mais e menos acesa).
            float k = 0.85f + 0.15f * Mathf.Sin(tempo * 7f + transform.position.x);
            sr.color = new Color(cor.r * k, cor.g * k, cor.b * k, sr.color.a);
        }

        Transform jog = ProjetilMasmorra.Jogadora;
        PlayerHealth vida = ProjetilMasmorra.VidaJogadora;
        if (jog == null || vida == null || vida.IsDead) return;
        Vector2 pes = (Vector2)jog.position + new Vector2(0f, -0.9f);   // os pés ficam 1 unidade abaixo do pivô
        Vector2 d = pes - (Vector2)transform.position;
        if ((d.x / raioX) * (d.x / raioX) + (d.y / raioY) * (d.y / raioY) > 1f) return;

        if (lentidao > 0f)
        {
            Player p = jog.GetComponent<Player>();
            if (p != null) p.Lentidao(lentidao, 0.25f);
        }
        if (queima > 0 && resta > 0.15f) QueimaduraMasmorra.Aplicar(queima, 1.5f);
        if (veneno > 0 && resta > 0.15f) VenenoMasmorra.Aplicar(veneno, 1.5f);
        if (toxina > 0f && resta > 0.15f) ToxinaMasmorra.Somar(toxina * Time.deltaTime);
        if (dano > 0 && !deuDano)
        {
            deuDano = true;
            ProjetilMasmorra.Ferir(dano);
        }
    }
}
