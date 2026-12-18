using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Minijogo do rompimento de reino: ondas de Qi saem do corpo e batem no portão do reino. Apertar Espaço (ou clicar)
// quando a onda toca o anel dourado solta o golpe e racha o portão; errar derruba uma pétala da flor de lótus.
// Portão quebrado = rompeu; flor sem pétalas = o Qi se dispersa (quem chama decide o que se perde).
// Cada reino tem o seu ritmo: Sangue = coração batendo em dobro; Tendões = ondas largas, para segurar;
// Ossos = três marteladas seguidas; Meridianos = tudo misturado.
// O rompimento por pílula dá uma pétala a mais. Arte: CenaCultivo e Docs/Minijogos/gerador/rompimento.js.
public class MinigameRompimento : MonoBehaviour
{
    private const float Perfeito = 0.09f, Bom = 0.20f, Cedo = 0.36f;   // segundos de folga em volta do toque
    private const float RaioInicial = 8f;
    private const int PetalasBase = 5;

    // Por reino de destino (índices 2 a 5): tempo da onda até o portão e golpes para quebrá-lo.
    private static readonly float[] Viagem = { 1.5f, 1.5f, 1.5f, 1.4f, 1.3f, 1.2f };
    private static readonly float[] Resistencia = { 18f, 18f, 18f, 20f, 25f, 28f };
    private static readonly string[] Conselhos =
    {
        "", "",
        "Reino do Sangue: o coração bate em dobro.",
        "Reino dos Tendões: nas ondas largas, segure até o fim.",
        "Reino dos Ossos: três golpes seguidos, como um martelo.",
        "Reino dos Meridianos: todos os ritmos ao mesmo tempo.",
    };

    private class Onda
    {
        public float chega, dura;      // quando toca o portão; dura > 0 = onda larga, para segurar
        public bool segurando, acabou;
        public float sumindo;
        public AnelPixel anel;
    }

    private static MinigameRompimento aberto;
    public static bool Aberto => aberto != null;

    // Testes: 1 = acerta sempre, 2 = nunca aperta.
    public static int Automatico;
    public static float ProgressoAtual => aberto != null ? aberto.progresso : 0f;
    public static int PetalasAtuais => aberto != null ? aberto.petalas : 0;

    private Action<bool> aoTerminar;
    private RectTransform tela;
    private CenaCultivo cena;
    private AnelPixel alvo;
    private Image barra, clarao;
    private RectTransform botaoRecuar, rodape;
    private TextMeshProUGUI textoGolpe, textoFluxo, textoFim;
    private readonly List<Image> flores = new List<Image>();
    private readonly List<Onda> ondas = new List<Onda>();
    private readonly Stack<AnelPixel> guardados = new Stack<AnelPixel>();

    private int destino, petalas, fluxo;
    private float agora, proximaFrase, progresso, idadeGolpe = 9f, fim = -1f, brilhoAlvo;
    private bool venceu, apertadoAntes;

    public static void Abrir(int destino, bool porPilula, Action<bool> aoTerminar)
    {
        if (aberto != null) return;
        RectTransform tela = ArteMenu.CriarTela("Minigame do Rompimento", 480, out Canvas canvas);
        aberto = canvas.gameObject.AddComponent<MinigameRompimento>();
        aberto.destino = Mathf.Clamp(destino, 2, Viagem.Length - 1);
        aberto.petalas = PetalasBase + (porPilula ? 1 : 0);
        aberto.aoTerminar = aoTerminar;
        aberto.tela = tela;
        aberto.Montar(canvas.transform);
        Time.timeScale = 0f;
    }

    private void OnDestroy()
    {
        if (aberto != this) return;
        aberto = null;
        Time.timeScale = 1f;
    }

    // ------------------------------------------------------------------
    // Montagem
    // ------------------------------------------------------------------

