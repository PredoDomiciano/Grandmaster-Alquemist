using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Barra das técnicas no canto de baixo à direita: 5 quadrados (Z X C V B) com
// a recarga escurecendo de cima para baixo e os segundos que faltam. Técnica
// não aprendida fica apagada. Só aparece com escola. Criada pelo
// Cultivo.PrepararCena em cada cena com jogadora.
public class HudTecnicas : MonoBehaviour
{
    private const float Lado = 76f, Espaco = 10f;

    private static HudTecnicas instancia;

    private GameObject raiz;
    private readonly Image[] fundos = new Image[Escolas.Quantidade];
    private readonly Image[] recargas = new Image[Escolas.Quantidade];
    private readonly TextMeshProUGUI[] letras = new TextMeshProUGUI[Escolas.Quantidade];
    private readonly TextMeshProUGUI[] segundos = new TextMeshProUGUI[Escolas.Quantidade];
    private TextMeshProUGUI titulo, ciclo;
    private static Sprite quadrado;

    public static void Garantir()
    {
        if (instancia != null) return;
        instancia = new GameObject("HUD Tecnicas").AddComponent<HudTecnicas>();
    }

    private void Start()
    {
        Canvas canvas = TemaUI.CriarCanvas("Barra de Tecnicas", 60);
        canvas.transform.SetParent(transform, false);
        raiz = canvas.gameObject;

        var painel = new GameObject("Painel", typeof(RectTransform)).GetComponent<RectTransform>();
        painel.SetParent(canvas.transform, false);
        painel.anchorMin = painel.anchorMax = new Vector2(1f, 0f);
        painel.pivot = new Vector2(1f, 0f);
        float largura = Escolas.Quantidade * Lado + (Escolas.Quantidade - 1) * Espaco;
        painel.sizeDelta = new Vector2(largura, Lado + 40f);
        painel.anchoredPosition = new Vector2(-36f, 30f);

        // Faixa escura atrás do nome da escola e do ciclo (legível sobre a grama clara).
        Image faixa = TemaUI.CriarImagem("Faixa", painel, Quadrado, new Color(0.08f, 0.04f, 0.03f, 0.55f), new Vector2(largura + 12f, 58f), false);
        faixa.raycastTarget = false;
        ((RectTransform)faixa.transform).anchoredPosition = new Vector2(0f, Lado * 0.5f + 21f);
        titulo = TemaUI.CriarTexto("Escola", painel, 22, TemaUI.Ouro, new Vector2(largura, 30f), new Vector2(0f, Lado * 0.5f + 8f));
        titulo.outlineWidth = 0.2f;
        titulo.outlineColor = new Color32(30, 10, 8, 255);
        ciclo = TemaUI.CriarTexto("Ciclo", painel, 20, new Color(1f, 0.75f, 0.35f), new Vector2(largura, 26f), new Vector2(0f, Lado * 0.5f + 34f));
        ciclo.outlineWidth = 0.2f;
        ciclo.outlineColor = new Color32(30, 10, 8, 255);

        for (int i = 0; i < Escolas.Quantidade; i++)
        {
            float x = -largura * 0.5f + Lado * 0.5f + i * (Lado + Espaco);
            Image f = TemaUI.CriarImagem("Tecla " + Escolas.Teclas[i], painel, TemaUI.PlacaPequena, Color.white, new Vector2(Lado, Lado), true);
            f.raycastTarget = false;
            var rt = (RectTransform)f.transform;
            rt.anchoredPosition = new Vector2(x, -20f);
            fundos[i] = f;

            Image r = TemaUI.CriarImagem("Recarga", f.transform, Quadrado, new Color(0f, 0f, 0f, 0.62f), new Vector2(Lado - 12f, Lado - 12f), false);
            r.type = Image.Type.Filled;
            r.fillMethod = Image.FillMethod.Vertical;
            r.fillOrigin = (int)Image.OriginVertical.Top;
            r.raycastTarget = false;
            recargas[i] = r;

            letras[i] = TemaUI.CriarTexto("Letra", f.transform, 38, TemaUI.Ouro, new Vector2(Lado, Lado), new Vector2(0f, 2f));
            letras[i].text = Escolas.Teclas[i];
            letras[i].fontStyle = FontStyles.Bold;
            segundos[i] = TemaUI.CriarTexto("Segundos", f.transform, 22, Color.white, new Vector2(Lado, 30f), new Vector2(0f, -22f));
            segundos[i].outlineWidth = 0.25f;
            segundos[i].outlineColor = new Color32(0, 0, 0, 255);
        }
        Atualizar();
    }

    private void OnEnable() => Escolas.OnMudou += Atualizar;
    private void OnDisable() => Escolas.OnMudou -= Atualizar;
    private void OnDestroy() { if (instancia == this) instancia = null; }

    private void Atualizar()
    {
        if (raiz == null) return;
        raiz.SetActive(Escolas.TemEscola);
        if (!Escolas.TemEscola) return;
        titulo.text = Escolas.Nome(Escolas.Atual);
        for (int i = 0; i < Escolas.Quantidade; i++)
        {
            bool sabe = Escolas.Aprendeu(i);
            fundos[i].color = sabe ? Color.white : new Color(0.45f, 0.42f, 0.4f, 0.8f);
            letras[i].color = sabe ? TemaUI.Ouro : new Color(0.5f, 0.46f, 0.4f);
        }
    }

    private void Update()
    {
        if (raiz == null || !raiz.activeSelf) return;
        TecnicasJogador t = TecnicasJogador.Instancia;
        for (int i = 0; i < Escolas.Quantidade; i++)
        {
            float fracao = t != null && Escolas.Aprendeu(i) ? t.FracaoRecarga(i) : 0f;
            recargas[i].fillAmount = fracao;
            float resto = t != null ? t.Restante(i) : 0f;
            segundos[i].text = fracao > 0f ? (resto >= 10f ? resto.ToString("0") : resto.ToString("0.0")) : "";
        }
        int ordem = t != null && Escolas.Atual == EscolaMarcial.Elementos ? t.OrdemElementos : 0;
        ciclo.text = ordem >= 1 ? (ordem >= 4 ? "Grande Ciclo pronto: B!" : $"Ciclo dos elementos {ordem}/4") : "";
    }

    // Quadrado branco para o escurecido da recarga (o Filled precisa de sprite).
    private static Sprite Quadrado
    {
        get
        {
            if (quadrado != null) return quadrado;
            var tex = new Texture2D(4, 4) { filterMode = FilterMode.Point };
            var px = new Color32[16];
            for (int i = 0; i < 16; i++) px[i] = new Color32(255, 255, 255, 255);
            tex.SetPixels32(px);
            tex.Apply();
            return quadrado = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 16f);
        }
    }
}
