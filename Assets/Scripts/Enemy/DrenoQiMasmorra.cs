using System;
using UnityEngine;

// Dreno de Qi (Fogo-fátuo, andares 71+): um fio de luz liga o bicho à
// jogadora e suga o Qi de uso dela (a barra azul, a mesma da espada voadora)
// aos pouquinhos. Quem chama recebe quanto foi sugado em "aoSugar" (o
// fogo-fátuo fica mais forte com isso). O fio arrebenta se ela se afastar
// além do alcance, se o bicho morrer ou no fim do tempo.
//   DrenoQiMasmorra.Sugar(transform, new Vector2(0f, 0.6f), 12, 3f, 6f, n => poder += n);
public class DrenoQiMasmorra : MonoBehaviour
{
    private const float Intervalo = 0.25f;
    private const int Bolinhas = 7;
    private static readonly Color CorFio = new Color(0.55f, 0.85f, 1f, 0.45f);
    private static readonly Color CorBolinha = new Color(0.75f, 0.92f, 1f, 0.95f);

    private Vector2 desvio;
    private int porTique;
    private float ate, alcance, proximo;
    private Action<int> aoSugar;
    private SpriteRenderer fio;
    private SpriteRenderer[] bolinhas;

    public int Total { get; private set; }
    public bool Ativo => this != null && enabled;

    // "origem" = o bicho que suga; "desvio" = de onde sai o fio (em relação
    // ao pivô dele). Devolve o dreno, que pode ser parado com Parar().
    public static DrenoQiMasmorra Sugar(Transform origem, Vector2 desvio, int qiPorSegundo, float segundos,
        float alcance, Action<int> aoSugar = null)
    {
        if (origem == null || ProjetilMasmorra.Jogadora == null) return null;
        DrenoQiMasmorra d = origem.GetComponent<DrenoQiMasmorra>();
        if (d == null) d = origem.gameObject.AddComponent<DrenoQiMasmorra>();
        d.desvio = desvio;
        d.porTique = Mathf.Max(1, Mathf.RoundToInt(qiPorSegundo * Intervalo));
        d.ate = Time.time + segundos;
        d.alcance = alcance;
        d.aoSugar = aoSugar;
        d.proximo = Time.time + Intervalo;
        d.Total = 0;
        d.enabled = true;
        d.CriarDesenho();
        return d;
    }

    public void Parar()
    {
        if (fio != null) Destroy(fio.transform.parent.gameObject);
        fio = null;
        enabled = false;
    }

    private void CriarDesenho()
    {
        if (fio != null) return;
        var raiz = new GameObject("Dreno de Qi").transform;   // solto no mundo: não gira nem vira com o bicho
        fio = new GameObject("Fio").AddComponent<SpriteRenderer>();
        fio.transform.SetParent(raiz, false);
        fio.sprite = ArteCultivo.Branco;
        fio.color = CorFio;
        fio.sortingOrder = 25;
        bolinhas = new SpriteRenderer[Bolinhas];
        for (int i = 0; i < Bolinhas; i++)
        {
            bolinhas[i] = new GameObject("Bolinha").AddComponent<SpriteRenderer>();
            bolinhas[i].transform.SetParent(raiz, false);
            bolinhas[i].transform.localScale = Vector3.one * 0.6f;
            bolinhas[i].sprite = ArteCultivo.Ponto;
            bolinhas[i].color = CorBolinha;
            bolinhas[i].sortingOrder = 26;
        }
    }

    private void OnDisable()
    {
        if (fio != null) Destroy(fio.transform.parent.gameObject);
        fio = null;
    }

    private void Update()
    {
        Transform j = ProjetilMasmorra.Jogadora;
        PlayerHealth vida = ProjetilMasmorra.VidaJogadora;
        Vector2 de = (Vector2)transform.position + desvio;
        Vector2 ate2 = j != null ? (Vector2)j.position + new Vector2(0f, 0.1f) : de;   // sai do peito dela
        if (j == null || vida == null || vida.IsDead || Time.time >= ate || Vector2.Distance(de, ate2) > alcance)
        {
            if (j != null && fio != null) EfeitoMasmorra.Anel(Vector2.Lerp(de, ate2, 0.5f), CorFio, 0.5f, 0.25f);
            Parar();
            return;
        }

        if (Time.time >= proximo)
        {
            proximo = Time.time + Intervalo;
            int n = vida.DrenarQi(porTique);
            if (n > 0)
            {
                Total += n;
                aoSugar?.Invoke(n);
            }
        }

        // Fio: retângulo esticado entre os dois pontos, piscando de leve.
        Vector2 v = de - ate2;
        float comprimento = v.magnitude;
        bool temQi = vida.CurrentQi > 0;
        fio.transform.position = (de + ate2) * 0.5f;
        fio.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg);
        // O Branco tem 0,25 unidade de lado (4 px): o fio fica com 1 a 2 px de espessura.
        fio.transform.localScale = new Vector3(comprimento / 0.25f, (1.5f + Mathf.Sin(Time.time * 18f) * 0.5f) / 4f, 1f);
        fio.color = new Color(CorFio.r, CorFio.g, CorFio.b, temQi ? CorFio.a : CorFio.a * 0.35f);

        // Bolinhas de Qi correndo da jogadora para o bicho (somem sem Qi).
        for (int i = 0; i < Bolinhas; i++)
        {
            float t = Mathf.Repeat(Time.time * 1.6f + i / (float)Bolinhas, 1f);
            Vector2 p = Vector2.Lerp(ate2, de, t * t);
            p += Vector2.Perpendicular(v.normalized) * Mathf.Sin((t + i) * 9f) * 0.08f;
            bolinhas[i].transform.position = p;
            bolinhas[i].enabled = temQi;
        }
    }
}
