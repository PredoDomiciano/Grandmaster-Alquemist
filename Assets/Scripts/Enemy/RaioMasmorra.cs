using System.Collections;
using UnityEngine;

// Raios (Pardal do Trovão, Qilin, Dragão Azul — andares 81+):
//  - Cair: marca o chão (aviso), um raio desce do céu na marca, pisca e
//    estoura num anel. Quem estiver na marca leva o dano e um choque
//    (fica tonta um instante).
//  - Corrente: fio elétrico entre dois pontos que se mexem (dois pardais),
//    estalando em ziguezague. Cruzar ou encostar nele dá choque.
//   RaioMasmorra.Cair(PosicaoJogador, 0.8f, dano);
//   RaioMasmorra.Corrente(this.transform, outroPardal, 3f, dano / 2);
public class RaioMasmorra : MonoBehaviour
{
    private const int Pedacos = 8;
    private const float RecargaChoque = 0.8f;
    public static readonly Color CorRaio = new Color(0.6f, 0.85f, 1f);
    private static readonly Color CorAviso = new Color(0.55f, 0.75f, 1f);

    private static float ultimoChoque = -99f;

    // ---------------------------------------------------------------- Cair

    public static void Cair(Vector2 pos, float aviso, int dano, float raio = 0.8f, float tontura = 0.3f)
    {
        var go = new GameObject("Raio");
        go.transform.position = pos;
        go.AddComponent<RaioMasmorra>().StartCoroutine(Descer(go, pos, aviso, dano, raio, tontura));
    }

    private static IEnumerator Descer(GameObject go, Vector2 pos, float aviso, int dano, float raio, float tontura)
    {
        EfeitoMasmorra.Marca(pos, CorAviso, raio, aviso);
        yield return new WaitForSeconds(aviso);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 45;   // por cima de tudo (vem do céu)
        Sprite[] quadros = ArteEfeitos.Raio;
        EfeitoMasmorra.Anel(pos, new Color(0.85f, 0.95f, 1f, 0.95f), raio * 1.2f, 0.3f);
        if (PesDentro(pos, raio)) Choque(dano, tontura);

        for (float t = 0f; t < 0.22f; t += Time.deltaTime)
        {
            sr.sprite = quadros[Mathf.FloorToInt(t / 0.05f) % quadros.Length];
            sr.color = new Color(1f, 1f, 1f, 1f - t / 0.3f);
            yield return null;
        }
        Destroy(go);
    }

    // Dano + choque. O choque tem uma folga própria de 0,8 s, para a
    // corrente não deixar a jogadora travada e levando dano sem parar.
    public static void Choque(int dano, float tontura)
    {
        Transform j = ProjetilMasmorra.Jogadora;
        if (j == null) return;
        if (Time.time - ultimoChoque < RecargaChoque) return;
        ultimoChoque = Time.time;
        if (dano > 0) ProjetilMasmorra.Ferir(dano);
        Player p = j.GetComponent<Player>();
        if (p != null && tontura > 0f) p.Atordoar(tontura);
        EfeitoMasmorra.Anel((Vector2)j.position, new Color(1f, 1f, 0.6f, 0.9f), 0.6f, 0.2f);
    }

    private static bool PesDentro(Vector2 centro, float raio)
    {
        Transform j = ProjetilMasmorra.Jogadora;
        if (j == null) return false;
        Vector2 pes = (Vector2)j.position + new Vector2(0f, -0.9f);
        return Vector2.Distance(pes, centro) <= raio;
    }

    // ------------------------------------------------------------ Corrente

    private Transform a, b;
    private Vector2 desvioA, desvioB;
    private float ate, proximoDesenho;
    private int danoCorrente;
    private SpriteRenderer[] pedacos;

    public static RaioMasmorra Corrente(Transform a, Transform b, float segundos, int dano,
        Vector2 desvioA = default, Vector2 desvioB = default)
    {
        if (a == null || b == null) return null;
        var go = new GameObject("Corrente Eletrica");
        var r = go.AddComponent<RaioMasmorra>();
        r.a = a;
        r.b = b;
        r.desvioA = desvioA;
        r.desvioB = desvioB;
        r.ate = Time.time + segundos;
        r.danoCorrente = dano;
        r.pedacos = new SpriteRenderer[Pedacos];
        for (int i = 0; i < Pedacos; i++)
        {
            r.pedacos[i] = new GameObject("Pedaco").AddComponent<SpriteRenderer>();
            r.pedacos[i].transform.SetParent(go.transform, false);
            r.pedacos[i].sprite = ArteCultivo.Branco;
            r.pedacos[i].sortingOrder = 25;
        }
        return r;
    }

    public void Parar()
    {
        if (this != null) Destroy(gameObject);
    }

    private void Update()
    {
        if (pedacos == null) return;   // é um raio caindo (corrotina)
        if (a == null || b == null || Time.time >= ate)
        {
            Destroy(gameObject);
            return;
        }

        Vector2 de = (Vector2)a.position + desvioA, para = (Vector2)b.position + desvioB;

        // Redesenha o ziguezague 15 vezes por segundo (estala).
        if (Time.time >= proximoDesenho)
        {
            proximoDesenho = Time.time + 0.066f;
            Vector2 normal = Vector2.Perpendicular((para - de).normalized);
            Vector2 anterior = de;
            for (int i = 0; i < Pedacos; i++)
            {
                float t = (i + 1) / (float)Pedacos;
                Vector2 p = Vector2.Lerp(de, para, t);
                if (i < Pedacos - 1) p += normal * Random.Range(-0.18f, 0.18f);
                Vector2 v = p - anterior;
                Transform tr = pedacos[i].transform;
                tr.position = (anterior + p) * 0.5f;
                tr.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg);
                tr.localScale = new Vector3(v.magnitude / 0.25f + 0.2f, Random.value < 0.3f ? 0.75f : 0.5f, 1f);   // 2 a 3 px
                pedacos[i].color = Random.value < 0.25f ? Color.white : CorRaio;
                anterior = p;
            }
        }

        // Fio encostando em qualquer parte dela (pés, pernas ou peito) = choque.
        Transform j = ProjetilMasmorra.Jogadora;
        if (j == null) return;
        for (float y = -0.9f; y <= 0.01f; y += 0.3f)
        {
            if (DistanciaAoSegmento((Vector2)j.position + new Vector2(0f, y), de, para) < 0.3f)
            {
                Choque(danoCorrente, 0.25f);
                break;
            }
        }
    }

    private static float DistanciaAoSegmento(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float t = ab.sqrMagnitude < 0.0001f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
        return Vector2.Distance(p, a + ab * t);
    }
}
