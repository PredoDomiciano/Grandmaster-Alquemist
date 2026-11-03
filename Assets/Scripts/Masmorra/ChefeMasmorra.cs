using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Guardião da arena dos andares de desafio (10, 20, 30...). Mostra uma barra
// de vida com o nome no topo da tela enquanto vive.
//  - Andar 10: Pangolim Couraça-de-Bronze (inimigo próprio, só ganha a barra).
//  - Andares 20+: ainda sem inimigo próprio; o pangolim é tingido e fica mais
//    forte (Transformar), como "Guardião do Andar N".
public class ChefeMasmorra : MonoBehaviour
{
    // Uma cor por dezena de andares (andar 20 = índice 1 ... andar 100 = 9).
    private static readonly Color[] Cores =
    {
        new Color32(255, 200, 150, 255),
        new Color32(170, 180, 200, 255),
        new Color32(150, 130, 190, 255),
        new Color32(130, 230, 170, 255),
        new Color32(255, 120, 110, 255),
        new Color32(160, 220, 255, 255),
        new Color32(180, 255, 110, 255),
        new Color32(255, 240, 120, 255),
        new Color32(255, 205, 80, 255),
        new Color32(255, 150, 230, 255),
    };

    private EnemyHealth vida;
    private Image barra;
    private TextMeshProUGUI rotuloVida;
    private Canvas canvas;

    // Põe a barra de chefe num inimigo que já é o guardião do andar.
    public static void MostrarBarra(GameObject inimigo, string nome, Color cor)
    {
        inimigo.name = nome;
        var chefe = inimigo.AddComponent<ChefeMasmorra>();
        chefe.vida = inimigo.GetComponent<EnemyHealth>();
        chefe.CriarBarra(nome, cor);
    }

    // Guardião genérico dos andares sem inimigo próprio: maior, tingido, com
    // mais vida e dano (em cima do aumento por andar que todo inimigo recebe).
    public static void Transformar(GameObject inimigo, int andar)
    {
        int indice = Mathf.Clamp(andar / PersistenciaMasmorra.IntervaloDesafio - 1, 0, Cores.Length - 1);
        Color cor = Cores[indice];

        inimigo.transform.localScale *= 1.2f;
        var base_ = inimigo.GetComponent<InimigoBase>();
        if (base_ != null)
        {
            base_.corBase = cor;
            base_.MultiplicarDano(1f + 0.2f * indice);
        }
        inimigo.GetComponent<EnemyHealth>().MultiplicarVida(1f + 0.5f * indice);
        MostrarBarra(inimigo, $"Guardião do Andar {andar}", cor);
    }

    private void CriarBarra(string nome, Color cor)
    {
        canvas = TemaUI.CriarCanvas("Barra do Chefe", 95);
        canvas.GetComponent<GraphicRaycaster>().enabled = false;

        var quadro = new GameObject("Quadro", typeof(RectTransform));
        quadro.transform.SetParent(canvas.transform, false);
        var rt = (RectTransform)quadro.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -24f);
        rt.sizeDelta = new Vector2(760f, 110f);

        RectTransform janela = TemaUI.CriarJanela(quadro.transform, new Vector2(760f, 110f));
        TextMeshProUGUI titulo = TemaUI.CriarTexto("Nome", janela, 32, cor, new Vector2(700f, 40f), new Vector2(0f, 22f));
        titulo.fontStyle = FontStyles.Bold;
        titulo.outlineWidth = 0.2f;
        titulo.outlineColor = new Color32(40, 14, 10, 255);
        titulo.text = nome;

        Image fundo = TemaUI.CriarImagem("Fundo", janela, ArteCultivo.Branco, new Color32(30, 18, 14, 255), new Vector2(660f, 22f), false);
        ((RectTransform)fundo.transform).anchoredPosition = new Vector2(0f, -16f);
        barra = TemaUI.CriarImagem("Vida", fundo.transform, ArteCultivo.Branco, new Color32(220, 70, 60, 255), new Vector2(654f, 16f), false);
        barra.type = Image.Type.Filled;
        barra.fillMethod = Image.FillMethod.Horizontal;
        rotuloVida = TemaUI.CriarTexto("Valor", fundo.transform, 18, TemaUI.Creme, new Vector2(654f, 22f), Vector2.zero);
    }

    private void Update()
    {
        if (vida == null || barra == null) return;
        barra.fillAmount = vida.MaxHealth > 0 ? (float)vida.CurrentHealth / vida.MaxHealth : 0f;
        rotuloVida.text = $"{vida.CurrentHealth} / {vida.MaxHealth}";
        if (vida.IsDead && canvas != null)
        {
            Destroy(canvas.gameObject);
            canvas = null;
        }
    }

    private void OnDestroy()
    {
        if (canvas != null) Destroy(canvas.gameObject);
    }
}
