using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Escurece a tela, executa uma ação (teleporte, dormir...) e clareia de novo.
// Montada por código na primeira vez que for usada.
public class TransicaoTela : MonoBehaviour
{
    private const float Duracao = 0.25f;

    private static TransicaoTela instancia;

    private Image cortina;
    private bool emAndamento;

    public static bool EmAndamento => instancia != null && instancia.emAndamento;

    public static void Fazer(Action noEscuro, float pausaNoEscuro = 0.1f)
    {
        if (instancia == null)
        {
            instancia = Criar();
        }

        if (!instancia.emAndamento)
        {
            instancia.StartCoroutine(instancia.Rodar(noEscuro, pausaNoEscuro));
        }
    }

    // Troca de cena com fade: escurece, carrega a cena nova e clareia nela.
    // A cortina sobrevive à troca (DontDestroyOnLoad).
    public static void TrocarCena(string cena)
    {
        if (instancia == null)
        {
            instancia = Criar();
        }
        DontDestroyOnLoad(instancia.gameObject);

        if (!instancia.emAndamento)
        {
            instancia.StartCoroutine(instancia.RodarTroca(cena));
        }
    }

    private IEnumerator RodarTroca(string cena)
    {
        emAndamento = true;
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "MainMenu")
        {
            EstadoMundo.Capturar();
        }
        yield return Fade(0f, 1f);

        AsyncOperation carga = UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(cena);
        while (carga != null && !carga.isDone)
        {
            yield return null;
        }
        yield return new WaitForSecondsRealtime(0.1f);

        yield return Fade(1f, 0f);
        emAndamento = false;
    }

    private IEnumerator Rodar(Action noEscuro, float pausa)
    {
        emAndamento = true;
        yield return Fade(0f, 1f);

        noEscuro?.Invoke();
        yield return new WaitForSecondsRealtime(pausa);

        yield return Fade(1f, 0f);
        emAndamento = false;
    }

    private IEnumerator Fade(float de, float para)
    {
        cortina.raycastTarget = true;
        for (float t = 0f; t < Duracao; t += Time.unscaledDeltaTime)
        {
            cortina.color = new Color(0f, 0f, 0f, Mathf.Lerp(de, para, t / Duracao));
            yield return null;
        }
        cortina.color = new Color(0f, 0f, 0f, para);
        cortina.raycastTarget = para > 0f;
    }

    private static TransicaoTela Criar()
    {
        var raiz = new GameObject("Transicao de Tela");
        var transicao = raiz.AddComponent<TransicaoTela>();

        var canvas = raiz.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 600;

        var go = new GameObject("Cortina", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(raiz.transform, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        transicao.cortina = go.GetComponent<Image>();
        transicao.cortina.color = new Color(0f, 0f, 0f, 0f);
        transicao.cortina.raycastTarget = false;
        return transicao;
    }

    private void OnDestroy()
    {
        if (instancia == this)
        {
            instancia = null;
        }
    }
}
