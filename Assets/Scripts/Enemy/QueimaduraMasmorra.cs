using UnityEngine;

// Queimadura (brasa e lava da faixa 41-50: salamandra, rato de brasa e
// Taotie): igual ao veneno, tira um pouco de vida a cada meio segundo por
// alguns segundos, com um anel laranja em volta da jogadora a cada tique.
// Queimar de novo renova o tempo e fica com o tique mais forte; não soma
// duas queimaduras. Pode estar queimada e envenenada ao mesmo tempo.
public class QueimaduraMasmorra : MonoBehaviour
{
    private const float Intervalo = 0.5f;
    private static readonly Color CorFogo = new Color(1f, 0.55f, 0.15f, 0.85f);

    private PlayerHealth vida;
    private int porTique;
    private float ate, proximo;

    public static void Aplicar(int danoPorTique, float segundos)
    {
        Transform j = ProjetilMasmorra.Jogadora;
        if (j == null || danoPorTique <= 0) return;
        QueimaduraMasmorra q = j.GetComponent<QueimaduraMasmorra>();
        if (q == null) q = j.gameObject.AddComponent<QueimaduraMasmorra>();
        q.vida = ProjetilMasmorra.VidaJogadora;
        bool ativa = Time.time < q.ate;
        q.porTique = ativa ? Mathf.Max(q.porTique, danoPorTique) : danoPorTique;
        q.ate = Mathf.Max(q.ate, Time.time + segundos);
        if (!ativa) q.proximo = Time.time + Intervalo;
    }

    // Apaga a queimadura (Onda da Escola dos Cinco Elementos).
    public static void Apagar()
    {
        Transform j = ProjetilMasmorra.Jogadora;
        QueimaduraMasmorra q = j != null ? j.GetComponent<QueimaduraMasmorra>() : null;
        if (q != null) q.ate = 0f;
    }

    public static bool Queimando
    {
        get
        {
            Transform j = ProjetilMasmorra.Jogadora;
            QueimaduraMasmorra q = j != null ? j.GetComponent<QueimaduraMasmorra>() : null;
            return q != null && Time.time < q.ate;
        }
    }

    private void Update()
    {
        if (vida == null || vida.IsDead || Time.time >= ate || Time.time < proximo) return;
        proximo = Time.time + Intervalo;
        vida.PerderVida(porTique);   // como o veneno: não trava a jogadora a cada tique
        EfeitoMasmorra.Anel((Vector2)transform.position + new Vector2(0f, -0.4f), CorFogo, 0.5f, 0.3f);
    }
}
