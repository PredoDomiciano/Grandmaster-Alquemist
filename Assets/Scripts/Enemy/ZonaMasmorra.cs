using UnityEngine;

// Mancha que fica um tempo no chão e age em quem pisa nela:
//  - Poça grudenta (rastro da Lesma de Cristal): deixa a jogadora lenta;
//  - Lâmina de vento (fúria do Tigre Branco): corta quem encostar.
// Some aos poucos no último terço da vida.
public class ZonaMasmorra : MonoBehaviour
{
    private float duracao, tempo, raioX, raioY, lentidao;
    private int dano;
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
        if (dano > 0 && !deuDano)
        {
            deuDano = true;
            ProjetilMasmorra.Ferir(dano);
        }
    }
}