    private void Montar(Transform raiz)
    {
        Color cor = Cultivo.CoresReinos[destino];
        ArteMenu.Veu(raiz, Color.black);
        ArteMinijogo.Imagem("Fundo", tela, ArteMinijogo.S("Romp_Fundo"), 0f, 0f);

        var centro = new Vector2(240f, 148f);
        RectTransform area = ArteMinijogo.Janela("Area", tela, 0f, 0f, 480f, 270f);
        cena = new CenaCultivo(area, centro, cor, true);
        alvo = AnelPixel.Criar("Alvo", cena.CamadaOndas, centro.x, centro.y, ArteMenu.OuroTexto);

        ArteMinijogo.Texto("Titulo", tela, $"Rompendo para a {Cultivo.NomesReinos[destino]}", 90f, 1f, 300f, 14f, 32f, ArteMenu.OuroTexto,
            TextAlignmentOptions.Center, true, ArteMenu.ContornoTitulo);
        ArteMinijogo.Imagem("Barra", tela, ArteMinijogo.S("Romp_Barra"), 140f, 15f);
        barra = ArteMinijogo.Imagem("Barra cheia", tela, ArteMinijogo.S("Romp_Barra_Cheia"), 143f, 18f);
        barra.type = Image.Type.Filled;
        barra.fillMethod = Image.FillMethod.Horizontal;
        barra.color = cor;

        for (int i = 0; i < petalas; i++) flores.Add(ArteMinijogo.Solta("Petala " + (i + 1), tela, ArteMinijogo.S("Romp_Petala"), 20f + i * 16f, 18f));

        textoFluxo = ArteMinijogo.Texto("Fluxo", tela, "", 344f, 112f, 120f, 18f, 40f, ArteMenu.OuroTexto);
        textoGolpe = ArteMinijogo.Texto("Golpe", tela, "", 344f, 92f, 120f, 18f, 42f, ArteMenu.CremeTexto);
        ArteMinijogo.PeloMeio(textoGolpe.rectTransform);
        rodape = ArteMenu.Bloco("Rodape", tela, new Color(0.04f, 0.02f, 0.08f, 0.72f), 92f, 227f, 296f, 30f).rectTransform;
        ArteMinijogo.Texto("Conselho", rodape, Conselhos[destino], 8f, 2f, 280f, 13f, 27f, Color.Lerp(cor, Color.white, 0.45f));
        ArteMinijogo.Texto("Dica", rodape, "Aperte <color=#ECC468>Espaço</color> (ou clique) quando a onda tocar o anel dourado.", 8f, 15f, 280f, 13f, 26f, ArteMenu.CremeTexto);

        Button recuar = ArteMenu.Botao("Recuar", tela, "Recuar", 398f, 243f, 70, Recuar);
        recuar.navigation = new Navigation { mode = Navigation.Mode.None };
        botaoRecuar = (RectTransform)recuar.transform;

        clarao = ArteMenu.Veu(raiz, new Color(1f, 1f, 1f, 0f));
        clarao.transform.SetAsLastSibling();
        clarao.raycastTarget = false;
        textoFim = ArteMinijogo.Texto("Fim", raiz, "", 0f, 0f, 400f, 34f, 84f, ArteMenu.OuroTexto, TextAlignmentOptions.Center, true, ArteMenu.ContornoTitulo);
        RectTransform rt = textoFim.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0f, 13f * ArteMinijogo.E);

