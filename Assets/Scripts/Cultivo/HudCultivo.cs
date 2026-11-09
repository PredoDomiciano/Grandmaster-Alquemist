using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Interface do cultivo, criada sozinha pelo Cultivo em cada cena com jogador:
//  - barra de progresso do Qi de cultivo logo abaixo da estamina (uma cópia
//    dela, na cor do reino); só aparece depois de aprender a cultivar;
//  - abas Mochila/Atributos na mochila (tecla I), feitas pelo AbaAtributos.
public class HudCultivo : MonoBehaviour
{
    private static HudCultivo instancia;

    private Slider barra;
    private Image preenchimento;

    public static void Garantir()
    {
        if (instancia != null) return;
        instancia = new GameObject("HUD Cultivo").AddComponent<HudCultivo>();
    }

    private void Start()
    {
        CriarBarra();
        Atualizar(false);

        InventoryInputController controle = FindAnyObjectByType<InventoryInputController>();
        if (controle != null && controle.Painel != null && controle.Painel.GetComponent<AbaAtributos>() == null)
        {
            controle.Painel.AddComponent<AbaAtributos>();
        }
    }

    private void OnEnable()
    {
        Cultivo.OnMudou += Atualizar;
    }

    private void OnDisable()
    {
        Cultivo.OnMudou -= Atualizar;
    }

    private void OnDestroy()
    {
        if (instancia == this) instancia = null;
    }

    private void Update()
    {
        // Na barreira de um reino, a barra cheia pisca devagar.
        if (preenchimento != null && Cultivo.NaBarreira)
        {
            float k = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4f);
            preenchimento.color = Color.Lerp(Cultivo.CorReino, Color.white, k * 0.6f);
        }
        // Pronta para romper: pisca dourado, mais rápido.
        else if (preenchimento != null && Cultivo.ProntoParaRomper)
        {
            float k = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 7f);
            preenchimento.color = Color.Lerp(Cultivo.CorReino, TemaUI.Ouro, k);
        }
    }

    private void Atualizar(bool avancou)
    {
        if (barra == null) return;
        barra.gameObject.SetActive(Cultivo.Cultivador);
        barra.value = Cultivo.Progresso;
        if (preenchimento != null) preenchimento.color = Cultivo.CorReino;
    }

    private void CriarBarra()
    {
        PlayerHUD hud = FindAnyObjectByType<PlayerHUD>();
        if (hud == null || hud.BarraEstamina == null) return;

        Slider estamina = hud.BarraEstamina;
        GameObject copia = Instantiate(estamina.gameObject, estamina.transform.parent);
        copia.name = "Barra de Cultivo";

        // Mesmo espaçamento que existe entre a vida e a estamina.
        var rtEstamina = (RectTransform)estamina.transform;
        var rtCopia = (RectTransform)copia.transform;
        Vector2 passo = new Vector2(0f, -(rtEstamina.rect.height + 6f));
        if (hud.BarraVida != null && hud.BarraVida.transform.parent == estamina.transform.parent)
        {
            passo = rtEstamina.anchoredPosition - ((RectTransform)hud.BarraVida.transform).anchoredPosition;
        }
        rtCopia.anchoredPosition = rtEstamina.anchoredPosition + passo;

        barra = copia.GetComponent<Slider>();
        barra.interactable = false;
        barra.minValue = 0f;
        barra.maxValue = 1f;
        if (barra.fillRect != null) preenchimento = barra.fillRect.GetComponent<Image>();

        // Textos que vieram junto na cópia mostrariam a estamina parada.
        foreach (TextMeshProUGUI t in copia.GetComponentsInChildren<TextMeshProUGUI>(true))
        {
            t.gameObject.SetActive(false);
        }
    }
}
