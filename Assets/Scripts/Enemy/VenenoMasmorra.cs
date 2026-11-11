using UnityEngine;

// Veneno leve (ferroada da vespa, mordida da serpente da tartaruga): tira um
// pouco de vida a cada meio segundo por alguns segundos, com uma bolha verde
// em volta da jogadora a cada tique. Envenenar de novo renova o tempo e fica
// com o tique mais forte; não soma dois venenos.
public class VenenoMasmorra : MonoBehaviour
{
    private const float Intervalo = 0.5f;
    private static readonly Color CorVeneno = new Color(0.55f, 1f, 0.35f, 0.85f);

    private PlayerHealth vida;
    private int porTique;
    private float ate, proximo;

    public static void Aplicar(int danoPorTique, float segundos)
    {
        Transform j = ProjetilMasmorra.Jogadora;
        if (j == null || danoPorTique <= 0) return;
        VenenoMasmorra v = j.GetComponent<VenenoMasmorra>();
        if (v == null) v = j.gameObject.AddComponent<VenenoMasmorra>();
        v.vida = ProjetilMasmorra.VidaJogadora;
        bool ativo = Time.time < v.ate;
        v.porTique = ativo ? Mathf.Max(v.porTique, danoPorTique) : danoPorTique;
        v.ate = Mathf.Max(v.ate, Time.time + segundos);
        if (!ativo) v.proximo = Time.time + Intervalo;
    }

    public static bool Envenenada
    {
        get
        {
            Transform j = ProjetilMasmorra.Jogadora;
            VenenoMasmorra v = j != null ? j.GetComponent<VenenoMasmorra>() : null;
            return v != null && Time.time < v.ate;
        }
    }

    private void Update()
    {
        if (vida == null || vida.IsDead || Time.time >= ate || Time.time < proximo) return;
        proximo = Time.time + Intervalo;
        vida.PerderVida(porTique);   // não trava a jogadora a cada tique; fora da folga do ProjetilMasmorra
        EfeitoMasmorra.Anel((Vector2)transform.position + new Vector2(0f, -0.2f), CorVeneno, 0.55f, 0.35f);
    }
}