        proximaFrase = 2.6f;
        Desenhar(0f);
    }

    // ------------------------------------------------------------------
    // Ritmo
    // ------------------------------------------------------------------

    // Cria a próxima frase de ondas e devolve quanto tempo ela dura.
    private void NovaFrase()
    {
        int estilo = destino == 5 ? UnityEngine.Random.Range(2, 5) : destino;
        bool apertado = progresso > 0.55f;     // com o portão quase caindo, o ritmo cresce
        float t = proximaFrase;
        switch (estilo)
        {
            case 2:
                Nova(t); Nova(t += 0.46f);
                if (apertado && UnityEngine.Random.value < 0.5f) { Nova(t += 0.74f); Nova(t += 0.46f); }
                break;
            case 3:
                if (UnityEngine.Random.value < 0.65f) { float d = UnityEngine.Random.Range(0.8f, 1.3f); Nova(t, d); t += d; if (apertado) Nova(t += 0.6f); }
                else { Nova(t); Nova(t += 0.62f); }
                break;
            default:
                Nova(t); Nova(t += 0.38f); Nova(t += 0.38f);
                if (apertado && UnityEngine.Random.value < 0.35f) Nova(t += 0.38f);
                break;
        }
        proximaFrase = t + (apertado ? 0.95f : 1.2f);
    }

    private void Nova(float chega, float dura = 0f)
    {
        AnelPixel anel = guardados.Count > 0 ? guardados.Pop() : AnelPixel.Criar("Onda", cena.CamadaOndas, 240f, 148f, Color.white);
        anel.gameObject.SetActive(true);
        anel.transform.SetAsFirstSibling();   // o alvo dourado fica sempre por cima
        ondas.Add(new Onda { chega = chega, dura = dura, anel = anel });
    }

    // ------------------------------------------------------------------
    // Jogo
    // ------------------------------------------------------------------

    private void Update()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);   // engasgo do computador não engole uma onda
        if (fim >= 0f)
        {
            fim += dt;
            Encerrar();
            Desenhar(dt);
            return;
        }

        agora += dt;
        while (proximaFrase - Viagem[destino] - 0.2f < agora) NovaFrase();

        LerEntrada(out bool apertou, out bool segurando);
        if (apertou) Golpear();
        for (int i = 0; i < ondas.Count && fim < 0f; i++)
        {
            Onda o = ondas[i];
            if (o.acabou) continue;
            if (o.segurando)
            {
                if (agora >= o.chega + o.dura) { o.acabou = true; o.segurando = false; Acertou(true, 0.8f); }
                else if (!segurando && agora < o.chega + o.dura - Bom) { o.acabou = true; o.segurando = false; fluxo = 0; Dizer("Soltou cedo", ArteMenu.Dica); }
                else Avancar(2f * dt / o.dura);
            }
            else if (agora > o.chega + Bom) { o.acabou = true; Errou(); }
        }
        Desenhar(dt);
    }

    private void LerEntrada(out bool apertou, out bool segurando)
    {
        if (Automatico != 0)
        {
            apertou = false;
            segurando = Automatico == 1;
            if (Automatico == 1) foreach (Onda o in ondas) if (!o.acabou && !o.segurando && agora >= o.chega - 0.01f) apertou = true;
            return;
        }
        Keyboard k = Keyboard.current;
        Mouse m = Mouse.current;
        segurando = (k != null && k.spaceKey.isPressed) || (m != null && m.leftButton.isPressed && !SobreBotao(m));
        apertou = segurando && !apertadoAntes;
        apertadoAntes = segurando;
        ArteMinijogo.SoltarFoco();
    }

    private bool SobreBotao(Mouse m) =>
        botaoRecuar != null && RectTransformUtility.RectangleContainsScreenPoint(botaoRecuar, m.position.ReadValue(), null);

    // O golpe vale para a onda mais perto do portão.
    private void Golpear()
    {
        Onda alvoDoGolpe = null;
        foreach (Onda o in ondas)
            if (!o.acabou && !o.segurando && (alvoDoGolpe == null || o.chega < alvoDoGolpe.chega)) alvoDoGolpe = o;
        if (alvoDoGolpe == null) return;

        float erro = Mathf.Abs(agora - alvoDoGolpe.chega);
        if (erro > Cedo) return;               // ainda longe: não conta nem contra nem a favor
        if (erro > Bom) { alvoDoGolpe.acabou = true; Errou(); return; }

        if (alvoDoGolpe.dura > 0f) alvoDoGolpe.segurando = true;
        else alvoDoGolpe.acabou = true;
        Acertou(erro <= Perfeito, 1f);
    }

    private void Acertou(bool perfeito, float peso)
    {
        fluxo++;
        brilhoAlvo = 1f;
        cena.Golpe(perfeito ? 1f : 0.6f);
        Dizer(perfeito ? "Perfeito!" : "Bom!", perfeito ? ArteMenu.OuroTexto : TemaUI.Jade);
        Avancar(peso * (perfeito ? 1.25f : 1f) * (fluxo >= 8 ? 1.25f : 1f));
    }

    private void Errou()
    {
        fluxo = 0;
        petalas--;
        cena.Tremer(2.5f);
        Dizer("Errou", TemaUI.VermelhoAviso);
        if (petalas >= 0 && petalas < flores.Count)
        {
            flores[petalas].sprite = ArteMinijogo.S("Romp_Petala_Caida");
            cena.Graos.Soltar(ArteMinijogo.S("Romp_Petala"), new Vector2(20f + petalas * 16f, 18f), new Vector2(14f, 34f), 1f, 90f);
        }
        if (petalas <= 0) Terminar(false);
    }

    private void Avancar(float golpes)
    {
        progresso = Mathf.Min(1f, progresso + golpes / Resistencia[destino]);
        cena.Progresso = progresso;
        if (progresso >= 1f) Terminar(true);
    }

    private void Recuar()
    {
        if (fim < 0f) Terminar(false);
    }

    private void Terminar(bool sucesso)
    {
        if (fim >= 0f) return;
        venceu = sucesso;
        fim = 0f;
        foreach (Onda o in ondas) { o.acabou = true; o.segurando = false; }
        textoGolpe.text = textoFluxo.text = "";
        rodape.gameObject.SetActive(false);
        botaoRecuar.gameObject.SetActive(false);
        if (sucesso) cena.Quebrar();
        else cena.Apagada = true;
        textoFim.text = sucesso ? "O portão se abriu!" : "O portão resistiu...";
        textoFim.color = sucesso ? ArteMenu.OuroTexto : ArteMenu.Dica;
    }

    private void Encerrar()
    {
        textoFim.transform.localScale = Vector3.one * Mathf.Max(0.01f, ArteMinijogo.Salto(fim / 0.35f));
        ArteMinijogo.Alfa(clarao, venceu ? Mathf.Clamp01(1f - fim / 0.5f) * 0.85f : 0f);
        if (fim < (venceu ? 2.4f : 1.7f)) return;
        Action<bool> avisar = aoTerminar;
        aberto = null;
        Time.timeScale = 1f;
        Destroy(gameObject);
        avisar?.Invoke(venceu);
    }

    private void Dizer(string texto, Color cor)
    {
        textoGolpe.text = texto;
        textoGolpe.color = cor;
        idadeGolpe = 0f;
    }

    // ------------------------------------------------------------------
    // Desenho
    // ------------------------------------------------------------------

    private void Desenhar(float dt)
    {
        idadeGolpe += dt;
        brilhoAlvo = Mathf.MoveTowards(brilhoAlvo, 0f, dt * 4f);
        barra.fillAmount = Mathf.MoveTowards(barra.fillAmount, progresso, dt == 0f ? 1f : dt * 1.2f);

        textoGolpe.transform.localScale = Vector3.one * Mathf.Max(0.01f, ArteMinijogo.Salto(idadeGolpe / 0.18f));
        ArteMinijogo.Alfa(textoGolpe, Mathf.Clamp01((0.75f - idadeGolpe) / 0.3f));
        if (fim < 0f) textoFluxo.text = fluxo >= 3 ? $"Fluxo x{fluxo}" : "";

        alvo.color = fim >= 0f ? Color.clear : Color.Lerp(ArteMenu.OuroTexto, Color.white, brilhoAlvo);
        alvo.Definir(CenaCultivo.RaioPortao, 2f + 2f * Mathf.Round(brilhoAlvo));

        Color cor = Color.Lerp(Cultivo.CoresReinos[destino], Color.white, 0.35f);
        for (int i = ondas.Count - 1; i >= 0; i--)
        {
            Onda o = ondas[i];
            if (o.acabou)
            {
                o.sumindo += dt / 0.22f;
                if (o.sumindo >= 1f)
                {
                    o.anel.gameObject.SetActive(false);
                    guardados.Push(o.anel);
                    ondas.RemoveAt(i);
                    continue;
                }
                o.anel.Definir(CenaCultivo.RaioPortao + 12f * o.sumindo, 2f);
                o.anel.color = new Color(cor.r, cor.g, cor.b, 0.8f * (1f - o.sumindo));
                continue;
            }

            float frente = Raio(o.chega), tras = o.dura > 0f ? Raio(o.chega + o.dura) : frente;
            bool visivel = agora > o.chega - Viagem[destino];
            float perto = Mathf.Clamp01(1f - Mathf.Abs(agora - o.chega) / Cedo);
            if (o.dura > 0f)
            {
                float larga = Mathf.Max(2f, Mathf.Round(frente - tras));
                o.anel.Definir((frente + tras) * 0.5f, larga);
                Color c = o.segurando ? ArteMenu.OuroTexto : cor;
                o.anel.color = new Color(c.r, c.g, c.b, visivel ? (o.segurando ? 0.6f : 0.42f) : 0f);
            }
            else
            {
                o.anel.Definir(frente, frente > 45f ? 3f : 2f);
                Color c = Color.Lerp(cor, Color.white, perto);
                o.anel.color = new Color(c.r, c.g, c.b, visivel ? 0.55f + 0.45f * perto : 0f);
            }
        }
        cena.Atualizar(dt);
    }

    // Raio da onda que toca o portão no instante dado.
    private float Raio(float chega)
    {
        float k = 1f - (chega - agora) / Viagem[destino];
        return Mathf.Clamp(RaioInicial + (CenaCultivo.RaioPortao - RaioInicial) * k, RaioInicial, CenaCultivo.RaioPortao + 4f);
    }
}
